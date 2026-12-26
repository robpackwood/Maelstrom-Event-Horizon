# Windows build host. The two game exports share a single Godot project.
param(
    [ValidateSet('Both', 'Windows', 'macOS')][string] $Target = 'Both',
    [string] $Editor = $env:GODOT4
)

$ErrorActionPreference = 'Stop'
$project = Split-Path $PSScriptRoot -Parent
$work = Join-Path $project 'artifacts\Godot'
$output = Join-Path $project 'ExecutableBuilds'
if (!$Editor) {
    $Editor = 'C:\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe'
}
if (!(Test-Path -LiteralPath $Editor -PathType Leaf)) {
    throw 'Supply -Editor with the path of the Godot 4.7.2 .NET editor executable.'
}
$Editor = (Get-Item -LiteralPath $Editor).FullName
$null = New-Item -ItemType Directory -Force -Path $work

function Invoke-GameExport([string] $Preset) {
    $log = Join-Path $work "$Preset-export.log"
    $arguments = "--headless --log-file artifacts/Godot/$Preset-export.log --export-release $Preset"
    $process = Start-Process -FilePath $Editor -WindowStyle Hidden -PassThru -WorkingDirectory $project -ArgumentList $arguments
    $process.WaitForExit()
    # Some C# publish failures are reported as warnings with a successful editor exit code.
    if ($process.ExitCode -ne 0 -or !(Test-Path -LiteralPath $log) -or
        (Select-String -LiteralPath $log -Pattern 'ERROR:|Failed to build project' -Quiet)) {
        throw "Godot failed to export $Preset. See $log"
    }
}

$originalPath = $env:Path
$originalRoot = $env:DOTNET_ROOT
Push-Location -LiteralPath $project
try {
    # On Windows on ARM the x64 editor must load MSBuild from the x64 SDK.
    $x64 = Join-Path $env:ProgramFiles 'dotnet\x64'
    if ($Editor -like '*win64*' -and (Test-Path -LiteralPath "$x64\sdk")) {
        $env:DOTNET_ROOT = $x64
        $env:Path = "$x64;$originalPath"
    }
    if ($Target -ne 'Windows') {
        $null = New-Item -ItemType Directory -Force -Path "$output\macOS"
        Invoke-GameExport macOS
        & "$PSScriptRoot\macOS\Sign.ps1" -ExportZip "$work\EventHorizon-macOS.zip" -Destination "$output\macOS\EventHorizon.zip"
    }
    if ($Target -ne 'macOS') {
        $windows = Join-Path $work 'windows'
        $null = New-Item -ItemType Directory -Force -Path $windows
        Invoke-GameExport Windows
        if (!(Test-Path -LiteralPath "$windows\data_EventHorizon_windows_x86_64\EventHorizon.dll")) {
            throw 'Windows export is missing the game assembly.'
        }
        $env:Path = $originalPath
        $env:DOTNET_ROOT = $originalRoot
        & "$PSScriptRoot\Windows\Bundle.ps1" -ExportDirectory $windows -Destination "$output\win-x64\EventHorizon.exe"
    }
}
finally {
    $env:Path = $originalPath
    $env:DOTNET_ROOT = $originalRoot
    Pop-Location
}
