#!/usr/bin/env python3
"""Structural checks for ARCANE RUSH; Unity CI remains the authoritative compile/build check."""

from pathlib import Path
import json
import re
import struct
import sys
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
REQUIRED_FILES = [
    "README.md",
    "ProjectSettings/ProjectVersion.txt",
    "Packages/manifest.json",
    "Assets/Editor/PrototypeArenaBuilder.cs",
    "Assets/Editor/MainMenuBuilder.cs",
    "Assets/Editor/ReadyAssetImporter.cs",
    "Assets/Editor/ArcaneRushBuild.cs",
    "Assets/Art/ThirdParty/KenneyCastleKit/Models/tower-square-base.fbx",
    "Assets/Art/ThirdParty/KenneyCastleKit/Models/wall.fbx",
    "Assets/Art/ThirdParty/KenneyCastleKit/Textures/colormap.png",
    "Assets/Art/ThirdParty/KenneyCastleKit/LICENSES/kenney-castle-kit-license.txt",
    "Assets/Art/ThirdParty/Quaternius/UltimateAnimatedCharacter/wizard.glb",
    "Assets/Art/ThirdParty/Quaternius/3DCardKitFantasy/1-fireball.glb",
    "Assets/Art/ThirdParty/Quaternius/3DCardKitFantasy/20-element-fire.glb",
    "Assets/Art/ThirdParty/Quaternius/3DCardKitFantasy/21-element-lightning.glb",
    "Assets/Art/ThirdParty/Quaternius/3DCardKitFantasy/22-element-air.glb",
    "Assets/Art/ThirdParty/Quaternius/3DCardKitFantasy/23-element-water.glb",
    "Assets/Art/ThirdParty/Quaternius/3DCardKitFantasy/25-element-earth.glb",
    "Assets/Art/ThirdParty/Quaternius/MedievalVillage/house-1.glb",
    "Assets/Art/ThirdParty/Quaternius/MedievalVillage/inn.glb",
    "Assets/Art/ThirdParty/Quaternius/MedievalVillage/bell-tower.glb",
    "Assets/Art/ThirdParty/Quaternius/MedievalVillage/path-square.glb",
    "Assets/Art/ThirdParty/Quaternius/MedievalVillage/path-straight.glb",
    "Assets/Art/ThirdParty/Quaternius/FantasyProps/dummy.glb",
    "Assets/Art/ThirdParty/Quaternius/LICENSE.txt",
    "Assets/Art/ThirdParty/ASSET_POLICY.md",
    "Assets/Art/ThirdParty/KenneyParticlePack/fire_01.png",
    "Assets/Art/ThirdParty/KenneyParticlePack/magic_01.png",
    "Assets/Art/ThirdParty/KenneyParticlePack/magic_02.png",
    "Assets/Art/ThirdParty/KenneyParticlePack/twirl_01.png",
    "Assets/Art/ThirdParty/KenneyParticlePack/circle_01.png",
    "Assets/Art/ThirdParty/KenneyParticlePack/spark_01.png",
    "Assets/Art/ThirdParty/KenneyParticlePack/smoke_01.png",
    "Assets/Art/ThirdParty/KenneyParticlePack/slash_01.png",
    "Assets/Art/ThirdParty/KenneyParticlePack/light_01.png",
    "Assets/Art/ThirdParty/KenneyParticlePack/LICENSE.txt",
    "Assets/Art/ThirdParty/KenneyUI/button_rectangle_border.png",
    "Assets/Art/ThirdParty/KenneyUI/button_rectangle_depth_flat.png",
    "Assets/Art/ThirdParty/KenneyUI/LICENSE.txt",
    ".gitattributes",
    "wojownik-zywiolow.glb",
    "Assets/Art/ImportedDesktopModels/Characters/MainCharacter.glb",
    "Assets/Art/ImportedDesktopModels/Characters/AlternativeCharacter.glb",
    "Assets/Art/ImportedDesktopModels/Effects/fireball.glb",
    "Assets/Art/ImportedDesktopModels/Effects/toxic.glb",
    "Assets/Art/ImportedDesktopModels/Maps/BreezeIsland2_Draco.glb",
    "Assets/Art/ImportedDesktopModels/Maps/ATTRIBUTION.txt",
    "Assets/Scripts/Player/PlayerAppearance.cs",
    "Assets/Scripts/Player/PlayerAppearance.cs.meta",
    "Assets/Scripts/Player/ThirdPersonMotor.cs",
    "Assets/Scripts/Player/OrbitCamera.cs",
    "Assets/Scripts/Magic/SpellCaster.cs",
    "Assets/Scripts/Magic/SpellWheel.cs",
    "Assets/Scripts/UI/PauseMenu.cs",
    "Assets/Scripts/UI/AimReticleUI.cs",
    "Assets/Scripts/UI/GameSettings.cs",
    "Assets/Scripts/UI/GameKeyBindings.cs",
    "Assets/Scripts/UI/KeyBindingsPanelUI.cs",
    "Assets/Scripts/UI/GameKeyBindings.cs.meta",
    "Assets/Scripts/UI/KeyBindingsPanelUI.cs.meta",
    "Assets/Scripts/UI/SettingsPanelUI.cs",
    "Assets/Scripts/UI/MainMenuController.cs",
    "Assets/Scripts/Training/TrainingDummy.cs",
    "Assets/Scripts/Training/ArcaneRushUpdater.cs",
    "Assets/Scripts/Networking/ArcaneMultiplayerManager.cs",
    "Assets/Scripts/Networking/OwnerNetworkTransform.cs",
    "Assets/Scripts/Networking/NetworkPlayerSetup.cs",
    "Assets/Scripts/Networking/NetworkArenaStartup.cs",
    "Assets/Scripts/Networking/NetworkHealth.cs",
    "Assets/Scripts/Networking/NetworkCombatRelay.cs",
    "Assets/Scripts/Environment/ArenaRuntimeBootstrap.cs",
    "launcher/Program.cs",
    "launcher/ArcaneRush.Launcher.csproj",
    ".github/workflows/project-validation.yml",
]

