<#
.SYNOPSIS
Bundle an unpacked Godot Windows .NET export as one standalone x64 executable.
.EXAMPLE
./Packaging/Windows/Bundle.ps1 -ExportDirectory ./artifacts/win-x64 -Destination ./artifacts/EventHorizon.exe
#>
param(
    [Parameter(Mandatory = $true)][string] $ExportDirectory,
    [Parameter(Mandatory = $true)][string] $Destination
)

$ErrorActionPreference = 'Stop'
$export = (Get-Item -LiteralPath $ExportDirectory).FullName
$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Destination)

if (-not (Test-Path -LiteralPath (Join-Path $export 'EventHorizon.exe') -PathType Leaf)) {
    throw 'Export a Windows release named EventHorizon.exe into its own directory first.'
}
if ([IO.Path]::GetExtension($output) -ne '.exe' -or
    $output.StartsWith($export.TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Choose an .exe destination outside the unpacked game directory.'
}

$publish = Join-Path $PSScriptRoot 'bin\bundle'
$config = Join-Path $PSScriptRoot '..\..\NuGet.Config'
dotnet publish (Join-Path $PSScriptRoot 'Launcher.csproj') -c Release "-p:ExportDirectory=$export" -o $publish --configfile $config
if ($LASTEXITCODE -ne 0) {
    throw "Launcher build failed with exit code $LASTEXITCODE."
}

[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($output)) | Out-Null
Copy-Item -LiteralPath (Join-Path $publish 'EventHorizonLauncher.exe') -Destination $output -Force
Get-Item -LiteralPath $output
