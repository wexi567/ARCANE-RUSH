# ARCANE RUSH

A low-poly third-person magic arena + parkour game prototype built with Unity 6 LTS and C#.

## Current prototype scope

- Third-person CharacterController movement: sprint, jump, double jump, air control, and roll.
- Orbit camera controlled by the mouse.
- Hold `Q` to open the spell selector; use the mouse wheel to choose a spell; release `Q` to cast.
- Initial spell implementations: Fireball, Stone Wall, Tornado, Lightning, Ice Shard, Ice Floor, Wind Blast, and Blink.
- Training dummy with health and hit feedback.
- Editor menu to generate a basic test arena and player rig.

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
| Release Q | Cast selected spell |
| Esc | Release/lock cursor |

## Multiplayer direction

The intended online model is player-hosted sessions for up to 8 players (host-client), with Steam lobbies/invites and Steam Networking Sockets. There will be no dedicated-server fleet. Offline singleplayer must remain usable without Steam or an internet connection. Networking is not implemented in this starter commit.

## Development status

This is the first source-code foundation, not a finished game build. Steam integration, authoritative multiplayer combat, polished art/audio, game modes, progression, and automated Unity compilation/tests remain future work. Do not treat the repository as build-verified until it has been opened and tested in the target Unity editor.
