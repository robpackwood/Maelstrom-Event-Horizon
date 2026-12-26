# Maelstrom - Event Horizon privacy policy

Published by mroblivious. Updated December 26, 2026 for the Windows and macOS game.

Maelstrom - Event Horizon is an offline, single-player game. There are no accounts,
ads, analytics, telemetry or online leaderboards. The game does not send your
name, scores, settings or gameplay data to the publisher or third parties.

## What the game saves

| Local file | Contents | Purpose |
| --- | --- | --- |
| `highscores.json` | Up to ten pilot names, scores, waves reached and local dates and times | Show the top ten on this device |
| `controls.json` | Your keyboard bindings | Restore the keys you assigned |
| `display.json` | Full-screen, graphics and frame-rate settings, music and effects volume, and the bonus and boss stage switches | Restore your preferences |

Anyone looking at the title screen or game-over screen can see the pilot table.
Choose a fictional call sign, especially for a child or on a shared device. You
can leave the name blank and press Enter to save as `PLAYER`. No real name,
contact details, location, payment details, microphone or camera access are
needed to play.

## Where the data lives

The game uses the current operating system account's [Godot profile](PilotProfile.cs).

| Platform | Profile folder |
| --- | --- |
| Windows | `%APPDATA%\MaelstromEventHorizonGodot` |
| macOS | `~/Library/Application Support/MaelstromEventHorizonGodot` |

The files are plain JSON. They remain until overwritten or removed. Godot can
also write local diagnostic logs here. The Windows launcher stores extracted
program files separately under `%LOCALAPPDATA%\MaelstromEventHorizonGodot\Builds`.
Deleting that cache does not erase your profile.

The game does not sync or remotely back up these files. Your own device backups
or file-sharing settings can still copy them. The publisher has no remote copy
to retrieve or erase.

## Inspect, reset or delete

- Choose **Clear High Scores** on the title screen and press Enter to confirm.
- Choose **Controls** and press R to restore the default keys.
- To inspect or remove a specific file, close the game and open the profile
  folder above. On Windows, paste the path into File Explorer. On macOS, use
  Finder’s **Go → Go to Folder**.
- To reset all local game data, close the game and remove that profile folder.
  You can make a private copy of the JSON files first if you want a backup.

## Contact

The [project issue tracker](https://github.com/robpackwood/Maelstrom-Event-Horizon/issues)
is public. Leave personal information out of reports and review any screenshots
or logs before posting. This page will be revised if the game's data handling changes.