errors = []

# The active player model must be a self-contained GLB with a skinned rig
# and the exact clips consumed by PlayerAppearance/ThirdPersonMotor.
character_model_path = ROOT / "wojownik-zywiolow.glb"
if character_model_path.is_file():
    try:
        model_data = character_model_path.read_bytes()
        if len(model_data) < 20:
            raise ValueError("file is too small to be a GLB")
        magic, version, declared_length = struct.unpack_from("<4sII", model_data, 0)
        if magic != b"glTF" or version != 2 or declared_length != len(model_data):
            raise ValueError("invalid GLB 2.0 header or declared file length")
        offset = 12
        gltf_json = None
        while offset + 8 <= len(model_data):
            chunk_length, chunk_type = struct.unpack_from("<II", model_data, offset)
            offset += 8
            chunk_end = offset + chunk_length
            if chunk_end > len(model_data):
                raise ValueError("GLB chunk extends beyond end of file")
            if chunk_type == 0x4E4F534A:
                gltf_json = json.loads(model_data[offset:chunk_end].decode("utf-8"))
                break
            offset = chunk_end
        if gltf_json is None:
            raise ValueError("GLB JSON chunk is missing")
        animation_names = {item.get("name", "") for item in gltf_json.get("animations", [])}
        for required_clip in ("Idle", "Run", "Cast"):
            if required_clip not in animation_names:
                errors.append(f"Elemental warrior GLB is missing required animation clip: {required_clip}")
        if not gltf_json.get("skins"):
            errors.append("Elemental warrior GLB must contain a skinned rig")
    except (OSError, ValueError, UnicodeDecodeError, json.JSONDecodeError, struct.error) as exc:
        errors.append(f"Invalid elemental warrior GLB: {exc}")

for relative in REQUIRED_FILES:
    path = ROOT / relative
    if not path.is_file() or path.stat().st_size == 0:
        errors.append(f"Missing or empty required file: {relative}")

