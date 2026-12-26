# Release rights checklist

Use this checklist when reviewing a Windows or macOS release of
[Maelstrom - Event Horizon](../README.md). It records the evidence currently
available and the research still open.

## In the repository

- [x] [Asset inventory](asset-manifest.csv) with local SHA-256 values and source records.
- [x] [Third-party notices](THIRD-PARTY-NOTICES.md) with the recorded music credits, license links and changes.
- [x] In-game credits and the Godot license available from **F1** on the title screen.
- [x] [Sound effect sources](AUDIO-SOURCES.md) and [runtime sound implementation](PROCEDURAL-AUDIO.md).
- [x] [Privacy policy](../PRIVACY.md) covering both platforms.

## Open evidence

- [ ] Identify the creator, source and license of `game-over-alone.mp3` and `shield-impact.wav`.
- [ ] Confirm the source of `ship-explosion-retro.wav` against the provisional TinyWorlds credit.
- [ ] Record artwork origins and permissions for the images, icons and wordmark. A [declaration template](AUTHOR-ASSET-DECLARATION.md) is available.
- [ ] Preserve source files, licenses and conversion notes for converted audio where available.
- [ ] Document any title clearance review, including the markets it covers.

## Before publishing a new build

- [ ] Regenerate the [manifest](README.md#maintainers) and review newly added or changed files.
- [ ] Check the game's **F1** notices, the repository credits and the trailer credits against the actual media.
- [ ] Check the current [packaging and diagnostic instructions](../README.md) on each target platform.
- [ ] Keep licenses and signed contributor records with the release evidence. Store personal or confidential records privately.
