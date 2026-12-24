#if UNITY_EDITOR
using ArcaneRush;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;
using System.IO;

public static class PrototypeArenaBuilder
{
    private const string Village = "Assets/Art/ThirdParty/Quaternius/MedievalVillage/";
    private const string Elements = "Assets/Art/ThirdParty/Quaternius/3DCardKitFantasy/";
    private const string WizardPath = "Assets/Art/ThirdParty/Quaternius/UltimateAnimatedCharacter/wizard.glb";
    private const string Kenney = "Assets/Art/ThirdParty/KenneyCastleKit/Models/";
    private const string ImportedModels = "Assets/Art/ImportedDesktopModels/";
    private const string MainCharacterModelPath = ImportedModels + "Characters/MainCharacter.glb";
    private const string AlternativeCharacterModelPath = ImportedModels + "Characters/AlternativeCharacter.glb";
    private const string FireballModelPath = ImportedModels + "Effects/fireball.glb";
    private const string ToxicCloudModelPath = ImportedModels + "Effects/toxic.glb";
    private const string EarthProjectileModelPath = ImportedModels + "Effects/pekajaca-ziemia.glb";
    private const string SingleCharacterSourcePath = "wojownik-zywiolow.glb";
    private const string SingleCharacterModelPath = ImportedModels + "Characters/wojownik-zywiolow.glb";
    private const string TornadoSourcePath = "ogniste-tornado.glb";
    private const string TornadoModelPath = ImportedModels + "Effects/ogniste-tornado.glb";
    private const string TornadoPrefabPath = "Assets/Resources/Spells/OgnisteTornado.prefab";
    private static Material kenneyMaterial;

    [MenuItem("ARCANE RUSH/Create Prototype Arena")]
    public static void CreateArena()
    {
        if (!EditorSceneManager.SaveOpenScenes()) return;
        BuildArena();
    }

    public static void CreateArenaForBuild() => BuildArena();

    private static void BuildArena()
    {
        Directory.CreateDirectory("Assets/Scenes");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        EnsureImportedModel(Village + "path-square.glb");
        EnsureImportedModel(WizardPath);
        EnsureImportedModel("Assets/Art/ThirdParty/Quaternius/FantasyProps/dummy.glb");
        if (File.Exists(MainCharacterModelPath)) EnsureImportedModel(MainCharacterModelPath);
        if (File.Exists(AlternativeCharacterModelPath)) EnsureImportedModel(AlternativeCharacterModelPath);
        if (File.Exists(FireballModelPath)) EnsureImportedModel(FireballModelPath);
        if (File.Exists(ToxicCloudModelPath)) EnsureImportedModel(ToxicCloudModelPath);
        if (File.Exists(EarthProjectileModelPath)) EnsureImportedModel(EarthProjectileModelPath);
        if (!File.Exists(TornadoSourcePath)) throw new FileNotFoundException("The Ogniste Tornado GLB is missing from the repository root.", TornadoSourcePath);
        Directory.CreateDirectory(Path.GetDirectoryName(TornadoModelPath));
        if (!File.Exists(TornadoModelPath) || File.GetLastWriteTimeUtc(TornadoSourcePath) > File.GetLastWriteTimeUtc(TornadoModelPath))
            File.Copy(TornadoSourcePath, TornadoModelPath, true);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        EnsureImportedModel(TornadoModelPath);
        CreateAnimatedSpellPrefab(TornadoModelPath, TornadoPrefabPath);
        if (File.Exists(SingleCharacterSourcePath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SingleCharacterModelPath));
            if (!File.Exists(SingleCharacterModelPath) || File.GetLastWriteTimeUtc(SingleCharacterSourcePath) > File.GetLastWriteTimeUtc(SingleCharacterModelPath))
                File.Copy(SingleCharacterSourcePath, SingleCharacterModelPath, true);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            EnsureImportedModel(SingleCharacterModelPath);
        }
        CreateCharacterPrefabs();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        kenneyMaterial = CreateKenneyMaterial();

        CreateNetworkPlayerPrefab();
        CreateFloorTilePrefab();
        BuildBasicArena();

