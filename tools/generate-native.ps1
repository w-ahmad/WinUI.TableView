<#
.SYNOPSIS
    Writes the forwarding code of the native component (native\Generated) from the library's public surface.

.DESCRIPTION
    Most of the component C++ apps use is generated: tools\NativeGen reads the public members of WinUI.TableView and
    writes a forwarding member for each. Run this after changing the library's public surface. A member the
    generator has no rule for fails the run; give it a rule, write it by hand in native\, or list it in
    Surface.NotForwarded (tools\NativeGen\Program.cs) with the reason, which the docs repeat.

.PARAMETER Check
    Fail when the generated files are out of date instead of writing them. CI uses this.
#>
param([switch]$Check)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$framework = 'net10.0-windows10.0.19041.0'

# The generator reads the library next to the WinUI assemblies it refers to.
$reference = Join-Path $root "tools\NativeGen\obj\reference"
dotnet build (Join-Path $root 'src\WinUI.TableView.csproj') -c Release -f $framework -r win-x64 -o $reference -p:CopyLocalLockFileAssemblies=true -nologo -v q
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$arguments = @($reference, (Join-Path $root 'native\Generated'))
if ($Check) { $arguments += '--check' }

dotnet run --project (Join-Path $root 'tools\NativeGen\NativeGen.csproj') -c Release -- @arguments
exit $LASTEXITCODE
