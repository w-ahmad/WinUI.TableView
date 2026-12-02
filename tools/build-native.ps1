<#
.SYNOPSIS
    Builds the part of WinUI.TableView that C++ apps use and lays it out as it ships in the NuGet package.

.DESCRIPTION
    native\WinUI.TableView.Native.csproj is a C# WinRT component around the control. It is published with Native AOT,
    once per platform, into one native WinUI.TableView.Native.dll that needs no .NET runtime. The output goes to
    artifacts\native, the folder that is packed as build\native:

        WinUI.TableView.targets            imported by the C++ project
        WinUI.TableView.Native.winmd       the component's metadata
        WinUI.TableView.Native.manifest    class entries for unpackaged apps
        WinUI.TableView.pri                the control's styles and strings
        <platform>\WinUI.TableView.Native.dll

    The native link step needs the Visual Studio C++ build tools for each platform.

.PARAMETER Platforms
    The platforms to publish: x64, x86, arm64. The default is x64 only.

.PARAMETER Configuration
    Release (the default) or Debug. A Debug build is not optimized, so the C# source can be stepped through with the
    native debugger of a C++ app.

.EXAMPLE
    .\tools\build-native.ps1
    .\tools\build-native.ps1 -Platforms x64, x86, arm64
    .\tools\build-native.ps1 -Configuration Debug
#>
[CmdletBinding()]
param(
    [ValidateSet('x64', 'x86', 'arm64')]
    [string[]]$Platforms = @('x64'),

    [ValidateSet('Release', 'Debug')]
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'native\WinUI.TableView.Native.csproj'
$output = Join-Path $root 'artifacts\native'
$framework = 'net10.0-windows10.0.19041.0'

# The native link step looks for Visual Studio through vswhere.
$installer = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer'
if (Test-Path $installer) { $env:PATH = "$installer;$env:PATH" }

New-Item -ItemType Directory -Force $output | Out-Null

foreach ($platform in $Platforms) {
    $publish = Join-Path $root "native\bin\publish\$platform"
    Write-Host "Publishing the native component for $platform ..."
    # Only the .pri ships, so the compiled XAML goes into it in Debug too (Debug otherwise leaves it in loose files).
    dotnet publish $project -c $Configuration -r "win-$platform" -p:SelfContained=true -p:DisableEmbeddedXbf=false -o $publish -v q -nologo -clp:ErrorsOnly
    if ($LASTEXITCODE -ne 0) { Write-Error "The publish for $platform failed with exit code $LASTEXITCODE."; exit $LASTEXITCODE }

    New-Item -ItemType Directory -Force (Join-Path $output $platform) | Out-Null
    Copy-Item (Join-Path $publish 'WinUI.TableView.Native.dll') (Join-Path $output $platform) -Force
    Copy-Item (Join-Path $publish 'WinUI.TableView.pri') $output -Force
}

# The metadata and the class list are the same for every platform.
$build = Join-Path $root "native\bin\$Configuration\$framework\win-$($Platforms[0])"
Copy-Item (Join-Path $build 'WinUI.TableView.Native.winmd') $output -Force
Copy-Item (Join-Path $root 'native\build\WinUI.TableView.targets') $output -Force

$generator = Join-Path $root 'tools\NativeGen\NativeGen.csproj'
dotnet run --project $generator -c Release -- fix-winmd (Join-Path $output 'WinUI.TableView.Native.winmd')
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

dotnet run --project $generator -c Release -- manifest $build (Join-Path $output 'WinUI.TableView.Native.manifest')
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "The native part is in $output"