attribution_path = ROOT / "Assets/Art/ImportedDesktopModels/Maps/ATTRIBUTION.txt"
if attribution_path.is_file():
    attribution = attribution_path.read_text(encoding="utf-8")
    for marker in ("cubical.xyz", "xBayani", "Sketchfab", "Creative Commons Attribution", "0e3df03e900640788b3c2657d8bcddcb"):
        if marker not in attribution:
            errors.append(f"Breeze Island 2 attribution is missing required credit: {marker}")

menu_path = ROOT / "Assets/Scripts/UI/MainMenuController.cs"
if menu_path.is_file():
    menu_source = menu_path.read_text(encoding="utf-8")
    if "ASSET CREDITS" not in menu_source or "cubical.xyz" not in menu_source or "Creative Commons Attribution" not in menu_source:
        errors.append("Scrollable main-menu patch notes must display Breeze Island 2 attribution.")

manifest_path = ROOT / "Packages/manifest.json"
if manifest_path.is_file():
    try:
        manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
        dependencies = manifest.get("dependencies", {})
        if not isinstance(dependencies, dict):
            errors.append("Packages/manifest.json must contain a dependencies object")
        if dependencies.get("com.unity.cloud.gltfast") != "6.21.0":
            errors.append("Unity glTFast 6.21.0 must be installed to import the ready-made GLB assets")
        if dependencies.get("com.unity.cloud.draco") != "5.4.0":
            errors.append("Unity Draco 5.4.0 must be installed to import the compressed Breeze Island 2 GLB")
        if dependencies.get("com.unity.modules.animation") != "1.0.0":
            errors.append("Animation module must be enabled for the imported character clips")
        if dependencies.get("com.unity.modules.particlesystem") != "1.0.0":
            errors.append("Particle System module must be enabled for the imported VFX textures")
        if dependencies.get("com.unity.modules.audio") != "1.0.0":
            errors.append("Audio module must be enabled for persistent master volume settings")
        if dependencies.get("com.unity.ugui") != "2.0.0":
            errors.append("uGUI 2.0.0 must be installed for the main and pause menus")
        if dependencies.get("com.unity.netcode.gameobjects") != "2.13.3":
            errors.append("Netcode for GameObjects 2.13.3 must be installed for hosted player replication")
        if dependencies.get("com.unity.services.multiplayer") != "2.3.3":
            errors.append("Multiplayer Services 2.3.3 must be installed for Lobby and Relay")
    except (json.JSONDecodeError, UnicodeDecodeError) as exc:
        errors.append(f"Invalid package manifest: {exc}")

project_path = ROOT / "launcher/ArcaneRush.Launcher.csproj"
if project_path.is_file():
    try:
        ET.parse(project_path)
    except ET.ParseError as exc:
        errors.append(f"Invalid launcher project file: {exc}")

player_settings_path = ROOT / "ProjectSettings/ProjectSettings.asset"
if player_settings_path.is_file():
    player_settings = player_settings_path.read_text(encoding="utf-8")
    if not re.search(r"^\s*activeInputHandler:\s*2\s*$", player_settings, re.MULTILINE):
        errors.append("PlayerSettings must enable Both input backends so legacy gameplay/UI input and the Input System package can coexist")

version_path = ROOT / "ProjectSettings/ProjectVersion.txt"
if version_path.is_file():
    version_text = version_path.read_text(encoding="utf-8")
    if not re.search(r"^m_EditorVersion:\s*6000\.3\.\d+f\d+\s*$", version_text, re.MULTILINE):
        errors.append("ProjectVersion.txt does not declare a Unity 6.3 editor version")

