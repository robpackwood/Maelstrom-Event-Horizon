# Game and trailer audio

The game embeds **27 music tracks** and **38 sound recordings**. The tables
below link each work to its source where known. See [third-party notices](THIRD-PARTY-NOTICES.md)
for the [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) credits and
changes. CC0 refers to [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/).

## Wave music

The [playlist](../Audio/AudioCatalog.cs) repeats every 18 waves. The table
shows the normal rotation before [stage-specific choices](../Application/Services/Waves/WaveSpawnService.cs).
The title screen plays **Robotic**. The trailer uses **Persevere**.

| Position | Work and source | Credited artist | License |
| --- | --- | --- | --- |
| 1 | [Persevere](https://opengameart.org/content/persevere) | Vitalezzz | CC0 |
| 2 | [GSF Discovery](https://opengameart.org/content/gsf-discovery) | Vitalezzz | CC0 |
| 3 | [Trance Battle](https://opengameart.org/content/trance-battle) | MintoDog | CC0 |
| 4 | [Star On The Horizon](https://opengameart.org/content/star-on-the-horizon) | Vitalezzz | CC0 |
| 5 | [Trance Boss Battle](https://opengameart.org/content/trance-boss-battle) | MintoDog | CC0 |
| 6 | [Emergency!](https://opengameart.org/content/outer-space-music-pack) | Leonardo Paz | CC BY 4.0 |
| 7 | [Magic Space](https://opengameart.org/content/magic-space) | CodeManu | CC0 |
| 8 | [The Calm Unknown](https://opengameart.org/content/full-orchestral-soundtrack-8-tracks-1436) | Dizzy Crow / Daniel Michel | CC BY 4.0 |
| 9 | [Anti Entity (loop)](https://opengameart.org/content/anti-entity) | TAD | CC BY 4.0 |
| 10 | [Space Boss Battle](https://opengameart.org/content/space-boss-battle) | MintoDog | CC0 |
| 11 | [Outworld](https://opengameart.org/content/outworld) | Vitalezzz | CC0 |
| 12 | [Joining Forces](https://opengameart.org/content/joining-forces) | Vitalezzz | CC0 |
| 13 | [Robotic](https://opengameart.org/content/robotic-soundtrack) | Fato Shadow | CC BY 4.0 |
| 14 | [Anti Entity (original)](https://opengameart.org/content/anti-entity) | TAD | CC BY 4.0 |
| 15 | [Stillness of Space](https://opengameart.org/content/outer-space-music-pack) | Leonardo Paz | CC BY 4.0 |
| 16 | [Virtual Rush (loop)](https://opengameart.org/content/virtual-rush) | Vitalezzz | CC0 |
| 17 | [Subspace (loop)](https://opengameart.org/content/subspace) | Vitalezzz | CC0 |
| 18 | [The Rift (loop)](https://opengameart.org/content/the-rift) | Vitalezzz | CC0 |

## Other music

Boss fights have their own track. With bosses disabled, regular waves in boss
slots use **Space Battle**. With bonus stages disabled, waves 5 and 10 keep
their normal music and later bonus slots use **Party Sector**. The
[music player](../Audio/GameAudio.cs) uses a fallback if a track fails to
load. The wave-complete fanfare plays once.

| Use | Work and source | Credited artist | License |
| --- | --- | --- | --- |
| Boss fight | [Heavy Boss Battle 1](https://opengameart.org/content/heavy-boss-battle-1) | MintoDog | CC0 |
| Disabled boss slot | [Space Battle](https://opengameart.org/content/space-battle) | MintoDog | CC0 |
| Disabled bonus slot after wave 10 | [Party Sector](https://opengameart.org/content/party-sector) | Joth | CC0 |
| Wave complete | [Victory Party](https://opengameart.org/content/victory-party) | Of Far Different Nature | CC BY 4.0 |
| Standard recap, game-over fallback | [Space Music](https://opengameart.org/content/space-music-3) | Nia Mi | CC0 |
| Cash bonus recap | [Our Expanse (loop)](https://opengameart.org/content/our-expanse) | Bobjt | CC0 |
| Game over | Alone | Unknown | Unknown |
| Boss and cash bonus fallback | [Singularity (Action)](https://opengameart.org/content/singularity-0) | Vitalezzz | CC0 |
| General music fallback | [Through The Universe](https://opengameart.org/content/through-the-universe) | Vitalezzz | CC0 |

## Sound effects

The [sci-fi pack](CC0-SCI-FI-SFX.md) supplies 23 of the 38 recordings.
[Procedural audio](PROCEDURAL-AUDIO.md) covers the other cues and fallbacks.

| Game cue | Work and source | Credited artist | License |
| --- | --- | --- | --- |
| Multiple cues | [60 CC0 Sci-Fi SFX](https://opengameart.org/content/60-cc0-sci-fi-sfx) | rubberduck | CC0 |
| `Coin` | [Purchasing Sound Effect](https://opengameart.org/content/purchasing-sound-effect) | Spring Spring | CC0 |
| `BonusVoice` | [Game Voice](https://opengameart.org/content/game-voice) | Tim Rockk | CC0 |
| `CometSpawn` | [Fire Crackling](https://opengameart.org/content/fire-crackling) | Eric Skiff | CC0 |
| `EnemyWarning` | [Alarm](https://opengameart.org/content/alarm-2) | Frenchyboy | CC0 |
| `EnemyDestroyed` | [Mechanical Explosion](https://opengameart.org/content/mechanical-explosion) | Spring Spring | CC0 |
| `Life` | [8bit fanfare jingle “The Lick”](https://opengameart.org/content/8bit-fanfare-jingle-the-lick) | Haley Halcyon | CC0 |
| `Pickup` | [Power Up, Level Up #beansjam](https://opengameart.org/content/power-up-level-up-beansjam) | Quitschie | CC0 |
| `RescueCelebration` | [English pronunciation of “thank you”](https://commons.wikimedia.org/wiki/File:En-us-thank_you_1.ogg) | Unlisted | CC0 |
| `RicochetBounce` | [bung_01 (Boings)](https://opengameart.org/content/boings) | EZduzziteh | CC0 |
| `Shield` | [Space Ship Shield Sounds](https://opengameart.org/content/space-ship-shield-sounds) | bart | CC0 |
| `ShieldImpact` | Shield impact | Unknown | Unknown |
| `ShieldSave` | [Joyful - Hesitant - Nice](https://freesound.org/people/Sadiquecat/sounds/801283/) | Sadiquecat | CC0 |
| `ShipCrash` | [Explosion](https://opengameart.org/content/explosion-0) | TinyWorlds | CC0 (provisional) |
| `SludgeMawHit` | [Gastric Distress](https://opengameart.org/content/gastric-distress) | LFA | CC0 |
| `SupernovaDetonation` | [Basic Sound Effects](https://opengameart.org/content/basic-sound-effects) | n4 | CC0 |

## Evidence

The [manifest](asset-manifest.csv) maps the files to these credits, including
the [recorded source evidence](ASSET-PROVENANCE.md). The game-over music
and shield impact still need sources and licenses. The association between
the ship crash and TinyWorlds’ “Explosion” is provisional.
