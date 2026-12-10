# ARCANE RUSH

ARCANE RUSH is a third-person elemental combat arena prototype built with Unity 6.3 LTS and C#.

## Current playable foundation

- Third-person movement with sprint, jump, double jump, dodge roll and mouse orbit camera.
- A rigged Quaternius wizard character with imported Idle, Walk, Run, Jump, Roll and Shoot animations.
- An asset-based medieval village arena: imported Quaternius buildings, paths, rocks and bonfire, plus Kenney Castle Kit walls, towers, gate, bridge, banners, siege engines and trees.
- The environment floor is assembled from imported path meshes. The player, training targets, spell projectiles, and visible map geometry use imported models rather than Unity primitive meshes.
- Spellbreak-inspired dual-gauntlet combat: equip separate elements for LMB and RMB, with independent cooldowns, primary/secondary selection, projectile and area spells, and reactive elemental combos.
- Five ready-asset gauntlets: Fire, Frost, Lightning, Wind and Stone. Each has a primary projectile and a secondary ability (elemental field or stone wall).
- Ten elemental field reactions: Firestorm, Shatterstorm, Sandstorm, Steam Burst, Magma Burst, Plasma Surge, Blizzard, Thunderstorm, Crystal Shatter and Seismic Charge.
- Spell projectiles use imported Quaternius elemental meshes and Kenney particle textures; area effects use imported particle textures.
- ESC pause menu with Resume, Controls, Settings, Return to Main Menu and Quit. Settings include saved master volume, mouse sensitivity, fullscreen and resolution.
- Main menu with Play, Controls, Settings and Quit, using Kenney UI sprites and an imported medieval environment showcase.
- Offline singleplayer training arena with imported training dummies.

## Controls

| Input | Action |
|---|---|
| WASD | Move |
| Shift | Sprint |
| Space | Jump / double jump |
| Ctrl | Dodge roll |
| Mouse | Aim / camera |
| LMB | Primary spell |
| RMB | Secondary spell |
| Q + mouse wheel | Select primary gauntlet |
| Alt + Q + mouse wheel | Select secondary gauntlet |
| 1-5 | Quick-select primary gauntlet |
| F1-F5 | Quick-select secondary gauntlet |
| B | Blink |
| Esc | Pause menu / back from settings |

## Ready-made art and licenses

All visible character, environment, prop, projectile and particle artwork in the current art pass comes from imported asset packs. Runtime code configures gameplay, collision and particle playback; it does not generate replacement character or environment meshes.

- Quaternius Ultimate Animated Character (wizard), Medieval Village, Fantasy Props and 3D Card Kit - Fantasy: CC0 1.0. Sources and license notes: `Assets/Art/ThirdParty/Quaternius/LICENSE.txt`.
- Kenney Castle Kit: CC0 1.0. Source and license notes: `Assets/Art/ThirdParty/KenneyCastleKit/LICENSES/`.
- Kenney Particle Pack: CC0. License: `Assets/Art/ThirdParty/KenneyParticlePack/LICENSE.txt`.
- Kenney UI Pack: CC0. License: `Assets/Art/ThirdParty/KenneyUI/LICENSE.txt`.

GLB assets are imported by Unity glTFast (`com.unity.cloud.gltfast`).

## Requirements

- Windows 10/11, x64.
- Unity 6.3 LTS (6000.3.x) to open and edit the project.

## Playing and updating

Download the latest ARCANE-RUSH-Launcher release asset, extract it to a writable folder and run `ARCANE RUSH Launcher.exe`. The launcher installs the game on first run, checks for updates and starts the installed game. Do not run it from inside the ZIP archive.

The external launcher checks the latest release manifests, downloads the game or launcher packages, validates archive paths and installs updates. In-game display and audio preferences are stored locally and persist between sessions. Saves and Unity persistent data are stored outside the game installation directory.

## Multiplayer

- Player-hosted matches for 2-8 players. The player who creates a room runs the authoritative game host on their own PC; Unity Relay only routes encrypted network traffic and avoids router port-forwarding.
- In the main menu choose Multiplayer, then Create Room or Join Room. The host enters a room name, password and player limit. Friends join by entering the exact room name and password.
- Lobby discovery checks the password verifier and exact game build version before connecting. Player movement is owner-authoritative and replicated; primary projectiles and secondary elemental fields are simulated by the host, with server-authoritative player damage and respawning.
- Unity Netcode for GameObjects provides player replication. Unity Lobby handles room discovery and Unity Relay provides NAT traversal. No dedicated game-server fleet is used.
- Offline singleplayer remains available without signing into Unity services.

### One-time Unity Gaming Services setup

Before online play can be used in a release build, link this Unity project to a Unity Cloud project in **Edit > Project Settings > Services** and enable **Authentication**, **Lobby**, and **Relay** in the Unity Dashboard. Players can then sign in anonymously; no player account creation UI is required. The host's PC runs the actual match simulation.

## Build and verification

GitHub Actions validates the project, imports the GLB assets through Unity glTFast, builds the Windows game with both scenes, compiles the self-contained .NET launcher and publishes a release. The CI build verifies compilation and packaging; it does not replace a Windows playtest of combat feel, camera, animation and updater behavior.
