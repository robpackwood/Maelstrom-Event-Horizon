[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$assets = Join-Path $root 'Assets'
$output = Join-Path $PSScriptRoot 'asset-manifest.csv'

# Evidence from the project's asset report, manifest and credits at commit 13c4d2a.
# An audited recording keeps its evidence status only while the exact hash matches.
$records = @'
File|Work|Author|License|Source|Status|AuditedHash
Music/wave-02-persevere.mp3|Persevere|Vitalezzz|CC0-1.0|https://opengameart.org/content/persevere|PRIOR_AUDIT_MATCH|358F712FF35B59CE249D0797CB9BF028B5082C37E9244E4C9B55A0AEAB11A309
Music/wave-12-gsf-discovery.mp3|GSF Discovery|Vitalezzz|CC0-1.0|https://opengameart.org/content/gsf-discovery|PRIOR_AUDIT_MATCH|84035D6B6D76FC2F413111FEE6A624E77DB1BFF73431D4FF1192B39A145A022F
Music/wave-03-trance-battle.mp3|Trance Battle|MintoDog|CC0-1.0|https://opengameart.org/content/trance-battle|SOURCE_RECORDED|
Music/wave-04-star-on-the-horizon.mp3|Star On The Horizon|Vitalezzz|CC0-1.0|https://opengameart.org/content/star-on-the-horizon|PRIOR_AUDIT_MATCH|4FD203B7DA64F5F40FBC965FA15AE9AC3BFA70E9253744379F0646470D219812
Music/wave-05-trance-boss-battle.mp3|Trance Boss Battle|MintoDog|CC0-1.0|https://opengameart.org/content/trance-boss-battle|SOURCE_RECORDED|
Music/wave-06-emergency.mp3|Emergency!|Leonardo Paz|CC-BY-4.0|https://opengameart.org/content/outer-space-music-pack|TRANSCODE|6215E9341497A95522E258B4FDE14DF029F27EE7201E2279A5194AC4B4E1B3C7
Music/wave-07-magic-space.mp3|Magic Space|CodeManu|CC0-1.0|https://opengameart.org/content/magic-space|PRIOR_AUDIT_MATCH|4B64E483ED54FD2A35B90C47D79403AC72480116BB7C58C958A2A2E7A568DA81
Music/wave-08-the-calm-unknown.mp3|The Calm Unknown|Dizzy Crow / Daniel Michel|CC-BY-4.0|https://opengameart.org/content/full-orchestral-soundtrack-8-tracks-1436|TRANSCODE|7A5B915A6A5D366ED8C6EEE6E1566A1F77655494584B0DECD2070621E976A034
Music/wave-09-anti-entity.mp3|Anti Entity (loop)|TAD|CC-BY-4.0|https://opengameart.org/content/anti-entity|PRIOR_AUDIT_MATCH|078E82E8DAF3D769CF0EF1540239E203CA03C1A752C9CD3C5BAE684E43F0D562
Music/wave-10-space-boss-battle.mp3|Space Boss Battle|MintoDog|CC0-1.0|https://opengameart.org/content/space-boss-battle|SOURCE_RECORDED|
Music/wave-11-outworld.mp3|Outworld|Vitalezzz|CC0-1.0|https://opengameart.org/content/outworld|PRIOR_AUDIT_MATCH|1F7F99D3499BA918A95FE56488EAD5ADD03331D603E17126279CBF9BCDB24D65
Music/wave-13-joining-forces.mp3|Joining Forces|Vitalezzz|CC0-1.0|https://opengameart.org/content/joining-forces|PRIOR_AUDIT_MATCH|AA28C585A15FFAED4FECF956636BAF6E30FA36C9B78B71C70E4393120F85CEA7
Music/wave-18-robotic-soundtrack.mp3|Robotic|Fato Shadow|CC-BY-4.0|https://opengameart.org/content/robotic-soundtrack|PRIOR_AUDIT_MATCH|EE1992376B6F7C409163916DBDA80115077559DBE653A1B79C9791BAAFDF3806
Music/wave-19-anti-entity-original.mp3|Anti Entity (original)|TAD|CC-BY-4.0|https://opengameart.org/content/anti-entity|PRIOR_AUDIT_MATCH|6FAFB1C14CD9CBCA2BE8199734994ACDFF23FF2A7E9FE05D0651FAD6AAACFC77
Music/wave-20-stillness-of-space.mp3|Stillness of Space|Leonardo Paz|CC-BY-4.0|https://opengameart.org/content/outer-space-music-pack|TRANSCODE|C713286D36FD94E9B4EE665618F10A1B63C11AB5F53244C5517C541DDFC28396
Music/wave-07-virtual-rush.mp3|Virtual Rush (loop)|Vitalezzz|CC0-1.0|https://opengameart.org/content/virtual-rush|PRIOR_AUDIT_MATCH|BE1BEF582464C164F11869291662ED04FA9844AF1921B558853BE7E9B7B0D5E5
Music/wave-10-subspace.mp3|Subspace (loop)|Vitalezzz|CC0-1.0|https://opengameart.org/content/subspace|PRIOR_AUDIT_MATCH|7648921D67B43F8125C5F420BE0F28AF272E1DF285D70D4E854F8D448252FD14
Music/wave-13-the-rift.mp3|The Rift (loop)|Vitalezzz|CC0-1.0|https://opengameart.org/content/the-rift|PRIOR_AUDIT_MATCH|4246D86D68F9CC5F0923E6D4888264328A8E3D35A1FDC7BE99563AD3471A6647
Music/boss-heavy-ominous.mp3|Heavy Boss Battle 1|MintoDog|CC0-1.0|https://opengameart.org/content/heavy-boss-battle-1|SOURCE_RECORDED|
Music/disabled-boss-space-battle.mp3|Space Battle|MintoDog|CC0-1.0|https://opengameart.org/content/space-battle|PRIOR_AUDIT_MATCH|DE0DB250712A4050AF4D4711D5D7EA2A0B100AD51B4D31D740F605CF6C78A974
Music/disabled-bonus-party-sector.mp3|Party Sector|Joth|CC0-1.0|https://opengameart.org/content/party-sector|PRIOR_AUDIT_MATCH|77E1AD0BD0A7C5625A12EAA1C8099408EDE6959B2EE2DBF5BACE85D09A602ADA
Music/level-complete-victory-party.mp3|Victory Party|Of Far Different Nature|CC-BY-4.0|https://opengameart.org/content/victory-party|PRIOR_AUDIT_MATCH|D3F4C50922BAE1E0E26F3CD876C13F090E24FAADF83325D5651300482F685E98
Music/summary-calm-space-music.mp3|Space Music|Nia Mi|CC0-1.0|https://opengameart.org/content/space-music-3|SOURCE_RECORDED|
Music/summary-celebration-our-expanse.mp3|Our Expanse (loop)|Bobjt|CC0-1.0|https://opengameart.org/content/our-expanse|PRIOR_AUDIT_MATCH|A7345B52B309C8B77CC5F245559A60E5FF6A2AE3FF028B775CD2035A77D05DEC
Music/game-over-alone.mp3|Alone||||UNRESOLVED|
Music/singularity-action.mp3|Singularity (Action)|Vitalezzz|CC0-1.0|https://opengameart.org/content/singularity-0|PRIOR_AUDIT_MATCH|09C93408A9A4EF47B336D7009B8C8C85E6B8946A4BEBFF17BC43ECE8381DE310
through-the-universe.mp3|Through The Universe|Vitalezzz|CC0-1.0|https://opengameart.org/content/through-the-universe|PRIOR_AUDIT_MATCH|C93C8B5AF8FC7A4748F8321ABBCC8FCD7F1DF51BC260AF28CA1261E540886799
SoundEffects/sfx_*.wav|60 CC0 Sci-Fi SFX|rubberduck|CC0-1.0|https://opengameart.org/content/60-cc0-sci-fi-sfx|SFX_CONVERSION|
SoundEffects/bonus-coin-jingle.wav|Purchasing Sound Effect|Spring Spring|CC0-1.0|https://opengameart.org/content/purchasing-sound-effect|SOURCE_RECORDED|
SoundEffects/bonus-male-voice.wav|Game Voice|Tim Rockk|CC0-1.0|https://opengameart.org/content/game-voice|SOURCE_RECORDED|
SoundEffects/comet-arrival-fire-crackle.wav|Fire Crackling|Eric Skiff|CC0-1.0|https://opengameart.org/content/fire-crackling|SOURCE_RECORDED|
SoundEffects/enemy-arrival-danger-alarm.wav|Alarm|Frenchyboy|CC0-1.0|https://opengameart.org/content/alarm-2|SOURCE_RECORDED|
SoundEffects/enemy-mechanical-explosion.wav|Mechanical Explosion|Spring Spring|CC0-1.0|https://opengameart.org/content/mechanical-explosion|SOURCE_RECORDED|
SoundEffects/extra-ship-fanfare.wav|8bit fanfare jingle “The Lick”|Haley Halcyon|CC0-1.0|https://opengameart.org/content/8bit-fanfare-jingle-the-lick|SOURCE_RECORDED|
SoundEffects/powerup-celebration.wav|Power Up, Level Up #beansjam|Quitschie|CC0-1.0|https://opengameart.org/content/power-up-level-up-beansjam|SOURCE_RECORDED|
SoundEffects/rescue-thank-you.wav|English pronunciation of “thank you”||CC0-1.0|https://commons.wikimedia.org/wiki/File:En-us-thank_you_1.ogg|SOURCE_RECORDED|
SoundEffects/ricochet-boing.mp3|bung_01 (Boings)|EZduzziteh|CC0-1.0|https://opengameart.org/content/boings|PRIOR_AUDIT_MATCH|A2ED9251698DFA9D7EC9952117095DA7C0BFD13B3B0EF456382581F711B2EE7F
SoundEffects/shield-activation.wav|Space Ship Shield Sounds|bart|CC0-1.0|https://opengameart.org/content/space-ship-shield-sounds|SOURCE_RECORDED|
SoundEffects/shield-impact.wav|Shield impact||||UNRESOLVED|
SoundEffects/shield-save-nice.mp3|Joyful - Hesitant - Nice|Sadiquecat|CC0-1.0|https://freesound.org/people/Sadiquecat/sounds/801283/|SOURCE_RECORDED|
SoundEffects/ship-explosion-retro.wav|Explosion|TinyWorlds|CC0-1.0|https://opengameart.org/content/explosion-0|INFERRED|
SoundEffects/sludge-maw-gastric-hit.wav|Gastric Distress|LFA|CC0-1.0|https://opengameart.org/content/gastric-distress|SOURCE_RECORDED|
SoundEffects/supernova-detonation.mp3|Basic Sound Effects|n4|CC0-1.0|https://opengameart.org/content/basic-sound-effects|SOURCE_RECORDED|
'@ | ConvertFrom-Csv -Delimiter '|'
$sources = @{}
foreach ($record in $records) { $sources["Assets/" + $record.File] = $record }

$notes = @{
    PRIOR_AUDIT_MATCH = 'Matches the file previously recorded as identical to the source download.'
    TRANSCODE = 'OGG converted to MP3. Full conversion history unavailable.'
    SFX_CONVERSION = 'Selection from the original OGG pack converted to WAV.'
    SOURCE_RECORDED = 'Source credited by the project. No exact file comparison recorded.'
    INFERRED = 'Probable match to a credit added with this file in commit 1f41e9c. Confirm mapping.'
    UNRESOLVED = 'Source and license not identified in project records.'
    DECLARATION_REQUIRED = 'Creator or license records still needed.'
}

# Restrict the inventory to game and launcher inputs. Exclude Godot import sidecars,
# generated builds, documentation screenshots and video captures.
$paths = @('icon.png', 'Rendering/Wordmark.svg', 'Assets/MaelstromEventHorizon.ico')
$paths += Get-ChildItem -LiteralPath $assets -Recurse -File |
    Where-Object { $_.Extension -in '.png', '.mp3', '.wav' } |
    ForEach-Object { $_.FullName.Substring($root.Length + 1).Replace('\', '/') }
[Array]::Sort($paths, [StringComparer]::Ordinal)

$rows = foreach ($path in $paths) {
    $file = Get-Item -LiteralPath (Join-Path $root $path)
    $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    $audio = $file.Extension -in '.mp3', '.wav'
    $source = $sources[$path]
    if ($path -match '^Assets/SoundEffects/sfx_\d{2}[a-z]\.wav$') {
        $source = $sources['Assets/SoundEffects/sfx_*.wav']
    }
    if ($source.AuditedHash -and $hash -ne $source.AuditedHash) {
        throw "Changed audio file $path. Check its source record before updating the manifest."
    }
    $status = if ($source) { $source.Status } elseif ($audio) { 'UNRESOLVED' } else { 'DECLARATION_REQUIRED' }
    [pscustomobject]@{
        RelativePath = $path
        Category = if ($audio) { 'Audio' } else { 'Image' }
        Bytes = $file.Length
        SHA256 = $hash
        ProvenanceStatus = $status
        Work = $source.Work
        Author = $source.Author
        License = $source.License
        Source = $source.Source
        Notes = $notes[$status]
    }
}

$content = (($rows | ConvertTo-Csv) -join "`r`n") + "`r`n"
[IO.File]::WriteAllText($output, $content, [Text.UTF8Encoding]::new($true))
Write-Output "Wrote $($rows.Count) records to $output"
