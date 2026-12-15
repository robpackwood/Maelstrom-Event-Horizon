# Maelstrom - Event Horizon

An original WPF arcade game inspired by the structure and feel of the classic Macintosh game Maelstrom. It uses original artwork, procedural effects, synthesized sound effects, and per-wave procedural music.

## Privacy

Maelstrom: Event Horizon is an offline game with no advertising, analytics, or
telemetry. See the [Privacy Policy](PRIVACY.md) for details about locally saved
high scores and preferences.

## Build and run

```powershell
dotnet build .\MaelstromEventHorizon.slnx
dotnet run --project .\MaelstromEventHorizon\MaelstromEventHorizon.csproj
```

## Performance checks

Run the offline benchmark from the repository root on Windows.

```powershell
dotnet run --project .\tools\FrameBench -c Release
```

FrameBench reports sound generation and view construction times, then measures 360 frames per scene after a 90-frame warmup. The frame measurements cover animation and WPF drawing commands on the UI thread. They exclude rasterization, display refresh and audio playback. View construction uses the loose assets in the repository and excludes executable extraction.

To check visual and audio output across changes, save each run's output and compare the `Pixels` and `Audio` lines on the same machine with the same fonts, runtime and assets. These hashes cover the synthesized clips, representative scenes, viewport resizing, every boss frame and samples from the seeded demo. Run several times under similar load before comparing timing results.

To save PNGs of the test scenes, set `$env:MAELSTROM_FRAME_OUTPUT = "artifacts/frames"` before running FrameBench. Use a different folder for each comparison. Image encoding runs outside the timed loops. Clear the variable with `$env:MAELSTROM_FRAME_OUTPUT = $null` to stop saving images.

## Packaged executable

The self-contained Windows x64 build is available at
[`ExecutableBuilds/win-x64/MaelstromEventHorizon.exe`](ExecutableBuilds/win-x64/MaelstromEventHorizon.exe).
It includes the .NET runtime and game assets, so no separate installation is required.

Regenerate it from the repository root with:

```powershell
dotnet publish .\MaelstromEventHorizon\MaelstromEventHorizon.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:PublishDir=..\ExecutableBuilds\win-x64\
```

## Controls

- Left Arrow: turn counter-clockwise
- Right Arrow: turn clockwise
- Spacebar: thrust forward
- Up Arrow: fire
- Down Arrow: shield
- H: hyperspace jump
- P: pause
- Escape: confirm leaving the current run and return to the title screen
- Enter: start or restart

Choose **Controls** on the title screen to rebind every gameplay action. Bindings are saved for the current Windows user. Use the title screen's **Quit** menu option to close the application.

The title screen also provides separate **Music** and **Sound FX** sliders. Select either slider with Up/Down and adjust it with Left/Right; both levels are saved for the current Windows user.

## Gameplay

Clear escalating asteroid waves, fight two classes of pursuing fighters, and survive homing mines, black holes, and supernovas. Homing mines track the ship and require five direct shots to destroy. Black holes have a 12.5% chance to appear after wave 1, gently pull the ship off course, collapse when shot, and destroy the ship on contact. Canisters drift in from the edge and contain rapid fire, air brakes, luck, triple fire, long range, shield energy, enemy freeze, a smart bomb, Ricochet Arena, or Giant Ship. Shoot floating score bonuses, multipliers, and fast bonus comets before they escape.

Giant Ship doubles the player's visual size and collision footprint across wave transitions. The first otherwise lethal non-black-hole hit shrinks the ship to normal size, leaves it alive with brief invulnerability, and plays an original descending transformation jingle. A regular-size ship is destroyed by the next unprotected lethal hit as usual.

Every fifth wave is a weapons-off dodge trial. Diagonal Metal Storm, Quad-Cross Crossfire, Shifting Slalom, Spiral Swarm, 3D Warp Tunnel, and 3D Orbital Dive rotate between appearances while their speed and density continue to rise. Firing and shields are unavailable, stored shield energy is preserved, each avoided hazard earns $500, and one collision fails the trial for $0 without costing a ship.

Each dodge trial is followed by a dedicated alien boss encounter. The Sludge Maw, Eye Tyrant, Bone Broodmother, Void Leech, Dread Harvester, and Solar Warden cycle through different pursuit, orbit, charge, fan, radial, and spiral-shot patterns. Later encounters increase boss health, speed, and firing tempo. A warning siren and intense music announce each boss round, and defeating the creature banks an escalating boss bounty through the normal wave recap.

Ricochet Arena seals the playfield with illuminated rails and replaces edge wrapping with wall reflection for the player, enemies, ordinary asteroids, hazards, pickups, comets, debris, particles, and projectiles. Every shot becomes a rotating striped beach ball and bounces until its normal lifetime expires. Bonus-stage fly-through asteroids retain their one-pass exit behavior so the dodge stage can still finish. The arena remains active until the current wave ends.

Waves can also produce a rare spinning rescue ship modeled after the player's craft. Touch it before it leaves to gain an extra life.

Each wave independently has roughly a one-in-three chance to produce one item-canister event, one score multiplier, and one bonus-comet event. Item and comet events each have a 7.5% chance to become a storm with 5-10 arrivals. Standard and storm comets are worth $500, $1,000, $2,000, $3,000, $4,000, or $5,000 and ring up with an on-screen value and cha-ching sound. No event category can trigger more than once in the same wave; Luck of the Irish guarantees any event that has not yet appeared.

Scores are shown as dollars and remain pending during play. After a wave, ordinary earnings and multiplied comet cash are counted into the bank on a summary screen. Deposits over $10,000 trigger a cash-confetti bonus, and every $100,000 in the bank awards an extra life.

The game keeps a persistent top-ten pilot table. Qualifying players enter a name after the run; scores are stored under the current Windows user's local application data folder.

Every wave receives a deterministic stereo arrangement with its own tempo, key, progression, melody pattern, bass line, and timbre. Bonus stages use a faster, more intense arrangement. Twelve embedded deep-space scenes rotate with parallax stars, per-wave drift, color grading, and later-cycle mirroring. The Graphics option adjusts lighting, trails, and particle detail. The renderer prepares several texture sizes for ships and asteroids to reduce shimmer during rotation and zoom.

The bundled CC0 tracks remain available as audio fallbacks: "Through The Universe" and "Singularity (Action)" by Vitalezzz, sourced from OpenGameArt.
