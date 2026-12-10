# ARCANE RUSH

A low-poly third-person magic arena and parkour game prototype built with Unity 6 LTS and C#.

## Current prototype

- Third-person movement: sprint, jump, double jump, air control and roll.
- Orbit camera controlled by the mouse.
- Hold Q to open the spell selector; use the mouse wheel to choose a spell; release Q to cast.
- Initial spells: Fireball, Stone Wall, Tornado, Lightning, Ice Shard, Ice Floor, Wind Blast and Blink.
- Training dummies with health and hit feedback.
- Low-poly fantasy arena with fortress walls, towers, arches, rune floor, central obelisk, glowing crystals, torches and parkour routes.
- Real Kenney Castle Kit 2.0 models: modular tower sections, gate, bridge, siege engines, banners, trees and rocks (CC0).
- Low-poly mage character and reinforced wooden training targets.
- Emissive spell projectiles, trails, animated vortex rings and lightning effects.

## Third-party assets

The prototype includes selected models from Kenney Castle Kit 2.0. They are licensed under CC0 1.0; the original license text and asset attribution are stored in `Assets/Art/ThirdParty/KenneyCastleKit/`. Source: https://kenney.nl/assets/castle-kit.

## Requirements

- Windows 10/11, x64.
- Unity 6 LTS (6000.3 or newer) for opening the project in the editor.

## Playing

Download the latest ARCANE-RUSH-Launcher release asset, extract it to a writable folder and run ARCANE RUSH Launcher.exe. The launcher installs the game on first run and then starts it. Do not run it from inside the ZIP archive.

## Updating

ARCANE RUSH uses a separate Windows launcher, following the same update architecture as Random RPG:

1. The launcher checks launcher_version.json and version.json from the latest GitHub Release.
2. It compares the installed launcher and game versions with the published manifests.
3. It downloads the relevant ZIP package, validates archive paths and installs the files.
4. If the launcher itself must be replaced, a PowerShell helper waits for the old process to exit, copies the new launcher and restarts it.
5. The launcher starts the game only after the installed version is ready.

Game saves and Unity persistent data are stored outside the game installation folder and are not overwritten by game updates. Keep the launcher folder writable by your Windows account.

## Controls

| Input | Action |
|---|---|
| WASD | Move |
| Shift | Sprint |
| Space | Jump / double jump |
| Ctrl | Roll |
| Mouse | Orbit camera |
| Hold Q | Spell selector |
| Mouse wheel (while Q is held) | Select spell |
| Release Q | Cast |
| Esc | Release/lock cursor |

## Multiplayer direction

The intended online model is player-hosted sessions for up to 8 players (host-client), with Steam lobbies/invites and Steam Networking Sockets. There will be no dedicated-server fleet. Offline singleplayer must remain usable without Steam or an internet connection. Networking is not implemented yet.

## Development

The public GitHub repository contains the Unity project and publishes Windows game and launcher packages through GitHub Actions. The release workflow validates the project, builds the Windows game, compiles a self-contained .NET launcher and publishes stable update manifests. Unity play-mode and end-to-end updater testing still need to be performed on a Windows PC.
