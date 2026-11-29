<#
.SYNOPSIS
    Builds the C++ sample app (samples\CppSampleApp) and opens it.

.DESCRIPTION
    The sample is an unpackaged C++/WinRT WinUI app that uses the table view the way an app with a NuGet reference
    does. Its build needs the native part of the library first (tools\build-native.ps1), which this script runs
    unless -NoBuild is given, and Visual Studio with the C++ desktop and WinUI workloads.

    With -SelfTest the app drives the table from C++, writes self-test.txt beside the exe and closes; the results
    are printed and the exit code is the number of failed checks. -Bench runs the bench the same way and prints its
    timings, scroll frame intervals and working set. With -Sandbox the app runs in the Windows Sandbox
    that the WinApp CLI manages (winapp target ... sandbox) instead of on this machine.

.EXAMPLE
    .\tools\run-cpp-sample.ps1                          # build, then open
    .\tools\run-cpp-sample.ps1 -NoBuild                 # open the last build
    .\tools\run-cpp-sample.ps1 -SelfTest                # build, run the checks, print them
    .\tools\run-cpp-sample.ps1 -SelfTest -Sandbox       # the same, with the app running in Windows Sandbox
    .\tools\run-cpp-sample.ps1 -SelfTest -Rows 100000   # the checks and their timings with 100,000 rows
    .\tools\run-cpp-sample.ps1 -Bench -Rows 100000      # the bench with 100,000 rows
#>
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [switch]$NoBuild,
    [switch]$SelfTest,
    [switch]$Bench,
    [switch]$Sandbox,
    [int]$Rows = 1000,
    [int]$TimeoutMinutes = 20
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$sample = Join-Path $root 'samples\CppSampleApp'
$project = Join-Path $sample 'CppSampleApp.vcxproj'
$outPath = Join-Path $sample "x64\$Configuration\CppSampleApp"
$exe = Join-Path $outPath 'CppSampleApp.exe'
$result = Join-Path $outPath 'self-test.txt'
if ($SelfTest -and $Bench) { Write-Error 'Use -SelfTest or -Bench, not both.'; exit 1 }

# Both write self-test.txt and close, so the script waits for either.
$waits = $SelfTest -or $Bench
$appArguments = @('--rows', "$Rows") + $(if ($Bench) { '--bench' } elseif ($SelfTest) { '--self-test' })

if (-not $NoBuild) {
    & (Join-Path $PSScriptRoot 'build-native.ps1')
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    $msbuild = if (Test-Path $vswhere) { & $vswhere -latest -prerelease -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1 }

    if (-not $msbuild) {
        Write-Error 'No Visual Studio MSBuild was found; the C++ app needs Visual Studio with the C++ desktop and WinUI workloads.'
        exit 1
    }

    Write-Host "Building $project ($Configuration) ..."
    & $msbuild $project -restore "-p:Configuration=$Configuration" -p:Platform=x64 -v:m -nologo
    if ($LASTEXITCODE -ne 0) { Write-Error "The C++ app build failed with exit code $LASTEXITCODE."; exit $LASTEXITCODE }
}

if (-not (Test-Path $exe)) {
    Write-Error "No CppSampleApp.exe under $outPath - build first (run without -NoBuild)."
    exit 1
}

function Get-Failures([string[]]$lines) {
    $summary = $lines | Where-Object { $_ -match '^self-test: \d+ passed, (\d+) failed' } | Select-Object -Last 1
    if ($summary -and $summary -match '(\d+) failed') { return [int]$Matches[1] }
    return 1
}

function Invoke-Guest([string]$command) {
    $encoded = [Convert]::ToBase64String([System.Text.Encoding]::Unicode.GetBytes($command))
    winapp target exec sandbox -q -- powershell -NoProfile -ExecutionPolicy Bypass -EncodedCommand $encoded 2>&1 |
        ForEach-Object { "$_" } | Where-Object { $_ -notmatch 'is available|winappcli/releases|CLIXML' }
}

if ($Sandbox) {
    # A new sandbox has no Visual C++ runtime; install it from Visual Studio's redistributable.
    if ((Invoke-Guest "Test-Path `$env:windir\System32\vcruntime140.dll") -notcontains 'True') {
        $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
        $vs = if (Test-Path $vswhere) { & $vswhere -latest -prerelease -property installationPath }
        $redist = if ($vs) { Get-ChildItem (Join-Path $vs 'VC\Redist\MSVC\*\vc_redist.x64.exe') -ErrorAction SilentlyContinue | Select-Object -Last 1 }
        if (-not $redist) { Write-Error 'The sandbox has no Visual C++ runtime and no vc_redist.x64.exe was found in Visual Studio.'; exit 1 }

        Write-Host 'Installing the Visual C++ runtime in the sandbox ...'
        $staging = New-Item -ItemType Directory -Force (Join-Path ([IO.Path]::GetTempPath()) 'tableview-vcredist')
        Copy-Item $redist.FullName $staging
        winapp target push sandbox $staging.FullName vcredist -q
        Invoke-Guest "Start-Process C:\WinApp\work\vcredist\vc_redist.x64.exe -ArgumentList '/install','/quiet','/norestart' -Wait" | Out-Null
    }

    Write-Host "Pushing $outPath to the sandbox ..."
    winapp target push sandbox $outPath cppsample -q
    if ($LASTEXITCODE -ne 0) { Write-Error 'The push to the sandbox failed.'; exit 1 }

    # Everything an exec starts is closed when it returns, so the guest command waits for the app.
    $guest = @"
`$dir = 'C:\WinApp\work\cppsample'
Remove-Item "`$dir\self-test.txt", "`$dir\crash.txt" -ErrorAction SilentlyContinue
`$p = Start-Process "`$dir\CppSampleApp.exe" -ArgumentList '$($appArguments -join ' ')' -WorkingDirectory `$dir -PassThru
if ('$waits' -eq 'True' -and -not `$p.WaitForExit($($TimeoutMinutes * 60000))) {
    `$p.Kill()
    'TIMEOUT: the app was still running after $TimeoutMinutes minutes and was ended'
}
`$p.WaitForExit()
'exit code 0x{0:X8}' -f `$p.ExitCode
Get-Content "`$dir\self-test.txt", "`$dir\crash.txt" -ErrorAction SilentlyContinue
"@
    Write-Host 'Running the app in the sandbox ...'
    $lines = Invoke-Guest $guest
    $lines
    exit $(if ($waits) { Get-Failures $lines } else { 0 })
}

Remove-Item $result, (Join-Path $outPath 'crash.txt') -ErrorAction SilentlyContinue
$process = Start-Process -FilePath $exe -ArgumentList $appArguments -WorkingDirectory $outPath -PassThru

if (-not $waits) {
    Write-Host "Started $exe (PID $($process.Id))."
    exit 0
}

if (-not $process.WaitForExit($TimeoutMinutes * 60000)) {
    [void]$process.CloseMainWindow()
    Write-Error "The app was still running after $TimeoutMinutes minutes."
    exit 1
}

$lines = @(Get-Content $result, (Join-Path $outPath 'crash.txt') -ErrorAction SilentlyContinue)
$lines
exit (Get-Failures $lines)
