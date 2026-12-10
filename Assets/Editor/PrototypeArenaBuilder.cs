#if UNITY_EDITOR
using ArcaneRush;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

public static class PrototypeArenaBuilder
{
    [MenuItem("ARCANE RUSH/Create Prototype Arena")]
    public static void CreateArena()
    {
        if (!EditorSceneManager.SaveOpenScenes()) return;
        BuildArena();
    }

    public static void CreateArenaForBuild()
    {
        BuildArena();
    }

    private static void BuildArena()
    {
        Directory.CreateDirectory("Assets/Scenes");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Arena Floor";
        ground.transform.localScale = new Vector3(5f, 1f, 5f);
        ground.GetComponent<Renderer>().sharedMaterial = MakeMaterial(new Color(0.22f, 0.27f, 0.3f));

        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.transform.position = new Vector3(0f, 1f, -4f);
        Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
        CharacterController controller = player.AddComponent<CharacterController>();
        controller.height = 2f;
        controller.radius = 0.42f;
        controller.center = Vector3.zero;
        player.AddComponent<ThirdPersonMotor>();
        player.AddComponent<SpellCaster>();
        player.AddComponent<SpellWheel>();
        player.AddComponent<ArcaneRushUpdater>();
        player.GetComponent<Renderer>().sharedMaterial = MakeMaterial(new Color(0.15f, 0.55f, 0.95f));

        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 70f;
        cameraObject.AddComponent<AudioListener>();
        OrbitCamera orbit = cameraObject.AddComponent<OrbitCamera>();
        orbit.SetTarget(player.transform);
        cameraObject.transform.position = new Vector3(0f, 4f, -10f);

        GameObject dummy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        dummy.name = "Training Dummy";
        dummy.transform.position = new Vector3(0f, 1f, 5f);
        dummy.GetComponent<Renderer>().sharedMaterial = MakeMaterial(new Color(0.65f, 0.35f, 0.25f));
        dummy.AddComponent<Rigidbody>();
        dummy.AddComponent<TrainingDummy>();

        GameObject lightObject = new GameObject("Directional Light");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.ambientLight = new Color(0.45f, 0.48f, 0.55f);

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/PrototypeArena.unity");
        Selection.activeGameObject = player;
        Debug.Log("ARCANE RUSH prototype arena created.");
    }

    private static Material MakeMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader);
        material.color = color;
        return material;
    }
}
#endif