launcher_path = ROOT / "launcher/Program.cs"
if launcher_path.is_file():
    launcher_source = launcher_path.read_text(encoding="utf-8")
    for marker in ("LauncherForm", "GameManifestUrl", "SafeExtract", "DownloadGame", "MoveDirectoryWithRetry", "GetProcessesByName", "launcher_debug.log"):
        if marker not in launcher_source:
            errors.append(f"Launcher is missing required behavior: {marker}")
    for forbidden in ("LauncherManifestUrl", "DownloadLauncher", "AKTUALIZUJ LAUNCHER"):
        if forbidden in launcher_source:
            errors.append(f"Launcher must not auto-update itself during game releases: {forbidden}")
    if "Process.GetProcessesByName(Path.GetFileNameWithoutExtension(GameExecutable))" not in launcher_source:
        errors.append("Launcher must detect a running game before replacing locked game files")
    if "attempt <= 8" not in launcher_source or "Task.Delay(TimeSpan.FromMilliseconds(750))" not in launcher_source:
        errors.append("Launcher must retry transient Windows file locks before failing an update")

camera_source = (ROOT / "Assets/Scripts/Player/OrbitCamera.cs").read_text(encoding="utf-8")
camera_start = camera_source.split("private void Start()", 1)[1].split("private void Update()", 1)[0]
camera_target = camera_source.split("public void SetTarget", 1)[1].split("private void Start()", 1)[0]
if "LockCursor(true);" in camera_start:
    errors.append("OrbitCamera must not lock the cursor on scene startup before gameplay begins")
if "if (scroll > .01f) SetFirstPerson(true)" not in camera_source or "else if (scroll < -.01f) SetFirstPerson(false)" not in camera_source:
    errors.append("Camera scroll must switch up to first person and down to third person")
if "LockCursor(true);" not in camera_target:
    errors.append("OrbitCamera must lock the cursor when the local gameplay target is attached")

menu_source = (ROOT / "Assets/Scripts/UI/MainMenuController.cs").read_text(encoding="utf-8")
if "private void LateUpdate()" not in menu_source or "Cursor.visible = true;" not in menu_source:
    errors.append("Main menu must keep the cursor visible and unlocked for button interaction")
if "EnsureUiInput();" not in menu_source or "GetComponent<StandaloneInputModule>()" not in menu_source:
    errors.append("Main menu must explicitly configure a working StandaloneInputModule even when an EventSystem already exists")
if "standalone.forceModuleActive = true;" not in menu_source or "eventSystem.UpdateModules();" not in menu_source:
    errors.append("Main menu EventSystem must activate and refresh its input module")
if "raycaster.enabled = true;" not in menu_source or "button.interactable = true;" not in menu_source:
    errors.append("Main menu canvas raycaster and buttons must be explicitly enabled")
if "CreatePatchNotes(canvas.transform);" not in menu_source or "scroll.vertical = true;" not in menu_source or "scrollSensitivity = 34f;" not in menu_source:
    errors.append("Main menu must include a mouse-wheel-scrollable patch notes panel")

updater_path = ROOT / "Assets/Scripts/Training/ArcaneRushUpdater.cs"
if updater_path.is_file():
    updater_source = updater_path.read_text(encoding="utf-8")
    if "external ARCANE RUSH Launcher" not in updater_source:
        errors.append("Unity updater compatibility component was not migrated to the external launcher")

arena_builder = ROOT / "Assets/Editor/PrototypeArenaBuilder.cs"
if arena_builder.is_file():
    arena_source = arena_builder.read_text(encoding="utf-8")
    for marker in ("BuildAssetBasedFloor", "AddFloorSupportColliders", "CreateFloorTilePrefab", "EnsureImportedModel", "CountRenderers", "ForceSynchronousImport", "BuildFortress", "BuildVillageSetDressing", "BuildParkourRoutes", "BuildElementalShrines", "CreatePlayer", "CreateNetworkPlayerPrefab", "CreateTrainingDummy", "ConfigurePlayer", "SpawnKenney", "BuildBasicArena", "EnableArenaTile", "CreateCharacterPrefabs", "MainCharacterModelPath", "ToxicCloudModelPath", "AssetDatabase.LoadAllAssetsAtPath(modelPath)", "legacyClip.legacy = true", "AssetDatabase.CreateAsset(legacyClip, animationAssetPath)", "animation.AddClip(legacyClip, sourceClip.name)", "Assets/Resources/Characters/Animations/", "LoadAssetAtPath<AnimationClip>(animationAssetPath)", "animation.AddClip(clip, clipName)", "character prefab animation clips attached"):
        if marker not in arena_source:
            errors.append(f"Asset-based arena builder is missing: {marker}")
    if "GameObject.CreatePrimitive" in arena_source or "PrimitiveType." in arena_source:
        errors.append("Arena builder must use imported visible meshes, not Unity primitive geometry")

