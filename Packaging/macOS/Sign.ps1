# Godot 4.7.2's built-in signer emits non-minimal DER lengths for C# entitlements.
# See https://github.com/godotengine/godot/issues/124317. Replace the signature on
# the main Mach-O only. Keep Godot's resource manifest and .NET libraries intact.
param(
    [Parameter(Mandatory = $true)][string] $ExportZip,
    [Parameter(Mandatory = $true)][string] $Destination
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$stage = Join-Path (Split-Path (Get-Item -LiteralPath $ExportZip).FullName -Parent) 'signing'
$null = New-Item -ItemType Directory -Force -Path $stage

function Get-MacSigner {
    $name = 'apple-codesign-0.29.0-x86_64-pc-windows-msvc.zip'
    $archive = Join-Path $stage $name
    $exe = Join-Path $stage 'rcodesign.exe'
    if (!(Test-Path -LiteralPath $archive)) {
        $url = "https://github.com/indygreg/apple-platform-rs/releases/download/apple-codesign/0.29.0/$name"
        Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile "$archive.download"
        if ((Get-FileHash -LiteralPath "$archive.download").Hash -ne
            '54BB500E2DA7A8DE02FCAE0F331D1CAC6E6D7173B4281042FF9C528BA3159AAA') {
            throw 'The rcodesign download did not match the pinned release checksum.'
        }
        Move-Item -LiteralPath "$archive.download" -Destination $archive
    }
    $tools = [IO.Compression.ZipFile]::OpenRead($archive)
    try {
        $tool = $tools.Entries | Where-Object Name -eq 'rcodesign.exe' | Select-Object -First 1
        [IO.Compression.ZipFileExtensions]::ExtractToFile($tool, $exe, $true)
    } finally { $tools.Dispose() }
    if ((Get-FileHash -LiteralPath $exe).Hash -ne
        '4763D9E8A66A01A5CFF91AD77071EC8A7032F2EBD103BA78FCCDDAB397BB5DEA') {
        throw 'Unexpected rcodesign executable.'
    }
    return $exe
}

function Restore-UnixZipModes([string] $path) {
    # Windows ZipArchive keeps the Unix modes but marks entries as DOS. Mark the
    # entries as Unix again so Archive Utility applies the executable bits.
    # This export is a single classic ZIP, without an archive comment.
    $file = [IO.File]::Open($path, 'Open', 'ReadWrite', 'None')
    $reader = [IO.BinaryReader]::new($file)
    try {
        $file.Position = $file.Length - 22
        $end = $reader.ReadBytes(22)
        if ([BitConverter]::ToUInt32($end, 0) -ne 0x06054b50) { throw 'Unexpected ZIP footer.' }
        $count = [BitConverter]::ToUInt16($end, 10)
        $file.Position = [BitConverter]::ToUInt32($end, 16)
        for ($i = 0; $i -lt $count; $i++) {
            $start = $file.Position
            $header = $reader.ReadBytes(46)
            if ([BitConverter]::ToUInt32($header, 0) -ne 0x02014b50) { throw 'Unexpected ZIP directory.' }
            $file.Position = $start + 5
            $file.WriteByte(3)
            $file.Position = $start + 46 + [BitConverter]::ToUInt16($header, 28) +
                [BitConverter]::ToUInt16($header, 30) + [BitConverter]::ToUInt16($header, 32)
        }
        if ($file.Position -ne $file.Length - 22) { throw 'Incomplete ZIP directory.' }
    } finally { $reader.Dispose() }
}

$signer = Get-MacSigner
$bundle = 'Maelstrom - Event Horizon.app/Contents'
$binary = "$bundle/MacOS/Maelstrom - Event Horizon"
$stagedZip = Join-Path $stage 'EventHorizon.zip'
Copy-Item -LiteralPath $ExportZip -Destination $stagedZip -Force
Copy-Item -LiteralPath "$PSScriptRoot/Entitlements.plist" -Destination $stage -Force
Push-Location -LiteralPath $stage
try {
    $zip = [IO.Compression.ZipFile]::Open($stagedZip, [IO.Compression.ZipArchiveMode]::Update)
    try {
        $main = $zip.GetEntry($binary)
        if (!$main -or !($main.ExternalAttributes -band 0x00400000)) { throw 'Missing executable or execute permission.' }
        [IO.Compression.ZipFileExtensions]::ExtractToFile($main, "$stage/Original", $true)
        [IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry("$bundle/Info.plist"), "$stage/Info.plist", $true)
        [IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry("$bundle/_CodeSignature/CodeResources"), "$stage/CodeResources", $true)
        $options = @(
            '--config-file', '/dev/null', '--timestamp-url', 'none',
            '--binary-identifier', 'com.maelstromeventhorizon.game', '--code-signature-flags', 'runtime',
            '--entitlements-xml-file', 'Entitlements.plist', '--info-plist-file', 'Info.plist',
            '--code-resources-file', 'CodeResources'
        )
        & $signer sign @options Original Signed
        if ($LASTEXITCODE -ne 0) { throw 'Failed to sign the Mac application.' }
        $report = & $signer print-signature-info --config-file /dev/null Signed
        if ($LASTEXITCODE -ne 0 -or @($report -match '^\s*entitlements_der_plist:').Count -ne 2) {
            throw 'Expected decoded DER entitlements for both Mac architectures.'
        }
        $stream = $main.Open()
        try {
            $new = [IO.File]::OpenRead("$stage/Signed")
            try { $stream.SetLength(0); $new.CopyTo($stream) } finally { $new.Dispose() }
        } finally { $stream.Dispose() }
    } finally { $zip.Dispose() }
    Restore-UnixZipModes $stagedZip
    $zip = [IO.Compression.ZipFile]::OpenRead($stagedZip)
    try {
        $main = $zip.GetEntry($binary)
        if (!($main.ExternalAttributes -band 0x00400000)) { throw 'Lost Mac execute permission.' }
        $stream = $main.Open()
        try { $actual = (Get-FileHash -InputStream $stream).Hash } finally { $stream.Dispose() }
        if ($actual -ne (Get-FileHash -LiteralPath "$stage/Signed").Hash) { throw 'Mac ZIP verification failed.' }
    } finally { $zip.Dispose() }
} finally { Pop-Location }

Copy-Item -LiteralPath $stagedZip -Destination $Destination -Force
Get-Item -LiteralPath $Destination
