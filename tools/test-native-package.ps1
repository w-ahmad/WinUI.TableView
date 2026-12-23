<#
.SYNOPSIS
    Checks a packed WinUI.TableView package the way its two kinds of users meet it.

.DESCRIPTION
    Takes the newest package in artifacts\NuGet\Release (or -Package) and, in a scratch folder under artifacts:

    1. Checks that the package holds the native part for x64, x86 and ARM64 beside the .NET library.
    2. Builds a copy of the C++ sample that gets the table view from the package through a PackageReference instead
       of from the repo's build, and checks that the native library and the control's resources reach its output.
       With -SelfTest the app built from the package then runs its self-test.
    3. Restores and builds a .NET class library against the package and checks that nothing of the native part
       is imported or copied for it.

    Pack first: tools\build-native.ps1 -Platforms x64,x86,arm64, then the Build,Pack line from AGENTS.md.

.PARAMETER Package
    The .nupkg to test. The default is the newest one in artifacts\NuGet\Release.

.PARAMETER SelfTest
    Also run the self-test of the C++ app built from the package, through run-cpp-sample.ps1: a failed check, a
    crash and a run that does not end all fail this script. It opens a window on this machine unless -Sandbox.

.PARAMETER Sandbox
    Run the self-test in the Windows Sandbox the WinApp CLI manages instead of on this machine.

.PARAMETER Platform
    The platform the C++ app is built for: x64 (the default) or x86, which an x64 machine can run too.
