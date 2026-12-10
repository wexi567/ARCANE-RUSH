#!/usr/bin/env python3
"""Structural checks for ARCANE RUSH; this does not replace a Unity Editor build."""

from pathlib import Path
import json
import re
import sys
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
REQUIRED_FILES = [
    "README.md",
    "ProjectSettings/ProjectVersion.txt",
    "Packages/manifest.json",
    "Assets/Editor/PrototypeArenaBuilder.cs",
    "Assets/Art/ThirdParty/KenneyCastleKit/Models/tower-square-base.fbx",
    "Assets/Art/ThirdParty/KenneyCastleKit/Models/siege-catapult.fbx",
    "Assets/Art/ThirdParty/KenneyCastleKit/Models/tree-large.fbx",
    "Assets/Art/ThirdParty/KenneyCastleKit/Textures/colormap.png",
    "Assets/Art/ThirdParty/KenneyCastleKit/LICENSES/kenney-castle-kit-license.txt",
    "Assets/Scripts/Player/ThirdPersonMotor.cs",
    "Assets/Scripts/Player/OrbitCamera.cs",
    "Assets/Scripts/Magic/SpellCaster.cs",
    "Assets/Scripts/Magic/SpellWheel.cs",
    "Assets/Scripts/Training/TrainingDummy.cs",
    "Assets/Scripts/Training/ArcaneRushUpdater.cs",
    "launcher/Program.cs",
    "launcher/ArcaneRush.Launcher.csproj",
    ".github/workflows/project-validation.yml",
]

errors = []
for relative in REQUIRED_FILES:
    path = ROOT / relative
    if not path.is_file() or path.stat().st_size == 0:
        errors.append(f"Missing or empty required file: {relative}")

manifest_path = ROOT / "Packages/manifest.json"
if manifest_path.is_file():
    try:
        manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
        if not isinstance(manifest.get("dependencies"), dict):
            errors.append("Packages/manifest.json must contain a dependencies object")
    except (json.JSONDecodeError, UnicodeDecodeError) as exc:
        errors.append(f"Invalid package manifest: {exc}")

project_path = ROOT / "launcher/ArcaneRush.Launcher.csproj"
if project_path.is_file():
    try:
        ET.parse(project_path)
    except ET.ParseError as exc:
        errors.append(f"Invalid launcher project file: {exc}")

version_path = ROOT / "ProjectSettings/ProjectVersion.txt"
if version_path.is_file():
    version_text = version_path.read_text(encoding="utf-8")
    if not re.search(r"^m_EditorVersion:\s*6000\.3\.\d+f\d+\s*$", version_text, re.MULTILINE):
        errors.append("ProjectVersion.txt does not declare a Unity 6.3 editor version")

launcher_path = ROOT / "launcher/Program.cs"
if launcher_path.is_file():
    launcher_source = launcher_path.read_text(encoding="utf-8")
    for marker in ("LauncherForm", "GameManifestUrl", "LauncherManifestUrl", "SafeExtract", "DownloadGame", "DownloadLauncher", "launcher_debug.log"):
        if marker not in launcher_source:
            errors.append(f"Launcher is missing required behavior: {marker}")

updater_path = ROOT / "Assets/Scripts/Training/ArcaneRushUpdater.cs"
if updater_path.is_file():
    updater_source = updater_path.read_text(encoding="utf-8")
    if "external ARCANE RUSH Launcher" not in updater_source:
        errors.append("Unity updater compatibility component was not migrated to the external launcher")

arena_builder = ROOT / "Assets/Editor/PrototypeArenaBuilder.cs"
if arena_builder.is_file():
    arena_source = arena_builder.read_text(encoding="utf-8")
    for marker in ("BuildCentralLandmark", "BuildParkourCourse", "CreatePlayer", "CreateTrainingDummy", "BuildTorchesAndCrystals", "BuildImportedSetDressing", "SpawnKenney", "CreateKenneyMaterial"):
        if marker not in arena_source:
            errors.append(f"Arena builder is missing visual feature: {marker}")
    if "PrimitiveType.Octahedron" in arena_source:
        errors.append("Arena builder uses an unsupported Unity primitive type")

spell_path = ROOT / "Assets/Scripts/Magic/SpellCaster.cs"
if spell_path.is_file():
    spell_source = spell_path.read_text(encoding="utf-8")
    for marker in ("TrailRenderer", "SpawnLightning", "MagicVortexMotion", "MagicMaterial"):
        if marker not in spell_source:
            errors.append(f"Spell visuals are missing: {marker}")

for path in (ROOT / "Assets").rglob("*.cs") if (ROOT / "Assets").exists() else []:
    source = path.read_text(encoding="utf-8")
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
print("Note: Unity Editor compilation and play-mode tests are not performed by this workflow.")
