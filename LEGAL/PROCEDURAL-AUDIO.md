# Runtime sound effects

Windows and macOS share the same C# sound library. The game defines
[76 sound cues](../Domain/Enums/SoundCue.cs). The [audio catalog](../Audio/AudioCatalog.cs)
maps 39 cues to 38 recordings. Two Solar Warden cues share one
[recording](CC0-SCI-FI-SFX.md). The remaining 37 cues use synthesis directly.

## Synthesis

[SynthSoundEffectLibrary](../Infrastructure/Audio/SynthSoundEffectLibrary.cs)
builds 48 kHz, 16-bit stereo buffers from oscillators, envelopes, filters and
deterministic noise. Examples include player fire, engine thrust and
asteroid breakup. Announcer cues reuse existing synthesized sounds.

## Playback

[GameAudio](../Audio/GameAudio.cs) loads a recording when a cue has one
and falls back to synthesis if loading fails. The supernova detonation uses
the nova buffer as its fallback. The player caches decoded buffers and
recordings so repeated effects can reuse them.

Godot mixes up to 24 one-shot effects at once. When all 24 players are
busy, the oldest sound gives way to the next one. Engine thrust loops on
a separate player and changes volume with thrust intensity. Music has its
own player and volume control.

See the [audio sources](AUDIO-SOURCES.md) for the recordings. The
[asset manifest](asset-manifest.csv) lists files shipped as game assets.
The synthesized sounds are generated at runtime from the code linked above.