#>
[CmdletBinding()]
param(
    [string]$Package,
    [switch]$SelfTest,
    [switch]$Sandbox,
    [ValidateSet('x64', 'x86')]
    [string]$Platform = 'x64'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$scratch = Join-Path $root 'artifacts\package-test'

if (-not $Package) {
    $Package = Get-ChildItem (Join-Path $root 'artifacts\NuGet\Release\WinUI.TableView.*.nupkg') |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1 -ExpandProperty FullName
}

if (-not $Package -or -not (Test-Path $Package)) { Write-Error 'No package found; pack the library first.'; exit 1 }

$version = [IO.Path]::GetFileNameWithoutExtension($Package) -replace '^WinUI\.TableView\.', ''
Write-Host "Testing $Package (version $version)"

Remove-Item $scratch -Recurse -Force -ErrorAction SilentlyContinue
if (Test-Path $scratch) { Write-Error "Could not clear $scratch; close what is using it."; exit 1 }
$feed = New-Item -ItemType Directory -Force (Join-Path $scratch 'feed')
Copy-Item $Package $feed

# The scratch folder is inside the repo; these keep the repo's build settings and package cache out of it.
Set-Content (Join-Path $scratch 'Directory.Build.props') '<Project />'
Set-Content (Join-Path $scratch 'Directory.Build.targets') '<Project />'
Set-Content (Join-Path $scratch 'Directory.Packages.props') '<Project />'
Set-Content (Join-Path $scratch 'nuget.config') @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <config>
    <add key="globalPackagesFolder" value="packages" />
  </config>
  <packageSources>
    <clear />
    <add key="local" value="feed" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
"@

$failures = 0
function Assert([bool]$condition, [string]$what) {
    if ($condition) { Write-Host "PASS $what" } else { Write-Host "FAIL $what"; $script:failures++ }
}

# NUGET_PACKAGES wins over globalPackagesFolder, so a machine that sets it needs it redirected too.
function Invoke-WithScratchCache([scriptblock]$build) {
    $previous = $env:NUGET_PACKAGES
    $env:NUGET_PACKAGES = Join-Path $scratch 'packages'
    try { & $build } finally { $env:NUGET_PACKAGES = $previous }
}

# 1. What the package holds.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead((Resolve-Path $Package))
try { $entries = @($archive.Entries | ForEach-Object { $_.FullName.Replace('\', '/') }) } finally { $archive.Dispose() }

foreach ($name in 'WinUI.TableView.targets', 'WinUI.TableView.Native.winmd', 'WinUI.TableView.Native.manifest', 'WinUI.TableView.pri',
    'x64/WinUI.TableView.Native.dll', 'x86/WinUI.TableView.Native.dll', 'arm64/WinUI.TableView.Native.dll') {
    Assert ($entries -contains "build/native/$name") "the package has build/native/$name"
}

Assert (@($entries | Where-Object { $_ -match '^lib/[^/]+/WinUI\.TableView\.dll$' }).Count -gt 0) 'the package has the .NET library'
Assert (@($entries | Where-Object { $_ -match '^(lib|runtimes|ref)/.*Native' }).Count -eq 0) 'nothing of the native part is where a .NET project looks'

# 2. A C++ app with a PackageReference.
$cpp = Join-Path $scratch 'CppSampleApp'
New-Item -ItemType Directory -Force $cpp | Out-Null
Get-ChildItem (Join-Path $root 'samples\CppSampleApp') -File | Copy-Item -Destination $cpp

$projectPath = Join-Path $cpp 'CppSampleApp.vcxproj'
$project = Get-Content $projectPath -Raw
$repoImport = '(?s)  <!--\s+An app that references the WinUI\.TableView NuGet package.*?(?=  <ImportGroup Label="ExtensionTargets">)'

if ($project -notmatch $repoImport) { Write-Error 'The sample project no longer has the block that imports the repo build.'; exit 1 }

$project = $project -replace $repoImport, ''
$project = $project.Replace('<PackageReference Include="Microsoft.WindowsAppSDK"', "<PackageReference Include=`"WinUI.TableView`" Version=`"$version`" />`r`n    <PackageReference Include=`"Microsoft.WindowsAppSDK`"")
Set-Content $projectPath $project -NoNewline

$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$msbuild = if (Test-Path $vswhere) { & $vswhere -latest -prerelease -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1 }
if (-not $msbuild) { Write-Error 'No Visual Studio MSBuild was found.'; exit 1 }

Write-Host 'Building the C++ app against the package ...'
$msbuildPlatform = if ($Platform -eq 'x86') { 'Win32' } else { $Platform }
Invoke-WithScratchCache { & $msbuild $projectPath -restore -p:Configuration=Release "-p:Platform=$msbuildPlatform" -v:m -nologo -nodeReuse:false } | Where-Object { $_ -match 'error|->' }
Assert ($LASTEXITCODE -eq 0) "C++ app builds for $Platform with a PackageReference"

$out = Join-Path $cpp $(if ($Platform -eq 'x86') { 'Release\CppSampleApp' } else { 'x64\Release\CppSampleApp' })
Assert (Test-Path (Join-Path $out 'WinUI.TableView.Native.dll')) 'the native library is beside the exe'
Assert (-not (Test-Path (Join-Path $out 'WinUI.TableView.dll'))) 'no .NET assembly is beside the exe'

if ($SelfTest) {
    # The exit code is the number of failed checks; a crash or a run that does not end counts as one.
    $lines = @(& (Join-Path $PSScriptRoot 'run-cpp-sample.ps1') -AppPath $out -SelfTest -Sandbox:$Sandbox -TimeoutMinutes 10 2>&1 | ForEach-Object { "$_" })
    $selfTestExit = $LASTEXITCODE
    $lines | Where-Object { $_ -match '^FAIL|TIMEOUT|exception|exit code|still running' } | ForEach-Object { Write-Host "  $_" }
    $summary = $lines | Where-Object { $_ -match '^self-test:' } | Select-Object -Last 1
    Assert ($selfTestExit -eq 0 -and $summary -match ', 0 failed') "self-test of the $Platform app built from the package: $summary"
}

# 3. A .NET library with a PackageReference.
$net = Join-Path $scratch 'NetConsumer'
New-Item -ItemType Directory -Force $net | Out-Null
Set-Content (Join-Path $net 'NetConsumer.csproj') @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0-windows10.0.19041.0</TargetFramework>
    <RuntimeIdentifier>win-x64</RuntimeIdentifier>
    <UseWinUI>true</UseWinUI>
    <CopyLocalLockFileAssemblies>true</CopyLocalLockFileAssemblies>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="WinUI.TableView" Version="$version" />
  </ItemGroup>
</Project>
"@
Set-Content (Join-Path $net 'Use.cs') 'public static class Use { public static object Create() => new WinUI.TableView.TableViewTextColumn(); }'

Write-Host 'Building a .NET library against the package ...'
Invoke-WithScratchCache { dotnet build (Join-Path $net 'NetConsumer.csproj') -c Release -nologo -v q } | Where-Object { $_ -match 'error' }
Assert ($LASTEXITCODE -eq 0) '.NET library builds with a PackageReference'

$netOut = Join-Path $net 'bin\Release\net10.0-windows10.0.19041.0\win-x64'
Assert (Test-Path (Join-Path $netOut 'WinUI.TableView.dll')) 'the .NET assembly is in the output'
Assert (-not (Get-ChildItem $netOut -Recurse -Filter 'WinUI.TableView.Native.*')) 'nothing of the native part is in the .NET output'

$imports = Get-Content (Join-Path $net 'obj\NetConsumer.csproj.nuget.g.targets'), (Join-Path $net 'obj\NetConsumer.csproj.nuget.g.props') -ErrorAction SilentlyContinue | Select-String '<Import\s[^>]*winui\.tableview\\'
Assert (-not $imports) 'the .NET project imports no build file of the package'
$imports | ForEach-Object { Write-Host "  $($_.Line.Trim())" }

Write-Host "$failures failed"
exit $failures
