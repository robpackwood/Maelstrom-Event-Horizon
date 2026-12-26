# Mix the existing wave track with Godot's recorded effects. The extra frame
# from --quit-after allows the director to log its final frame count.
param([string] $FFmpeg = 'ffmpeg')

$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath (Split-Path $PSScriptRoot -Parent)
try {
    $capture = 'artifacts/Trailer/trailer.avi'
    if (!(Test-Path -LiteralPath $capture)) {
        throw 'Record the trailer in Godot first. See the README for the capture command.'
    }
    $mix = @(
        '[0:a]atrim=duration=120,asetpts=PTS-STARTPTS,volume=1.58[fx]'
        '[1:a]atrim=duration=120,asetpts=PTS-STARTPTS,volume=0.53,afade=t=in:d=0.5,afade=t=out:st=115:d=5[music]'
        '[fx][music]amix=inputs=2:duration=first:normalize=0,alimiter=limit=0.88:level=0:latency=1[a]'
    ) -join ';'

    $output = 'Media/EventHorizon-Trailer.mp4'
    $options = @(
        '-loglevel', 'error', '-xerror', '-y', '-i', $capture, '-i', 'Assets/Music/wave-02-persevere.mp3',
        '-filter_complex', $mix, '-map', '0:v', '-map', '[a]',
        '-vf', 'trim=end_frame=3600,setpts=PTS-STARTPTS,format=yuv420p',
        '-c:v', 'libx264', '-preset', 'fast', '-threads', '5', '-crf', '20', '-maxrate', '4200k', '-bufsize', '8400k',
        '-c:a', 'aac', '-ar', '48000', '-ac', '2', '-b:a', '192k', '-t', '120', '-movflags', '+faststart',
        '-metadata', 'title=Maelstrom - Event Horizon', '-metadata', 'comment=Gameplay trailer. Music: Persevere by Vitalezzz.',
        $output
    )
    & $FFmpeg @options
    if ($LASTEXITCODE -ne 0) { throw "FFmpeg exited with $LASTEXITCODE." }
    Get-Item -LiteralPath $output
}
finally {
    Pop-Location
}
