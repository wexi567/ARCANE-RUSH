# ARCANE RUSH

A low-poly third-person magic arena + parkour game prototype built with Unity 6 LTS and C#.

## Current prototype scope

- Third-person CharacterController movement: sprint, jump, double jump, air control, and roll.
- Orbit camera controlled by the mouse.
- Hold `Q` to open the spell selector; use the mouse wheel to choose a spell; release `Q` to cast.
- Initial spell implementations: Fireball, Stone Wall, Tornado, Lightning, Ice Shard, Ice Floor, Wind Blast, and Blink.
- Training dummy with health and hit feedback.
- In-game Windows updater connected to GitHub Releases. It checks for a newer prototype, downloads the release ZIP, closes the game, replaces the installed files, and starts the updated build.
- Procedurally generated low-poly fantasy arena: fortified perimeter, corner towers, arches, rune floor, central obelisk, glowing crystals, torches and raised parkour routes.\n- Detailed low-poly mage character model with robe, armor, hood, glowing eyes, chest rune and staff.\n- Reinforced wooden training targets with visible hit core and armor details.\n- Improved spell presentation: emissive projectile materials, light sources, projectile trails, animated vortex rings and lightning strikes.

## Requirements

- Unity 6 LTS (6000.3 or newer recommended)
- Windows 10/11

## Getting started

1. Clone this repository.
2. Open the repository root in Unity Hub using a Unity 6 LTS editor.
3. Wait for the project to import.
4. Use `ARCANE RUSH > Create Prototype Arena` in the Unity menu.
5. Open `Assets/Scenes/PrototypeArena.unity` and press Play.

If Unity asks about the input backend, set **Active Input Handling** to **Both** or **Input Manager (Old)** in Project Settings > Player, then restart the editor.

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

## Updating the Windows build

- The game checks the newest published GitHub release when it starts.
- If a newer build exists, an update panel appears in the upper-right corner.
- Choose **Pobierz i zainstaluj** to download and install it. The game closes during replacement and then starts again.
- Keep the game folder writable by your Windows account. Do not run the game directly from inside the ZIP archive.
- Updates are delivered through GitHub Releases; each Windows build is assigned its own `prototype-N` version.

## Multiplayer direction

The intended online model is player-hosted sessions for up to 8 players (host-client), with Steam lobbies/invites and Steam Networking Sockets. There will be no dedicated-server fleet. Offline singleplayer must remain usable without Steam or an internet connection. Networking is not implemented yet.

## Development status

This is an early playable prototype, not a finished game. Steam integration, authoritative multiplayer combat, final character animation, environment art polish, audio, game modes, and progression remain future work. The GitHub Actions workflow validates the project and builds/publishes the Windows prototype; Unity play-mode and in-game updater testing still need to be performed on a Windows PC.