floor_runtime_path = ROOT / "Assets/Scripts/Environment/ArenaRuntimeBootstrap.cs"
if floor_runtime_path.is_file():
    floor_runtime_source = floor_runtime_path.read_text(encoding="utf-8")
    if "platform.center = new Vector3(0f, -.005f, 0f)" not in floor_runtime_source or "platform.size = new Vector3(1f, .01f, 1f)" not in floor_runtime_source:
        errors.append("Arena runtime must add a broad, flat support collider to every imported floor tile")
    for marker in ("ExpectedTileCount = 169", "tileCount != ExpectedTileCount", "HasVisibleFloorMesh", "EnableVisibleRenderers", "EnsureTileCollision", "BuildFallbackFloor", "GetComponentsInChildren<Renderer>", "Resources.Load<GameObject>", "Basic Arena | Floor", "HasSolidColliders"):
        if marker not in floor_runtime_source:
            errors.append(f"Arena floor runtime validation is missing: {marker}")
    for marker in ("BuildEmergencyFloor", "MeshFilter", "MeshRenderer", "BoxCollider", "Universal Render Pipeline/Lit", "emergency floor created"):
        if marker not in floor_runtime_source:
            errors.append(f"Arena must provide an independent visible emergency floor: {marker}")

spell_path = ROOT / "Assets/Scripts/Magic/SpellCaster.cs"
if spell_path.is_file():
    spell_source = spell_path.read_text(encoding="utf-8")
    for marker in ("ConfigureReadyAssets", "SpawnProjectile", "SpawnStoneWall", "CreateParticleEmitter", "ReactFields", "Firestorm", "Shatterstorm", "Sandstorm", "Steam Burst", "SecondaryElement", "Magma Burst", "Plasma Surge", "Blizzard", "Thunderstorm", "Crystal Shatter", "Seismic Charge", "SpellElement.Toxic", "CreateToxicCloudVisual"):
        if marker not in spell_source:
            errors.append(f"Elemental spell system is missing: {marker}")
    if "GameObject.CreatePrimitive" in spell_source or "PrimitiveType." in spell_source:
        errors.append("Spell visuals must use imported meshes and particle textures, not Unity primitive geometry")
    for marker in (".96f", "CreateFireballTrail", "SpawnFireballImpact", "ParticleSystemSimulationSpace.World"):
        if marker not in spell_source:
            errors.append(f"Enhanced enlarged fireball visual is missing: {marker}")

wheel_path = ROOT / "Assets/Scripts/Magic/SpellWheel.cs"
if wheel_path.is_file():
    wheel_source = wheel_path.read_text(encoding="utf-8")
    for marker in ("SpellElement", "GameAction.SpellWheel", "KeyCode.LeftAlt", "KeyCode.F1", "KeyCode.F5", "KeyCode.Alpha6", "KeyCode.F6", "CooldownLabel", "ConfigureUiAssets"):
        if marker not in wheel_source:
            errors.append(f"Elemental gauntlet selector is missing: {marker}")

camera_path = ROOT / "Assets/Scripts/Player/OrbitCamera.cs"
if camera_path.is_file():
    camera_source = camera_path.read_text(encoding="utf-8")
    for marker in ("Mouse ScrollWheel", "SetFirstPerson(true)", "SetFirstPerson(false)", "IsFirstPerson", "firstPersonHeight"):
        if marker not in camera_source:
            errors.append(f"First/third-person camera switching is missing: {marker}")

key_bindings_path = ROOT / "Assets/Scripts/UI/GameKeyBindings.cs"
if key_bindings_path.is_file():
    key_bindings_source = key_bindings_path.read_text(encoding="utf-8")
    for marker in ("enum GameAction", "MoveForward", "PrimarySpell", "SecondarySpell", "PlayerPrefs", "Horizontal()", "Vertical()"):
        if marker not in key_bindings_source:
            errors.append(f"Configurable key bindings are missing: {marker}")

