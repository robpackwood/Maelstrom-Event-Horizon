# Maelstrom – Event Horizon

An offline arcade space shooter for Windows and macOS, built with Godot 4 and C#. Break up asteroid fields, rescue stranded ships and survive four dodge trials and six alien bosses. The waves keep coming as you compete for a place in the local top ten.

**[Watch the two-minute gameplay trailer](https://raw.githubusercontent.com/robpackwood/Maelstrom-Event-Horizon/master/Media/EventHorizon-Trailer.mp4)** · [Local MP4](Media/EventHorizon-Trailer.mp4) · [Controls](#default-controls) · [Build from source](#build-from-source)

![The title menu, pilot rankings and guide to hazards and pickups](Screenshots/Title.png)

## Play the packaged game

The [packaging script](Packaging/Build.ps1) produces both files locally. A source checkout includes the trailer and screenshots. Build outputs are excluded from Git.

| Platform | File | How to play |
| --- | --- | --- |
| Windows x64 | `ExecutableBuilds/win-x64/EventHorizon.exe` | Double-click the EXE. This single file includes the game and runtime. |
| macOS on Apple Silicon or Intel | `ExecutableBuilds/macOS/EventHorizon.zip` | Copy the ZIP to a local folder on your Mac. Extract it with Archive Utility and open **Maelstrom - Event Horizon.app**. |

On Windows, the launcher unpacks each new build once into `%LOCALAPPDATA%\MaelstromEventHorizonGodot\Builds\<build-id>`. Later launches reuse that copy. On macOS, extract each new ZIP into an empty folder to avoid mixing versions. The Mac build is ad hoc signed for local testing. See [Mac signing](#mac-signing) for distribution details.

## Start a run

Choose **Play** and press **Enter** or **Return**. On the title screen, move with Up and Down, adjust settings with Left and Right, and confirm with Enter. You can also click a menu row or volume bar. After a minute of inactivity a 30-second autopilot demo starts. Press any key or click to return.

### Default controls

| Keys | Action |
| --- | --- |
| Enter / Return | Select a menu item, save a pilot name or return to the title from Game Over |
| Left / Right | Turn |
| Space | Thrust |
| Up | Fire once per press |
| Down | Hold shield |
| H | Hyperspace |
| P | Pause or resume |
| M | Mute or unmute |
| F11 | Toggle full screen |
| Escape | Open the exit prompt during a run or quit from the title |
| F1 | Open credits from the title |

**At the exit prompt, Enter continues your run and Escape ends it.** In **Controls**, select an action, press Enter and then press the new key. Assigning an occupied key swaps the two bindings. R restores defaults and Escape goes back. A gameplay binding for M or F11 takes priority during flight.

## Waves and upgrades

| Asteroids, fighters and a black hole on wave 13 | Leaving a cleared wave |
| --- | --- |
| ![Five fighters and a black hole close in on the ship](Screenshots/Hazards.png) | ![The camera follows the ship past a blue planet](Screenshots/ExitFlight.png) |

Shoot every asteroid fragment, destroy incoming fighters and collapse black holes. Avoid homing mines and shoot supernovas before they detonate. The five fighter types are Raider, Interceptor, Wisp, Bulwark and Lancer. The guide at the bottom of the title screen cycles through their tactics.

- **Shoot** comets, floating cash bonuses and multipliers to claim them.
- **Fly through** canisters for equipment and collect rare items such as time freeze, smart bombs and Ricochet Arena. In Ricochet Arena, objects bounce off the edges.
- **Rescue** a spinning ship by touching it. The **Ships** display starts with three reserves and holds up to five. You can still fly with an empty reserve until your current ship is destroyed.

Temporary upgrades last for the rest of the current wave and four full regular waves. The labels turn yellow with two waves left and red with one. Losing a ship clears its equipment.

## Bonus stages and bosses

With **Bonus Stages** and **Boss Fights** enabled, every fifth wave is a dodge trial and the next wave is a boss encounter. Turning either option off replaces those encounters with ordinary asteroid fields.

| Shifting Slalom | Sludge Maw |
| --- | --- |
| ![Flying through gaps between rows of asteroids](Screenshots/SlalomGates.png) | ![Sludge Maw firing at the ship in wave six](Screenshots/SludgeMaw.png) |

| Trial wave | Dodge trial | Boss wave | Boss |
| --- | --- | --- | --- |
| 5 | Diagonal Metal Storm | 6 | Sludge Maw |
| 10 | Quad-Cross Crossfire | 11 | Eye Tyrant |
| 15 | Shifting Slalom | 16 | Bone Broodmother |
| 20 | Spiral Swarm | 21 | Void Leech |
| 25 | Diagonal Metal Storm | 26 | Dread Harvester |
| 30 | Quad-Cross Crossfire | 31 | Solar Warden |
| 35 | Shifting Slalom | 36 | Sludge Maw rematch |

The game continues past wave 36. The four trials and six bosses keep cycling, with tougher boss rematches. In a trial, guns and shields are offline. Each dodged asteroid earns $500. A collision ends the trial for $0 and preserves your ship. Boss waves begin with a three-second countdown. Watch the health bar and learn each firing pattern.

For practice, type `BONUS` or `BOSS` on the title screen to play only that type of encounter. Practice runs skip the wave recap and the pilot rankings.

## Bank cash and save scores

| Wave recap | Local rankings |
| --- | --- |
| ![Wave earnings and bonuses deposited into the bank](Screenshots/Summary.png) | ![Game Over with a new top score for pilot COMET](Screenshots/GameOver.png) |

Some hits and kills credit the score immediately. The wave recap adds **wave earnings + (level bonus + comet cash) × multiplier**. The level bonus starts at $2,000 and drops by $50 every five seconds. When the recap prompts you to continue, press Enter to deposit any remaining cash and start the next wave.

After a regular run, you qualify if there are fewer than ten scores or you beat the lowest score in the full table. Enter up to 12 characters and press Enter to save. A blank name becomes `PLAYER`. Ties favor the earlier entry. To erase the local table, choose **Clear High Scores** and press Enter to confirm or Escape to cancel.

Your key bindings, display and audio settings, stage switches and scores are stored locally in `controls.json`, `display.json` and `highscores.json` under the [Godot user directory](https://docs.godotengine.org/en/stable/tutorials/io/data_paths.html). Mute lasts until you quit. Every regular run starts at wave one. See the [privacy policy](PRIVACY.md) for details about local data and how to clear it.

| Platform | Profile directory |
| --- | --- |
| Windows | `%APPDATA%\MaelstromEventHorizonGodot` |
| macOS | `~/Library/Application Support/MaelstromEventHorizonGodot` |

## Sound and credits

Adjust **Music** and **Sound FX** separately. Select **Wave Track** and use Left and Right to preview the 18-track rotation. Moving away restores the title music. The game also uses dedicated boss, victory, recap and game-over tracks, recorded effects and synthesized cues.

Press **F1** on the title screen for the current track and music credits. Use Left or Right for the Godot license and Escape to return. See the [audio catalog](Audio/AudioCatalog.cs), [third-party notices](LEGAL/THIRD-PARTY-NOTICES.md) and [asset records](LEGAL/README.md).

## Build from source

1. Install **Godot 4.7.2 .NET** and the **.NET 10 SDK** for the editor’s architecture.
2. From the repository root, run `dotnet build EventHorizon.slnx`. Open [EventHorizon.slnx](EventHorizon.slnx) in your IDE to work on the C# code.
3. Import [project.godot](project.godot) in Godot, open the project and press **F5** to play.

On Windows on ARM with the x64 Godot editor, put the x64 SDK first in the editor process’s path. The packaging script handles this automatically. To do it for an interactive PowerShell session, set these values before starting the editor.

```powershell
$env:DOTNET_ROOT = 'C:\Program Files\dotnet\x64'
$env:Path = "$env:DOTNET_ROOT;$env:Path"
```

### Build both packages

On Windows, install the matching Godot .NET export templates. Run the following in PowerShell from the repository root, using the path to your .NET editor executable.

```powershell
$env:GODOT4 = 'C:\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe'
.\Packaging\Build.ps1 -Target Both
```

Use `-Target Windows` or `-Target macOS` to rebuild one package. You can also pass `-Editor` to override `GODOT4`. The script keeps export logs, the unpacked Windows export and the intermediate Mac ZIP in `artifacts/Godot`. Take the finished packages from `ExecutableBuilds`.

### Mac signing

The Windows build script runs [Sign.ps1](Packaging/macOS/Sign.ps1) after export to address a [Godot signing issue on macOS 26](https://github.com/godotengine/godot/issues/124317). On first use it downloads [rcodesign 0.29.0](https://github.com/indygreg/apple-platform-rs/releases/tag/apple-codesign%2F0.29.0) and checks the download’s SHA-256. It signs the main executable, checks the encoded entitlements for both architectures and preserves Unix execute permissions in the ZIP.

For a direct export on macOS, use Xcode’s `codesign`. The local ZIP has no Developer ID signature or notarization. Before public distribution, follow [Godot’s macOS signing and notarization guide](https://docs.godotengine.org/en/stable/tutorials/export/exporting_for_macos.html) and review the [release checklist](LEGAL/CERTIFICATION-READINESS.md).

## Run diagnostics

Both checks use a temporary profile, so they leave your settings and scores intact.

- `--check-wave` covers flight, firing, shields, pause, hyperspace, asteroid splitting, the departure camera, banking into wave two, respawn, game over and saving a pilot.
- `--check-game` also checks audio decoding, menus, profile reloads, practice modes, the demo, both trial outcomes, all six bosses and a stronger rematch. Scripted collisions and target clearing accelerate the run through the start of wave 37.

For the packaged Windows game, run this in PowerShell at the repository root.

```powershell
$exe = '.\ExecutableBuilds\win-x64\EventHorizon.exe'
$check = Start-Process -FilePath $exe -ArgumentList '--headless -- --check-game' -Wait -PassThru -WindowStyle Hidden
$check.ExitCode
```

For the Mac build, run this in Terminal in the folder containing the extracted app.

```sh
"./Maelstrom - Event Horizon.app/Contents/MacOS/Maelstrom - Event Horizon" --headless -- --check-game
```

Exit code 0 indicates success. The full check writes `Game check passed.` to the Godot log. To refresh the screenshots, run a graphical build from the repository root with `& $env:GODOT4 --path . -- --check-game`. The check writes PNGs to `artifacts/Godot`. Use `--check-wave --capture-exit` to capture the departure sequence at 60 frames per second in `artifacts/Godot/Departure`.

## Gameplay trailer

The [trailer](Media/EventHorizon-Trailer.mp4) opens with asteroid combat and ship upgrades. The four dodge trials start at **0:56**, followed by all six bosses at **1:16** and the departure flight at **1:51**. The soundtrack is **Persevere** by Vitalezzz, mixed with the game’s effects. See the [audio credits](LEGAL/AUDIO-CREDITS.txt).

The [director](TrailerDirector.cs) sets up each encounter in the running game. A [scripted pilot](TrailerPilot.cs) flies with damage protection for filming. Both tools use a temporary profile and compile only in editor builds.

To make a fresh trailer, build the Debug configuration and use the graphical .NET editor. From the repository root, record at 30 fps, then mix and encode with FFmpeg on your path. The extra capture frame lets the director report completion. The [encoder](Packaging/EncodeTrailer.ps1) keeps exactly 3,600 frames.

```powershell
New-Item -ItemType Directory -Force -Path artifacts/Trailer | Out-Null
$record = '--disable-vsync --write-movie artifacts/Trailer/trailer.avi --fixed-fps 30 --quit-after 3601 -- --trailer'
Start-Process -FilePath $env:GODOT4 -ArgumentList $record -Wait -WindowStyle Hidden
.\Packaging\EncodeTrailer.ps1
```

## Project layout

- [FlightDeck.cs](FlightDeck.cs) runs the simulation at 120 Hz. [Application](Application/) handles encounters and input, [Domain](Domain/) defines the game objects, and [Infrastructure](Infrastructure/) provides local storage and randomness.
- [Rendering](Rendering/) draws the 1280 × 720 playfield, menus and overlays. Twelve backgrounds pan behind layers of drifting stars. At the end of a wave the camera tracks the departing ship.
- [GameAssets.cs](GameAssets.cs) loads embedded art and audio from [Assets](Assets/). [GameAudio.cs](Audio/GameAudio.cs) handles playback, overlapping effects and synthesized cues.
- [PilotProfile.cs](PilotProfile.cs) connects the JSON stores to Godot’s user directory. [WaveCheck.cs](WaveCheck.cs) drives the automated checks and screenshots.
