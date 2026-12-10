#if UNITY_EDITOR
using ArcaneRush;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using System.IO;

public static class MainMenuBuilder
{
    [MenuItem("ARCANE RUSH/Create Main Menu")]
    public static void CreateMenu()
    {
        if (!EditorSceneManager.SaveOpenScenes()) return;
        CreateMenuForBuild();
    }

    public static void CreateMenuForBuild()
    {
        Directory.CreateDirectory("Assets/Scenes");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        string plazaModel = "Assets/Art/ThirdParty/Quaternius/MedievalVillage/path-square.glb";
        AssetDatabase.ImportAsset(plazaModel, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        GameObject plazaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(plazaModel);
        if (plazaPrefab == null || plazaPrefab.GetComponentsInChildren<Renderer>(true).Length == 0)
            throw new System.InvalidOperationException("Menu plaza model failed to import. Refusing to build an empty menu environment.");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Spawn("Assets/Art/ThirdParty/Quaternius/MedievalVillage/path-square.glb", "Menu plaza", new Vector3(0f,0f,0f), Vector3.one * 18f, 0f);
        Spawn("Assets/Art/ThirdParty/Quaternius/MedievalVillage/path-square.glb", "Menu plaza east", new Vector3(9f,0f,0f), Vector3.one * 18f, 0f);
        Spawn("Assets/Art/ThirdParty/Quaternius/MedievalVillage/path-square.glb", "Menu plaza west", new Vector3(-9f,0f,0f), Vector3.one * 18f, 0f);
        Spawn("Assets/Art/ThirdParty/Quaternius/MedievalVillage/path-square.glb", "Menu plaza north", new Vector3(0f,0f,9f), Vector3.one * 18f, 0f);
        Spawn("Assets/Art/ThirdParty/Quaternius/MedievalVillage/path-square.glb", "Menu plaza south", new Vector3(0f,0f,-9f), Vector3.one * 18f, 0f);

        Spawn("Assets/Art/ThirdParty/Quaternius/MedievalVillage/house-1.glb", "Village house", new Vector3(9f,0f,7f), Vector3.one * 2.5f, -18f);
        Spawn("Assets/Art/ThirdParty/Quaternius/MedievalVillage/inn.glb", "Village inn", new Vector3(15f,0f,-7f), Vector3.one * 2.3f, 165f);
        Spawn("Assets/Art/ThirdParty/Quaternius/MedievalVillage/bell-tower.glb", "Village bell tower", new Vector3(-10f,0f,7f), Vector3.one * 2.2f, -25f);
        Spawn("Assets/Art/ThirdParty/Quaternius/MedievalVillage/blacksmith.glb", "Village blacksmith", new Vector3(-13f,0f,-8f), Vector3.one * 2.1f, 20f);
        Spawn("Assets/Art/ThirdParty/Quaternius/MedievalVillage/well.glb", "Village well", new Vector3(2f,0f,5f), Vector3.one * 2.2f, 0f);
        Spawn("Assets/Art/ThirdParty/Quaternius/MedievalVillage/bonfire-lit.glb", "Village bonfire", new Vector3(-3f,0f,3f), Vector3.one * 2.1f, 0f);

        GameObject wizard = Spawn("Assets/Art/ThirdParty/Quaternius/UltimateAnimatedCharacter/wizard.glb", "Menu wizard showcase", new Vector3(1f,0f,-1f), Vector3.one * .72f, 25f);
        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 42f;
        camera.nearClipPlane = .08f;
        camera.farClipPlane = 180f;
        cameraObject.AddComponent<AudioListener>();
        cameraObject.transform.position = new Vector3(0f,4.2f,-20f);
        cameraObject.transform.LookAt(new Vector3(1f,1.9f,1f));

        GameObject sun = new GameObject("Menu | Directional Light");
        Light sunlight = sun.AddComponent<Light>();
        sunlight.type = LightType.Directional;
        sunlight.intensity = 1.25f;
        sunlight.color = new Color(.78f,.86f,1f);
        sun.transform.rotation = Quaternion.Euler(38f,-28f,0f);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.32f,.38f,.48f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(.12f,.18f,.25f);
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = .012f;

        GameObject manager = new GameObject("Main Menu Controller");
        MainMenuController controller = manager.AddComponent<MainMenuController>();
        Sprite panel = ReadyAssetImporter.LoadSprite("Assets/Art/ThirdParty/KenneyUI/button_rectangle_border.png");
        Sprite button = ReadyAssetImporter.LoadSprite("Assets/Art/ThirdParty/KenneyUI/button_rectangle_depth_flat.png");
        controller.Configure(panel, button, wizard != null ? wizard.transform : null);

        GameObject networkRoot = new GameObject("ARCANE RUSH | Network Services");
        UnityTransport transport = networkRoot.AddComponent<UnityTransport>();
        NetworkManager networkManager = networkRoot.AddComponent<NetworkManager>();
        networkManager.NetworkConfig.NetworkTransport = transport;
        networkManager.NetworkConfig.EnableSceneManagement = true;
        GameObject networkPlayerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/NetworkWizard.prefab");
        if (networkPlayerPrefab == null)
            Debug.LogError("ARCANE RUSH: generated network player prefab is missing.");
        else
            networkManager.NetworkConfig.PlayerPrefab = networkPlayerPrefab;
        networkRoot.AddComponent<ArcaneMultiplayerManager>();

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainMenu.unity");
        Debug.Log("ARCANE RUSH: asset-based main menu scene generated.");
    }

    private static GameObject Spawn(string path, string name, Vector3 position, Vector3 scale, float yaw)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (source == null || source.GetComponentsInChildren<Renderer>(true).Length == 0)
            throw new System.InvalidOperationException("ARCANE RUSH: missing visible imported art asset: " + path);
        GameObject instance = Object.Instantiate(source);
        instance.name = name;
        instance.transform.position = position;
        instance.transform.rotation = Quaternion.Euler(0f,yaw,0f);
        instance.transform.localScale = scale;
        return instance;
    }
}
#endif