key_bindings_ui_path = ROOT / "Assets/Scripts/UI/KeyBindingsPanelUI.cs"
if key_bindings_ui_path.is_file():
    key_bindings_ui_source = key_bindings_ui_path.read_text(encoding="utf-8")
    for marker in ("Press a key", "RESET DEFAULTS", "GameKeyBindings.Set", "Input.GetMouseButtonDown"):
        if marker not in key_bindings_ui_source:
            errors.append(f"Key rebinding UI is missing: {marker}")

motor_path = ROOT / "Assets/Scripts/Player/ThirdPersonMotor.cs"
if motor_path.is_file():
    motor_source = motor_path.read_text(encoding="utf-8")
    for marker in ("GameKeyBindings.Horizontal()", "GameKeyBindings.Vertical()", "GameAction.Jump", "GameAction.Sprint", "GameAction.Dodge", "PauseMenu.GameplayInputBlocked"):
        if marker not in motor_source:
            errors.append(f"Player movement key binding or local pause guard is missing: {marker}")

health_path = ROOT / "Assets/Scripts/Networking/NetworkHealth.cs"
if health_path.is_file():
    health_source = health_path.read_text(encoding="utf-8")
    for marker in ("DamagePopupClientRpc", "WorldToScreenPoint", "Health.Value / 100f", "lastDamage"):
        if marker not in health_source:
            errors.append(f"Player health and damage feedback is missing: {marker}")

reticle_path = ROOT / "Assets/Scripts/UI/AimReticleUI.cs"
if reticle_path.is_file():
    reticle_source = reticle_path.read_text(encoding="utf-8")
    for marker in ("OnGUI", "Screen.width * .5f", "Screen.height * .5f", "Texture2D.whiteTexture", "CursorLockMode.Locked"):
        if marker not in reticle_source:
            errors.append(f"Gameplay aim reticle is missing: {marker}")

pause_path = ROOT / "Assets/Scripts/UI/PauseMenu.cs"
if pause_path.is_file():
    pause_source = pause_path.read_text(encoding="utf-8")
    for marker in ("KeyCode.Escape", "SetPaused", "ReturnToMenu", "ShowSettings", "SettingsPanelUI.Create", "CONTROLS", "QUIT GAME", "InitializeForLocalPlayer"):
        if marker not in pause_source:
            errors.append(f"Pause menu is missing: {marker}")
pause_path = ROOT / "Assets/Scripts/UI/PauseMenu.cs"
if pause_path.is_file():
    pause_source = pause_path.read_text(encoding="utf-8")
    for marker in ("NetworkManager.Singleton.IsListening", "multiplayerSession ? 1f", "GameplayInputBlocked", "KeyBindingsPanelUI.Create", "InitializeForLocalPlayer"):
        if marker not in pause_source:
            errors.append(f"Multiplayer-safe pause menu is missing: {marker}")

menu_path = ROOT / "Assets/Scripts/UI/MainMenuController.cs"
if menu_path.is_file():
    menu_source = menu_path.read_text(encoding="utf-8")
    for marker in ("SceneManager.LoadScene", "PLAY", "MULTIPLAYER", "CREATE ROOM", "JOIN ROOM", "CONTROLS", "SETTINGS", "SettingsPanelUI.Create", "QUIT"):
        if marker not in menu_source:
            errors.append(f"Main menu is missing: {marker}")


settings_path = ROOT / "Assets/Scripts/UI/GameSettings.cs"
if settings_path.is_file():
    settings_source = settings_path.read_text(encoding="utf-8")
    for marker in ("MasterVolume", "MouseSensitivity", "ToggleFullscreen", "CycleResolution", "PlayerPrefs"):
        if marker not in settings_source:
            errors.append(f"Game settings are missing: {marker}")

