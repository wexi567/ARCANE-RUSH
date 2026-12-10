# ARCANE RUSH — art asset policy

The project uses ready-made, licensed art packs for every visible model, character, environment prop, spell mesh, particle texture and UI skin.

## Current imported packs

- Quaternius Ultimate Animated Character — wizard character and animation clips. Source: https://quaternius.com/packs/ultimatedanimatedcharacter.html. The included pack license record is `Assets/Art/ThirdParty/Quaternius/LICENSE.txt`.
- Quaternius Medieval Village — buildings, paths, rocks and bonfire. Source: https://quaternius.com/packs/medievalvillage.html.
- Quaternius 3D Card Kit - Fantasy — fireball and elemental models. Source: https://quaternius.com/packs/3dcardkitfantasy.html.
- Quaternius Fantasy Props — training dummy. Source: https://quaternius.com/packs/fantasypropsmegakit.html.
- Kenney Castle Kit — modular castle, towers, walls, gate, bridge, trees and siege props. Source: https://kenney.nl/assets/castle-kit. License record: `Assets/Art/ThirdParty/KenneyCastleKit/LICENSES/`.
- Kenney Particle Pack — ready-made particle sprites used by spell trails, impacts and elemental fields. Source: https://kenney.nl/assets/particle-pack. License record: `Assets/Art/ThirdParty/KenneyParticlePack/LICENSE.txt`.
- Kenney UI Pack — button and panel sprites. License record: `Assets/Art/ThirdParty/KenneyUI/LICENSE.txt`.

## Non-negotiable rules for future work

1. Do not create visible character, environment, weapon, projectile, spell or decoration meshes from Unity primitives or runtime-generated geometry.
2. Do not replace missing artwork with cubes, spheres, capsules, cylinders, generated textures or placeholder meshes.
3. Import complete ready-made assets (models, animations, VFX prefabs/textures, UI sprites and audio) and preserve the original source and license information.
4. Runtime code may place imported assets, attach colliders, drive existing animation clips, configure particle systems that use imported textures, and implement gameplay logic.
5. Every new asset pack must have a source URL and a license record in the repository before it is used in a release.
6. Keep the low-poly fantasy style coherent. Spell combat may take broad gameplay inspiration from Spellbreak, but must use original combinations and independently licensed assets.

The CI validator rejects Unity primitive mesh generation in project C# source. Unity Editor build and play-mode testing remain required for release readiness.