        GameObject player = CreatePlayer();
        new GameObject("Network Arena Startup").AddComponent<NetworkArenaStartup>();
        new GameObject("Arena Runtime Bootstrap").AddComponent<ArenaRuntimeBootstrap>();
        CreateTrainingDummy(new Vector3(0f,0f,9f));
        CreateTrainingDummy(new Vector3(-7f,0f,4f));
        CreateTrainingDummy(new Vector3(7f,0f,4f));
        Camera camera = CreateCamera(player.transform);
        ConfigurePlayer(player, camera);
        CreateLighting();
        ValidateGeneratedArena(player, camera);

        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(.105f,.15f,.21f);
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = .0065f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.3f,.37f,.47f);

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/PrototypeArena.unity");
        Selection.activeGameObject = player;
        Debug.Log("ARCANE RUSH: asset-based medieval arena generated. All visible environment and character meshes are imported assets.");
    }

    private static void CreateFloorTilePrefab()
    {
        Directory.CreateDirectory("Assets/Resources/Environment");
        GameObject tile = Spawn(Village + "path-square.glb", "Stone floor tile prefab", Vector3.zero, Vector3.one, 0f);
        if (tile == null) return;
        AddFloorSupportColliders(tile);
        if (CountRenderers(tile) == 0)
            throw new System.InvalidOperationException("Floor tile imported without visible geometry: " + Village + "path-square.glb");
        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(tile, "Assets/Resources/Environment/StoneFloorTile.prefab");
        if (savedPrefab == null)
            throw new System.InvalidOperationException("Failed to save Resources/Environment/StoneFloorTile.prefab.");
        Object.DestroyImmediate(tile);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    private static void CreateCharacterPrefabs()
    {
        Directory.CreateDirectory("Assets/Resources/Characters");
        CreateCharacterPrefab(SingleCharacterModelPath, "Assets/Resources/Characters/OnlyCharacter.prefab");
    }

    private static void CreateCharacterPrefab(string modelPath, string prefabPath)
    {
        if (!File.Exists(modelPath)) return;
        EnsureImportedModel(modelPath);
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (source == null || CountRenderers(source) == 0)
            throw new System.InvalidOperationException("Character model did not import visible geometry: " + modelPath);

        GameObject instance = Object.Instantiate(source);
        instance.name = Path.GetFileNameWithoutExtension(prefabPath);

        Animation animation = instance.GetComponentInChildren<Animation>(true);
        if (animation == null) animation = instance.AddComponent<Animation>();

        string resourcesFolder = Path.GetDirectoryName(prefabPath).Replace('\\', '/');
        string animationsFolder = resourcesFolder + "/Animations";
        if (!AssetDatabase.IsValidFolder(resourcesFolder))
        {
            Directory.CreateDirectory(resourcesFolder);
            AssetDatabase.Refresh();
        }
        if (!AssetDatabase.IsValidFolder(animationsFolder))
            AssetDatabase.CreateFolder(resourcesFolder, "Animations");

        int importedClips = 0;
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(modelPath))
        {
            AnimationClip sourceClip = asset as AnimationClip;
            if (sourceClip == null || sourceClip.name.StartsWith("__")) continue;

            // glTFast imports these clips as Mecanim clips. The player uses Unity's
            // Legacy Animation component, so persist Legacy copies as .anim assets.
            AnimationClip legacyClip = Object.Instantiate(sourceClip);
            legacyClip.name = sourceClip.name;
            legacyClip.legacy = true;
            legacyClip.wrapMode = sourceClip.name == "Cast" ? WrapMode.Once : WrapMode.Loop;

            string animationAssetPath = animationsFolder + "/" + sourceClip.name + ".anim";
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(animationAssetPath) != null)
                AssetDatabase.DeleteAsset(animationAssetPath);
            AssetDatabase.CreateAsset(legacyClip, animationAssetPath);

            if (animation.GetClip(sourceClip.name) != null)
                animation.RemoveClip(sourceClip.name);
            animation.AddClip(legacyClip, sourceClip.name);

            AnimationState state = animation[sourceClip.name];
            if (state != null)
                state.wrapMode = sourceClip.name == "Cast" ? WrapMode.Once : WrapMode.Loop;
            importedClips++;
        }

        AssetDatabase.SaveAssets();

        if (animation.GetClip("Idle") != null)
            animation.Play("Idle");

        if (animation.GetClip("Idle") == null ||
            animation.GetClip("Run") == null ||
            animation.GetClip("Cast") == null)
        {
            Object.DestroyImmediate(instance);
            throw new System.InvalidOperationException(
                "Elemental warrior prefab is missing required imported clips (Idle, Run, Cast). " +
                "Imported clips found: " + importedClips + " from " + modelPath);
        }

        Debug.Log("ARCANE RUSH: character prefab animation clips attached: " + importedClips +
            " (Idle, Run, Cast) from " + modelPath);

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        Object.DestroyImmediate(instance);
        if (saved == null)
            throw new System.InvalidOperationException("Could not save character Resources prefab: " + prefabPath);
        AssetDatabase.SaveAssets();
    }

    private static void AttachImportedFireTornadoPackageAssets(GameObject root)
    {
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
        int attached = 0;
        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string lower = path.ToLowerInvariant();
            if (!lower.Contains("firetornado") && !lower.Contains("fire_tornado") && !lower.Contains("fire-tornado")) continue;
            GameObject packagePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (packagePrefab == null || packagePrefab == root) continue;
            GameObject visual = PrefabUtility.InstantiatePrefab(packagePrefab) as GameObject;
            if (visual == null) continue;
            visual.name = "FireTornado package effects | " + packagePrefab.name;
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            attached++;
            Debug.Log("ARCANE RUSH: attached FireTornado package prefab: " + path);
        }
        Debug.Log("ARCANE RUSH: FireTornado package prefabs attached: " + attached);
        if (attached == 0) Debug.LogWarning("ARCANE RUSH: package imported, but no prefab with FireTornado in its asset path was found.");
    }
    private static void CreateAnimatedSpellPrefab(string modelPath, string prefabPath)
    {
        Directory.CreateDirectory("Assets/Resources/Spells");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        string animationsFolder = "Assets/Resources/Spells/Animations";
        if (!AssetDatabase.IsValidFolder(animationsFolder)) AssetDatabase.CreateFolder("Assets/Resources/Spells", "Animations");
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (source == null || CountRenderers(source) == 0) throw new System.InvalidOperationException("Ogniste Tornado model failed to import: " + modelPath);
        GameObject instance = Object.Instantiate(source);
        instance.name = "Ogniste Tornado";
        AttachImportedFireTornadoPackageAssets(instance);
        Animation animation = instance.GetComponentInChildren<Animation>(true);
        if (animation == null) animation = instance.AddComponent<Animation>();
        int importedClips = 0;
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(modelPath))
        {
            AnimationClip sourceClip = asset as AnimationClip;
            if (sourceClip == null || sourceClip.name.StartsWith("__")) continue;
            AnimationClip legacyClip = Object.Instantiate(sourceClip);
            legacyClip.name = sourceClip.name;
            legacyClip.legacy = true;
            legacyClip.wrapMode = WrapMode.Loop;
            string safeName = sourceClip.name.Replace("/", "_").Replace("\\", "_");
            string animationPath = animationsFolder + "/" + safeName + ".anim";
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(animationPath) != null) AssetDatabase.DeleteAsset(animationPath);
            AssetDatabase.CreateAsset(legacyClip, animationPath);
            if (animation.GetClip(sourceClip.name) != null) animation.RemoveClip(sourceClip.name);
            animation.AddClip(legacyClip, sourceClip.name);
            importedClips++;
        }
        if (importedClips == 0)
        {
            Object.DestroyImmediate(instance);
            throw new System.InvalidOperationException("Ogniste Tornado GLB contains no imported animation clips.");
        }
        string firstClip = null;
        foreach (AnimationState state in animation)
        {
            state.wrapMode = WrapMode.Loop;
            if (firstClip == null) firstClip = state.name;
        }
        if (!string.IsNullOrEmpty(firstClip)) animation.Play(firstClip);
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        Object.DestroyImmediate(instance);
        if (saved == null) throw new System.InvalidOperationException("Could not save animated Ogniste Tornado prefab.");
        AssetDatabase.SaveAssets();
        Debug.Log("ARCANE RUSH: Ogniste Tornado prefab imported with all " + importedClips + " animation clips.");
    }

    private static void BuildBasicArena()
    {
        GameObject source = Resources.Load<GameObject>("Environment/StoneFloorTile");
        if (source == null)
            throw new System.InvalidOperationException("Basic arena requires the imported Quaternius path-square floor tile.");

        GameObject floor = new GameObject("Basic Arena | Floor");
        floor.transform.position = Vector3.zero;
        const float spacing = 12f;
        const float tileScale = 12f;
        for (int x = -6; x <= 6; x++)
        for (int z = -6; z <= 6; z++)
        {
            GameObject tile = Object.Instantiate(source, floor.transform);
            tile.name = "Basic Arena | Stone Tile";
            tile.transform.localPosition = new Vector3(x * spacing, 0f, z * spacing);
            tile.transform.localRotation = Quaternion.identity;
            tile.transform.localScale = Vector3.one * tileScale;
            tile.SetActive(true);
            EnableArenaTile(tile);
        }
        BoxCollider boundary = floor.AddComponent<BoxCollider>();
        boundary.center = new Vector3(0f, -0.05f, 0f);
        boundary.size = new Vector3(156f, 0.1f, 156f);
        boundary.isTrigger = false;
        Debug.Log("ARCANE RUSH: basic arena created from 169 imported stone tiles (156x156), with solid floor collision.");
    }

    private static void EnableArenaTile(GameObject tile)
    {
        foreach (Renderer renderer in tile.GetComponentsInChildren<Renderer>(true))
        {
            renderer.enabled = true;
            renderer.gameObject.SetActive(true);
        }
        AddFloorSupportColliders(tile);
    }

    private static Bounds GetCombinedBounds(GameObject root)
    {
        Renderer[] renderers = root != null ? root.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
        if (renderers.Length == 0) return new Bounds(root != null ? root.transform.position : Vector3.zero, Vector3.one);
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            if (renderers[i] != null) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static int CountSolidColliders(GameObject root)
    {
        if (root == null) return 0;
        int count = 0;
        foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
            if (collider != null && !collider.isTrigger) count++;
        return count;
    }

    private static void BuildAssetBasedFloor()
    {
        // Quaternius path-square is a ready-made modular ground mesh; it is tiled, not replaced with a generated plane.
        int placed = 0;
        for (int x = -6; x <= 6; x++)
        for (int z = -6; z <= 6; z++)
        {
            GameObject tile = Spawn(Village + "path-square.glb", "Imported stone path tile", new Vector3(x * 12f, 0f, z * 12f), Vector3.one * 12f, 0f);
            if (tile == null || CountRenderers(tile) == 0)
                throw new System.InvalidOperationException("Arena floor tile has no visible mesh. Refusing to build an empty arena.");
            AddFloorSupportColliders(tile);
            placed++;
        }
        if (placed != 169)
            throw new System.InvalidOperationException("Arena floor generation incomplete. Expected 169 tiles, got " + placed + ".");
    }

    private static void BuildFortress()
    {
        Vector3[] corners =
        {
            new Vector3(-21f,0f,-21f), new Vector3(-21f,0f,21f),
            new Vector3(21f,0f,-21f), new Vector3(21f,0f,21f)
        };

        foreach (Vector3 p in corners)
        {
            SpawnKenney("tower-square-base", p, Vector3.one * 2.15f, 0f);
            SpawnKenney("tower-square-mid", p + Vector3.up * 2.1f, Vector3.one * 2.15f, 0f);
            SpawnKenney("tower-square-top-roof", p + Vector3.up * 4.2f, Vector3.one * 2.15f, 0f);
        }

        for (int i = -2; i <= 2; i++)
        {
            float offset = i * 7f;
            if (i == 0)
            {
                SpawnKenney("wall-doorway", new Vector3(0f,0f,21f), Vector3.one * 2.2f, 0f);
                SpawnKenney("gate", new Vector3(0f,0f,21.2f), Vector3.one * 2.1f, 0f);
            }
            else
            {
                SpawnKenney("wall", new Vector3(offset,0f,21f), new Vector3(2.35f,2.2f,2.2f), 0f);
                SpawnKenney("wall", new Vector3(offset,0f,-21f), new Vector3(2.35f,2.2f,2.2f), 180f);
            }
            SpawnKenney("wall", new Vector3(21f,0f,offset), new Vector3(2.35f,2.2f,2.2f), 90f);
            SpawnKenney("wall", new Vector3(-21f,0f,offset), new Vector3(2.35f,2.2f,2.2f), -90f);
        }

        SpawnKenney("flag-banner-long", new Vector3(-17f,0f,16f), Vector3.one * 2.1f, 0f);
        SpawnKenney("flag-banner-long", new Vector3(17f,0f,16f), Vector3.one * 2.1f, 180f);
        SpawnKenney("siege-catapult", new Vector3(-15f,0f,-16f), Vector3.one * 1.55f, 25f);
        SpawnKenney("siege-trebuchet", new Vector3(15f,0f,-16f), Vector3.one * 1.45f, -25f);
    }

    private static void BuildVillageSetDressing()
    {
        Spawn(Village + "house-1.glb", "Imported village house", new Vector3(-15f,0f,13f), Vector3.one * 2.5f, 20f, true);
        Spawn(Village + "inn.glb", "Imported village inn", new Vector3(15f,0f,13f), Vector3.one * 2.25f, 160f, true);
        Spawn(Village + "blacksmith.glb", "Imported blacksmith", new Vector3(-15f,0f,-14f), Vector3.one * 2.1f, -15f, true);
        Spawn(Village + "bell-tower.glb", "Imported bell tower", new Vector3(15f,0f,-14f), Vector3.one * 2.15f, 25f, true);
        Spawn(Village + "well.glb", "Imported village well", new Vector3(-5f,0f,1f), Vector3.one * 2.1f, 0f, true);
        Spawn(Village + "bonfire-lit.glb", "Imported bonfire", new Vector3(5f,0f,1f), Vector3.one * 2.2f, 0f, true);

        Spawn(Village + "rock-1.glb", "Imported rock formation", new Vector3(-18f,0f,1f), Vector3.one * 2.8f, 25f, true);
        Spawn(Village + "rock-2.glb", "Imported rock formation", new Vector3(18f,0f,1f), Vector3.one * 2.5f, -30f, true);
        Spawn(Village + "rock-3.glb", "Imported rock formation", new Vector3(-12f,0f,-18f), Vector3.one * 2.2f, 12f, true);
        Spawn(Village + "rock-1.glb", "Imported rock formation", new Vector3(12f,0f,-18f), Vector3.one * 2.2f, -12f, true);

        SpawnKenney("tree-large", new Vector3(-19f,0f,-10f), Vector3.one * 2.1f, 12f);
        SpawnKenney("tree-large", new Vector3(19f,0f,10f), Vector3.one * 2.1f, -18f);
        SpawnKenney("tree-small", new Vector3(18f,0f,-10f), Vector3.one * 1.9f, 35f);
        SpawnKenney("tree-small", new Vector3(-18f,0f,10f), Vector3.one * 1.9f, -30f);
    }

    private static void BuildParkourRoutes()
    {
        // Elevated routes are built from the same imported stone-path and bridge meshes used in the map.
        Vector3[] west =
        {
            new Vector3(-16f,1.3f,-8f), new Vector3(-13f,2.6f,-4f), new Vector3(-10f,3.9f,0f),
            new Vector3(-13f,5.2f,4f), new Vector3(-16f,6.5f,8f)
        };
        Vector3[] east =
        {
            new Vector3(16f,1.3f,8f), new Vector3(13f,2.6f,4f), new Vector3(10f,3.9f,0f),
            new Vector3(13f,5.2f,-4f), new Vector3(16f,6.5f,-8f)
        };

        foreach (Vector3 p in west)
            Spawn(Village + "path-square.glb", "Parkour | imported raised path", p, Vector3.one * 5.2f, 0f, true);
        foreach (Vector3 p in east)
            Spawn(Village + "path-square.glb", "Parkour | imported raised path", p, Vector3.one * 5.2f, 0f);

        SpawnKenney("bridge-straight", new Vector3(-17f,1.35f,0f), new Vector3(2.2f,2.2f,3.8f), 0f);
        SpawnKenney("bridge-straight", new Vector3(17f,1.35f,0f), new Vector3(2.2f,2.2f,3.8f), 0f);
        Spawn(Village + "path-straight.glb", "Parkour | imported stair approach", new Vector3(-13f,1f,-8f), Vector3.one * 5f, 0f, true);
        Spawn(Village + "path-straight.glb", "Parkour | imported stair approach", new Vector3(13f,1f,8f), Vector3.one * 5f, 180f, true);
    }

    private static void BuildElementalShrines()
    {
        // Four distinct combat lanes lead to imported elemental shrines around the central arena.
        Vector3[] positions =
        {
            new Vector3(-16f,0f,0f),
            new Vector3(16f,0f,0f),
            new Vector3(0f,0f,16f),
            new Vector3(0f,0f,-16f)
        };
        string[] elements =
        {
            Elements + "20-element-fire.glb",
            Elements + "21-element-lightning.glb",
            Elements + "22-element-air.glb",
            Elements + "25-element-earth.glb"
        };
        string[] names = { "Fire", "Lightning", "Air", "Earth" };

        for (int i = 0; i < positions.Length; i++)
        {
            Vector3 position = positions[i];
            Spawn(Village + "path-square.glb", "Shrine platform | " + names[i],
                position, Vector3.one * 4.6f, i * 90f, true);
            SpawnKenney("tower-square-base", position + Vector3.up * .15f,
                Vector3.one * 1.15f, i * 90f);
            Spawn(elements[i], "Elemental shrine | " + names[i],
                position + Vector3.up * 1.65f, Vector3.one * .78f, i * 90f);
            SpawnKenney("flag-banner-long", position + new Vector3(0f,0f,2.1f),
                Vector3.one * .85f, i * 90f);
        }

        // Ready-made path modules make each shrine reachable without blocking the central spell arena.
        Spawn(Village + "path-straight.glb", "Shrine approach | west",
            new Vector3(-10f,.05f,0f), Vector3.one * 2.8f, 90f, true);
        Spawn(Village + "path-straight.glb", "Shrine approach | east",
            new Vector3(10f,.05f,0f), Vector3.one * 2.8f, -90f, true);
        Spawn(Village + "path-straight.glb", "Shrine approach | north",
            new Vector3(0f,.05f,10f), Vector3.one * 2.8f, 0f, true);
        Spawn(Village + "path-straight.glb", "Shrine approach | south",
            new Vector3(0f,.05f,-10f), Vector3.one * 2.8f, 180f, true);
    }

    private static void BuildArcaneLandmarks()
    {
        Spawn(Elements + "20-element-fire.glb", "Imported fire elemental focus", new Vector3(0f,1.2f,0f), Vector3.one * 1.35f, 0f, true);
        Spawn(Elements + "21-element-lightning.glb", "Imported lightning elemental focus", new Vector3(-6f,.9f,-5f), Vector3.one * .8f, 0f, true);
        Spawn(Elements + "22-element-air.glb", "Imported air elemental focus", new Vector3(6f,.9f,-5f), Vector3.one * .8f, 0f, true);
        Spawn(Elements + "23-element-water.glb", "Imported water elemental focus", new Vector3(-6f,.9f,5f), Vector3.one * .8f, 0f, true);
        Spawn(Elements + "25-element-earth.glb", "Imported earth elemental focus", new Vector3(6f,.9f,5f), Vector3.one * .8f, 0f, true);
    }

    private static void CreateNetworkPlayerPrefab()
    {
        Directory.CreateDirectory("Assets/Resources");
        GameObject networkPlayer = CreatePlayer();
        ConfigurePlayer(networkPlayer, null);
        ArcaneRushUpdater updater = networkPlayer.GetComponent<ArcaneRushUpdater>();
        if (updater != null) Object.DestroyImmediate(updater);
        networkPlayer.AddComponent<NetworkObject>();
        networkPlayer.AddComponent<OwnerNetworkTransform>();
        networkPlayer.AddComponent<NetworkHealth>();
        networkPlayer.AddComponent<NetworkCombatRelay>();
        networkPlayer.AddComponent<NetworkPlayerSetup>();

        const string prefabPath = "Assets/Resources/NetworkWizard.prefab";
        PrefabUtility.SaveAsPrefabAsset(networkPlayer, prefabPath);
        Object.DestroyImmediate(networkPlayer);
        AssetDatabase.SaveAssets();
        Debug.Log("ARCANE RUSH: network wizard prefab generated from the imported Quaternius character.");
    }

    private static GameObject CreatePlayer()
    {
        GameObject player = new GameObject("Player | Elemental Warrior");
        player.transform.position = new Vector3(0f,0f,-5f);
        CharacterController controller = player.AddComponent<CharacterController>();
        controller.height = 1.95f;
        controller.radius = .38f;
        controller.center = new Vector3(0f,.98f,0f);

        GameObject visual = Spawn(SingleCharacterModelPath, "Character Visual | Elemental Warrior", Vector3.zero, Vector3.one, 0f);
        if (visual == null) throw new System.InvalidOperationException("The only character model could not be loaded: " + SingleCharacterModelPath);
        visual.transform.SetParent(player.transform, false);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;

        Animation animation = visual.GetComponentInChildren<Animation>(true);
        if (animation == null) animation = visual.AddComponent<Animation>();
        animation.playAutomatically = false;
        animation.wrapMode = WrapMode.Loop;

        // Use the Legacy .anim copies generated for OnlyCharacter.prefab.
        // The raw glTFast subasset clips are Mecanim clips and cannot be added
        // directly to Unity's Legacy Animation component.
        foreach (string clipName in new[] { "Idle", "Run", "Cast" })
        {
            string animationAssetPath = "Assets/Resources/Characters/Animations/" + clipName + ".anim";
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(animationAssetPath);
            if (clip == null) continue;

            if (animation.GetClip(clipName) != null)
                animation.RemoveClip(clipName);
            animation.AddClip(clip, clipName);

            AnimationState state = animation[clipName];
            if (state != null)
                state.wrapMode = clipName == "Cast" ? WrapMode.Once : WrapMode.Loop;
        }
        if (animation.GetClip("Idle") != null) animation.Play("Idle");

        ThirdPersonMotor motor = player.AddComponent<ThirdPersonMotor>();
        motor.ConfigureAnimation(animation);
        player.AddComponent<SpellCaster>();
        player.AddComponent<SpellWheel>();
        player.AddComponent<PauseMenu>();
        player.AddComponent<ArcaneRushUpdater>();
        player.AddComponent<PlayerAppearance>();
        return player;
    }

    private static void ConfigurePlayer(GameObject player, Camera camera)
    {
        SpellCaster caster = player.GetComponent<SpellCaster>();
        if (caster == null) return;

        GameObject tornado = Resources.Load<GameObject>("Spells/OgnisteTornado");
        if (tornado == null) throw new System.InvalidOperationException("Animated Ogniste Tornado prefab was not generated.");
        Texture2D fire = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/ThirdParty/KenneyParticlePack/fire_01.png");
        Texture2D circle = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/ThirdParty/KenneyUI/button_rectangle_border.png");
        caster.ConfigureReadyAssets(new[] { tornado }, null, new[] { fire }, null);

        Transform castPoint = new GameObject("Spell cast point").transform;
        castPoint.SetParent(player.transform, false);
        castPoint.localPosition = new Vector3(0f,1.25f,.45f);
        caster.ConfigureAim(camera, castPoint);

        Texture2D wheelPanel = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/ThirdParty/KenneyUI/button_rectangle_border.png");
        Texture2D wheelButton = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/ThirdParty/KenneyUI/button_rectangle_depth_flat.png");
        SpellWheel wheel = player.GetComponent<SpellWheel>();
        if (wheel != null) wheel.ConfigureUiAssets(wheelPanel, wheelButton, new[] { fire }, circle);

        Sprite panelSprite = ReadyAssetImporter.LoadSprite("Assets/Art/ThirdParty/KenneyUI/button_rectangle_border.png");
        Sprite buttonSprite = ReadyAssetImporter.LoadSprite("Assets/Art/ThirdParty/KenneyUI/button_rectangle_depth_flat.png");
        PauseMenu pause = player.GetComponent<PauseMenu>();
        if (pause != null) pause.ConfigureUiAssets(panelSprite, buttonSprite);
    }

    private static void CreateTrainingDummy(Vector3 position)
    {
        GameObject root = new GameObject("Training Dummy | imported model");
        root.transform.position = position;
        CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
        collider.height = 2.1f;
        collider.radius = .48f;
        collider.center = new Vector3(0f,1.05f,0f);
        Rigidbody body = root.AddComponent<Rigidbody>();
        body.mass = 4f;
        body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        root.AddComponent<TrainingDummy>();

        GameObject model = Spawn("Assets/Art/ThirdParty/Quaternius/FantasyProps/dummy.glb", "Imported wooden training target mesh", position, Vector3.one * 1.45f, 0f);
        if (model != null) model.transform.SetParent(root.transform, true);
    }

    private static Camera CreateCamera(Transform target)
    {
        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 65f;
        camera.nearClipPlane = .08f;
        camera.farClipPlane = 180f;
        cameraObject.AddComponent<AudioListener>();
        cameraObject.AddComponent<AimReticleUI>();
        OrbitCamera orbit = cameraObject.AddComponent<OrbitCamera>();
        orbit.SetTarget(target);
        cameraObject.transform.position = new Vector3(0f,4f,-11f);
        return camera;
    }

    private static void ValidateGeneratedArena(GameObject player, Camera camera)
    {
        GameObject island = GameObject.Find("Breeze Island 2 | map");
        int islandRenderers = CountRenderers(island);
        int islandColliders = CountSolidColliders(island);
        if (island == null || islandRenderers == 0 || islandColliders == 0)
        {
            GameObject[] tiles = Object.FindObjectsOfType<GameObject>();
            int floorTiles = 0;
            int visibleRenderers = 0;
            int solidColliders = 0;
            foreach (GameObject item in tiles)
            {
                if (item == null || item.name != "Basic Arena | Stone Tile") continue;
                floorTiles++;
                foreach (Renderer renderer in item.GetComponentsInChildren<Renderer>(true))
                    if (renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy)
                        visibleRenderers++;
                foreach (Collider collider in item.GetComponentsInChildren<Collider>(true))
                    if (collider != null && !collider.isTrigger)
                        solidColliders++;
            }

            if (floorTiles != 169 || visibleRenderers < 169 || solidColliders < 169)
                throw new System.InvalidOperationException("Arena validation failed before build: Basic Arena floor is missing or incomplete; fallback floor tiles=" +
                    floorTiles + ", visible mesh renderers=" + visibleRenderers + ", solid colliders=" +
                    solidColliders + ". Expected 169 of each.");
        }
        if (player == null || camera == null || camera.GetComponent<OrbitCamera>() == null)
            throw new System.InvalidOperationException("Arena validation failed: player or playable camera is missing.");

        if (island != null && islandRenderers > 0 && islandColliders > 0)
            ValidateWalkableMapSpawns(island);

        Debug.Log(island != null && islandRenderers > 0 && islandColliders > 0
            ? "ARCANE RUSH arena validation passed: Breeze Island 2 has visible mesh renderers, solid colliders and walkable player spawn surfaces, player and camera present."
            : "ARCANE RUSH arena validation passed: fallback 169-tile floor, player and camera present.");
    }

    private static void ValidateWalkableMapSpawns(GameObject island)
    {
        Physics.SyncTransforms();
        Vector3[] spawnPositions =
        {
            new Vector3(0f, 0f, -5f),
            new Vector3(0f, 0f, 5f),
            new Vector3(4f, 0f, 5f),
            new Vector3(-4f, 0f, 8f),
            new Vector3(0f, 0f, 8f),
            new Vector3(4f, 0f, 8f),
            new Vector3(-4f, 0f, 11f),
            new Vector3(0f, 0f, 11f)
        };

        foreach (Vector3 spawn in spawnPositions)
        {
            RaycastHit[] hits = Physics.RaycastAll(
                new Vector3(spawn.x, 500f, spawn.z),
                Vector3.down,
                1000f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            bool foundWalkableMapSurface = false;
            float surfaceHeight = float.NegativeInfinity;
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider == null) continue;
                Transform hitTransform = hit.collider.transform;
                if (hitTransform != island.transform && !hitTransform.IsChildOf(island.transform)) continue;
                if (hit.normal.y < .2f) continue;
                foundWalkableMapSurface = true;
                surfaceHeight = Mathf.Max(surfaceHeight, hit.point.y);
            }

            if (!foundWalkableMapSurface)
                throw new System.InvalidOperationException(
                    "Breeze Island 2 has no walkable collider surface below player spawn at X=" +
                    spawn.x + ", Z=" + spawn.z + ".");

            Debug.Log("Breeze Island 2 walkable spawn verified at X=" + spawn.x +
                ", Z=" + spawn.z + ", surface Y=" + surfaceHeight + ".");
        }
    }

    private static void CreateLighting()
    {
        GameObject sun = new GameObject("Directional Light | cold dusk");
        Light light = sun.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        light.color = new Color(.76f,.85f,1f);
        sun.transform.rotation = Quaternion.Euler(38f,-32f,0f);

        GameObject fill = new GameObject("Blue arena fill");
        Light fillLight = fill.AddComponent<Light>();
        fillLight.type = LightType.Directional;
        fillLight.intensity = .32f;
        fillLight.color = new Color(.2f,.42f,1f);
        fill.transform.rotation = Quaternion.Euler(18f,145f,0f);
    }

    private static void EnsureImportedModel(string path)
    {
        if (!File.Exists(path))
            throw new System.IO.FileNotFoundException("Required map model is missing from the project.", path);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (source == null)
        {
            Object mainAsset = AssetDatabase.LoadMainAssetAtPath(path);
            source = mainAsset as GameObject;
        }
        if (source == null || CountRenderers(source) == 0)
            throw new System.InvalidOperationException("glTFast did not import visible mesh geometry for: " + path);
    }

    private static int CountRenderers(GameObject root)
    {
        return root == null ? 0 : root.GetComponentsInChildren<Renderer>(true).Length;
    }

    private static GameObject Spawn(string path, string name, Vector3 position, Vector3 scale, float yaw, bool collidable = false)
    {
        if (!File.Exists(path))
            throw new System.IO.FileNotFoundException("Required ready-made model is missing.", path);
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (source == null)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        if (source == null)
        {
            Debug.LogError("ARCANE RUSH: required ready-made asset failed to import: " + path);
            return null;
        }
        if (CountRenderers(source) == 0)
            throw new System.InvalidOperationException("Imported model contains no visible renderers: " + path);
        GameObject instance = Object.Instantiate(source);
        instance.name = name;
        if (name == "Breeze Island 2 | map")
            PlayerAppearance.EnsureImportedMaterialColors(instance, true);
        instance.transform.position = position;
        instance.transform.rotation = Quaternion.Euler(0f,yaw,0f);
        instance.transform.localScale = scale;
        if (collidable) AddImportedMeshColliders(instance);
        return instance;
    }

    private static void AddFloorSupportColliders(GameObject tile)
    {
        if (tile == null) return;
        int colliderCount = 0;
        foreach (MeshFilter filter in tile.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh == null) continue;
            BoxCollider collider = filter.GetComponent<BoxCollider>();
            if (collider == null) collider = filter.gameObject.AddComponent<BoxCollider>();
            Bounds bounds = filter.sharedMesh.bounds;
            collider.center = bounds.center;
            collider.size = new Vector3(
                Mathf.Max(bounds.size.x, .1f),
                Mathf.Max(bounds.size.y, .08f),
                Mathf.Max(bounds.size.z, .1f));
            collider.isTrigger = false;
            colliderCount++;
        }
        if (colliderCount == 0)
        {
            BoxCollider fallback = tile.GetComponent<BoxCollider>();
            if (fallback == null) fallback = tile.AddComponent<BoxCollider>();
            fallback.size = new Vector3(1f, .08f, 1f);
            fallback.isTrigger = false;
            Debug.LogWarning("ARCANE RUSH: using a fallback support collider for floor tile: " + tile.name);
        }
    }

    private static void AddImportedMeshColliders(GameObject instance)
    {
        foreach (MeshFilter filter in instance.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh == null || filter.GetComponent<Collider>() != null) continue;
            MeshCollider collider = filter.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = filter.sharedMesh;
        }
    }

    private static Material CreateKenneyMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader);
        Texture2D atlas = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/ThirdParty/KenneyCastleKit/Textures/colormap.png");
        if (atlas != null) material.mainTexture = atlas;
        material.color = Color.white;
        return material;
    }

    private static GameObject SpawnKenney(string assetName, Vector3 position, Vector3 scale, float yaw)
    {
        string path = Kenney + assetName + ".fbx";
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (source == null)
        {
            Debug.LogWarning("ARCANE RUSH: optional Kenney asset missing: " + path);
            return null;
        }
        GameObject instance = Object.Instantiate(source);
        instance.name = "Kenney imported mesh | " + assetName;
        instance.transform.position = position;
        instance.transform.rotation = Quaternion.Euler(0f,yaw,0f);
        instance.transform.localScale = scale;
        AddImportedMeshColliders(instance);
        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++) materials[i] = kenneyMaterial;
            renderer.sharedMaterials = materials;
        }
        return instance;
    }
}
#endif
