# Game asset provenance

The [inventory](asset-manifest.csv) covers **171 inputs** to the Windows and
macOS builds of Maelstrom - Event Horizon. The inventory was rebuilt from the
repository on December 26, 2026.

| Category | Files | What is counted |
| --- | ---: | --- |
| Artwork | 106 | 103 PNGs under `Assets/`, the Godot icon, the Windows launcher icon and the SVG wordmark |
| Music | 27 | 18 wave tracks and nine tracks for other uses or fallbacks |
| Recorded effects | 38 | 35 WAV and three MP3 files |
| Total | 171 | Each source file counted once |

[EventHorizon.csproj](../EventHorizon.csproj) and [Audio/Assets.props](../Audio/Assets.props)
select the embedded game assets. The icons and wordmark are also inputs to
[Godot](../project.godot), the [renderer](../Rendering/GameScreens.cs) or the
[Windows launcher](../Packaging/Windows/Launcher.csproj). The inventory excludes
generated engine caches, executable packages, documentation screenshots and
the trailer. Those captures show the game using the assets listed here.
[Runtime synthesis](PROCEDURAL-AUDIO.md) is tracked through source code.

## Reading the evidence

The generator uses the project's earlier reports, file hashes and attribution
records retained in Git at `13c4d2a`. It hashes local files without contacting
the download sites. A matching hash establishes file identity. Ownership and
permission still depend on the original source records.

| Manifest status | Count | Evidence |
| --- | ---: | --- |
| `PRIOR_AUDIT_MATCH` | 19 | Current bytes match the SHA-256 previously recorded for an exact source download. |
| `TRANSCODE` | 3 | The retained MP3 matches the previous conversion record for an OGG source. The exact commands are unavailable. |
| `SFX_CONVERSION` | 23 | WAV conversions from rubberduck's [sci-fi pack](CC0-SCI-FI-SFX.md). |
| `SOURCE_RECORDED` | 17 | Project credits name a source. No matching source-download hash is on record. |
| `INFERRED` | 1 | The “Explosion” credit by TinyWorlds and the file `ship-explosion-retro.wav` entered together in `1f41e9c`. The pairing is provisional. |
| `UNRESOLVED` | 2 | The records do not identify an author or license for `game-over-alone.mp3` or `shield-impact.wav`. |
| `DECLARATION_REQUIRED` | 106 | The image is inventoried and still needs a creator declaration or license record. |

“Persevere” by Vitalezzz is used in the opening wave and the gameplay trailer.
The game's source MP3 matches the previously audited file. An edited soundtrack
in a video is a separate output.

## Artwork and title

Project history, including commits `1ba4b79` and `c9c70ff`, records earlier
artwork contributions. The repository does not contain complete working files,
creation histories, creator declarations or third-party permissions covering
all sprites, backgrounds, icons and the wordmark. The project also lacks a
completed title clearance record for **Maelstrom - Event Horizon**.

See the [release checklist](CERTIFICATION-READINESS.md) for the outstanding
evidence and the [audio credits](AUDIO-SOURCES.md) for the recorded sources.
