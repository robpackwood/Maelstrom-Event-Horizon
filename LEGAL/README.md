# Credits and asset records

[Maelstrom - Event Horizon](../README.md) uses the same artwork and audio on
Windows and macOS. Press **F1** on the title screen for music credits and use
Left or Right to read the Godot license.

## Players and viewers

- [Third-party notices](THIRD-PARTY-NOTICES.md) cover Godot, .NET, the game soundtrack and the trailer.
- [Audio sources](AUDIO-SOURCES.md) identify the music by play order and the recordings by effect.
- [Plain-text audio credits](AUDIO-CREDITS.txt) list the CC BY tracks and trailer music.
- [Privacy policy](../PRIVACY.md) explains the local pilot table, settings and data removal.

## Maintainers

- [Asset manifest](asset-manifest.csv) records the path, size, SHA-256 and available source information for each game asset.
- [Provenance report](ASSET-PROVENANCE.md) explains the evidence, unresolved sources and inventory scope.
- [Procedural audio](PROCEDURAL-AUDIO.md) describes the runtime sound library. [The sci-fi effects guide](CC0-SCI-FI-SFX.md) lists the selected recordings.
- [Release checklist](CERTIFICATION-READINESS.md) and [creator declaration](AUTHOR-ASSET-DECLARATION.md) cover outstanding documentation.

After changing assets, update the source records in
[Generate-AssetManifest.ps1](Generate-AssetManifest.ps1) and run it from the
repository root in PowerShell 7. Review the CSV and update the audio credits
and in-game notices together.

```powershell
./LEGAL/Generate-AssetManifest.ps1
git diff -- LEGAL/asset-manifest.csv
```

The inventory tracks files and recorded credits. The project still lacks
complete rights documentation for artwork, two audio sources and the title.