settings_ui_path = ROOT / "Assets/Scripts/UI/SettingsPanelUI.cs"
if settings_ui_path.is_file():
    settings_ui_source = settings_ui_path.read_text(encoding="utf-8")
    for marker in ("MASTER VOLUME", "MOUSE SENSITIVITY", "FULLSCREEN", "RESOLUTION", "GameSettings"):
        if marker not in settings_ui_source:
            errors.append(f"Settings panel is missing: {marker}")

menu_builder_path = ROOT / "Assets/Editor/MainMenuBuilder.cs"
if menu_builder_path.is_file():
    menu_builder_source = menu_builder_path.read_text(encoding="utf-8")
    for marker in ("NetworkManager", "UnityTransport", "NetworkWizard.prefab", "ArcaneMultiplayerManager"):
        if marker not in menu_builder_source:
            errors.append(f"Main menu network bootstrap is missing: {marker}")

network_setup_path = ROOT / "Assets/Scripts/Networking/NetworkPlayerSetup.cs"
if network_setup_path.is_file():
    network_setup_source = network_setup_path.read_text(encoding="utf-8")
    for marker in ("NetworkVariable<FixedString64Bytes>", "SetAppearanceServerRpc", "selectedCharacter.OnValueChanged", "playerNickname.OnValueChanged", "InitializeForLocalPlayer"):
        if marker not in network_setup_source:
            errors.append(f"Networked character and nickname replication is missing: {marker}")

appearance_path = ROOT / "Assets/Scripts/Player/PlayerAppearance.cs"
if appearance_path.is_file():
    appearance_source = appearance_path.read_text(encoding="utf-8")
    for marker in ("Characters/OnlyCharacter", "characterIndex = 0", "Player nameplate", "PlaceOnGround", "NormalizeVisual"):
        if marker not in appearance_source:
            errors.append(f"Player appearance system is missing: {marker}")

build_path = ROOT / "Assets/Editor/ArcaneRushBuild.cs"
if build_path.is_file():
    build_source = build_path.read_text(encoding="utf-8")
    if "MainMenuBuilder.CreateMenuForBuild()" not in build_source or "Assets/Scenes/MainMenu.unity" not in build_source:
        errors.append("Windows build must generate and include the main menu scene")

workflow_path = ROOT / ".github/workflows/project-validation.yml"
if workflow_path.is_file():
    workflow_source = workflow_path.read_text(encoding="utf-8")
    build_job = workflow_source.split("  build-windows:", 1)[1] if "  build-windows:" in workflow_source else ""
    if "lfs: true" not in build_job:
        errors.append("Windows Unity build must fetch required Git LFS assets")

for path in (ROOT / "Assets").rglob("*.cs") if (ROOT / "Assets").exists() else []:
    source = path.read_text(encoding="utf-8")
    for forbidden in ("GameObject.CreatePrimitive", "PrimitiveType.", "new Mesh(", "mesh.vertices", "mesh.triangles"):
        # The only permitted procedural mesh is the explicit emergency walkable floor,
        # used only when imported floor assets fail to load at runtime.
        emergency_floor_exception = path.name == "ArenaRuntimeBootstrap.cs" and "BuildEmergencyFloor" in source
        if forbidden in source and not emergency_floor_exception:
            errors.append(f"Procedural visible geometry is forbidden by the ready-asset art policy: {path.relative_to(ROOT)} ({forbidden})")
    if not source.strip():
        errors.append(f"Empty C# source file: {path.relative_to(ROOT)}")
        continue
    if source.count("{") != source.count("}"):
        errors.append(f"Unbalanced braces in: {path.relative_to(ROOT)}")
    if source.count("#if") != source.count("#endif"):
        errors.append(f"Unbalanced preprocessor directives in: {path.relative_to(ROOT)}")

if errors:
    print("ARCANE RUSH project validation failed:")
    for error in errors:
        print(f" - {error}")
    sys.exit(1)

print("ARCANE RUSH project structure validation passed.")
print("Ready-made Quaternius/Kenney assets, GLB importer, elemental gauntlets and menus are present.")
print("Note: Unity Editor compilation and play-mode tests are performed by the CI build, not this script.")
