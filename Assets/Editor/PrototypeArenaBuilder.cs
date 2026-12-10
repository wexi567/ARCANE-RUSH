#if UNITY_EDITOR
using ArcaneRush;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

public static class PrototypeArenaBuilder
{
    private static Material stone, darkStone, trim, metal, wood, cloth, blueGlow, cyanGlow, orangeGlow, floorMat, dummyWood, kenneyMaterial;

    [MenuItem("ARCANE RUSH/Create Prototype Arena")]
    public static void CreateArena()
    {
        if (!EditorSceneManager.SaveOpenScenes()) return;
        BuildArena();
    }

    public static void CreateArenaForBuild() { BuildArena(); }

    private static void BuildArena()
    {
        Directory.CreateDirectory("Assets/Scenes");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        stone = Mat(new Color(.27f,.32f,.38f));
        darkStone = Mat(new Color(.105f,.14f,.19f));
        trim = Mat(new Color(.43f,.51f,.59f), .12f);
        metal = Mat(new Color(.12f,.2f,.27f), .65f);
        wood = Mat(new Color(.22f,.105f,.055f));
        dummyWood = Mat(new Color(.38f,.19f,.085f));
        cloth = Mat(new Color(.035f,.12f,.23f));
        blueGlow = Mat(new Color(.025f,.38f,.95f), 1.8f);
        cyanGlow = Mat(new Color(.08f,.75f,1f), 2.2f);
        orangeGlow = Mat(new Color(1f,.24f,.035f), 2f);
        floorMat = Mat(new Color(.19f,.235f,.28f));
        kenneyMaterial = CreateKenneyMaterial();

        BuildArenaFloor();
        BuildPerimeter();
        BuildImportedSetDressing();
        BuildCentralLandmark();
        BuildParkourCourse();
        BuildTorchesAndCrystals();

        GameObject player = CreatePlayer();
        CreateTrainingDummy(new Vector3(0f,0f,7f));
        CreateTrainingDummy(new Vector3(-7f,0f,2f));
        CreateTrainingDummy(new Vector3(7f,0f,2f));
        CreateCamera(player.transform);
        CreateLighting();

        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(.105f,.15f,.21f);
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = .008f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.28f,.34f,.43f);
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/PrototypeArena.unity");
        Selection.activeGameObject = player;
        Debug.Log("ARCANE RUSH: detailed fantasy arena generated.");
    }

    private static void BuildArenaFloor()
    {
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Arena | Ancient stone floor";
        ground.transform.localScale = new Vector3(5f,1f,5f);
        ground.GetComponent<Renderer>().sharedMaterial = floorMat;
        for (int i=-4;i<=4;i++)
        {
            Cube("Floor inlay X " + i, new Vector3(i*5f,.012f,0), new Vector3(.045f,.018f,48f), darkStone);
            Cube("Floor inlay Z " + i, new Vector3(0,.013f,i*5f), new Vector3(48f,.018f,.045f), darkStone);
        }
        // Concentric magical seal in the arena's centre.
        for (int i=0;i<3;i++)
        {
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Ancient rune ring " + i;
            ring.transform.position = new Vector3(0,.035f+i*.006f,0);
            ring.transform.localScale = new Vector3(12f-i*1.5f,.018f,12f-i*1.5f);
            ring.GetComponent<Renderer>().sharedMaterial = i==1 ? blueGlow : trim;
            Object.DestroyImmediate(ring.GetComponent<Collider>());
        }
        for (int i=0;i<8;i++)
        {
            float a=i*Mathf.PI/4f;
            Vector3 p=new Vector3(Mathf.Cos(a)*4.4f,.07f,Mathf.Sin(a)*4.4f);
            Cube("Rune marker",p,new Vector3(.22f,.035f,1.1f),cyanGlow).transform.rotation=Quaternion.Euler(0,-i*45f,0);
        }
    }

    private static void BuildPerimeter()
    {
        // Raised boundary and four monumental corner towers.
        Cube("North fortress wall",new Vector3(0,2.1f,24f),new Vector3(50f,4.2f,1.2f),darkStone);
        Cube("South fortress wall",new Vector3(0,2.1f,-24f),new Vector3(50f,4.2f,1.2f),darkStone);
        Cube("East fortress wall",new Vector3(24f,2.1f,0),new Vector3(1.2f,4.2f,50f),darkStone);
        Cube("West fortress wall",new Vector3(-24f,2.1f,0),new Vector3(1.2f,4.2f,50f),darkStone);
        for(int x=-2;x<=2;x++)
        {
            Cube("North wall cap",new Vector3(x*9f,4.35f,24f),new Vector3(5.5f,.45f,1.7f),stone);
            Cube("South wall cap",new Vector3(x*9f,4.35f,-24f),new Vector3(5.5f,.45f,1.7f),stone);
        }
        for(int z=-2;z<=2;z++)
        {
            Cube("East wall cap",new Vector3(24f,4.35f,z*9f),new Vector3(1.7f,.45f,5.5f),stone);
            Cube("West wall cap",new Vector3(-24f,4.35f,z*9f),new Vector3(1.7f,.45f,5.5f),stone);
        }
        Vector3[] corners={new Vector3(-21,0,-21),new Vector3(-21,0,21),new Vector3(21,0,-21),new Vector3(21,0,21)};
        foreach(Vector3 p in corners) BuildTower(p);
        // Repeated wall buttresses make the perimeter read as architecture.
        for(int i=-2;i<=2;i++)
        {
            BuildButtress(new Vector3(i*9f,0,23.1f));
            BuildButtress(new Vector3(i*9f,0,-23.1f));
            BuildButtress(new Vector3(23.1f,0,i*9f));
            BuildButtress(new Vector3(-23.1f,0,i*9f));
        }
    }

    private static void BuildTower(Vector3 p)
    {
        Cube("Tower base",p+Vector3.up*1.1f,new Vector3(6f,2.2f,6f),stone);
        Cube("Tower shaft",p+Vector3.up*4.1f,new Vector3(4.5f,4f,4.5f),darkStone);
        Cube("Tower crown",p+Vector3.up*6.25f,new Vector3(5.8f,.55f,5.8f),trim);
        for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
            Cube("Tower merlon",p+new Vector3(x*1.7f,7f,z*1.7f),new Vector3(.9f,1.2f,.9f),stone);
        GameObject crystal=Primitive(PrimitiveType.Sphere,"Tower arcane crystal",p+Vector3.up*8f,new Vector3(1.05f,2f,1.05f),cyanGlow);
        crystal.transform.rotation=Quaternion.Euler(0,45,0);
        Light l=crystal.AddComponent<Light>(); l.color=new Color(.08f,.55f,1f); l.intensity=2.2f; l.range=9f;
    }

    private static void BuildButtress(Vector3 p)
    {
        Cube("Wall buttress",p+Vector3.up*2f,new Vector3(1.25f,4f,1.5f),stone);
        Cube("Buttress cap",p+Vector3.up*4.15f,new Vector3(1.8f,.35f,1.9f),trim);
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

    private static void BuildImportedSetDressing()
    {
        // Real modular meshes from Kenney's CC0 Castle Kit replace the primitive-only look.
        Vector3[] towers = {
            new Vector3(-20f,0f,-20f), new Vector3(-20f,0f,20f),
            new Vector3(20f,0f,-20f), new Vector3(20f,0f,20f)
        };
        foreach (Vector3 p in towers)
        {
            SpawnKenney("tower-square-base", p, Vector3.one * 2.15f, 0f);
            SpawnKenney("tower-square-mid", p + Vector3.up * 2.05f, Vector3.one * 2.15f, 0f);
            SpawnKenney("tower-square-top-roof", p + Vector3.up * 4.1f, Vector3.one * 2.15f, 0f);
        }

        SpawnKenney("wall-doorway", new Vector3(0f,0f,23.2f), Vector3.one * 2.2f, 0f);
        SpawnKenney("gate", new Vector3(0f,0f,23.5f), Vector3.one * 2.2f, 0f);
        SpawnKenney("bridge-straight", new Vector3(0f,0.1f,-18f), new Vector3(2.2f,2.2f,3.8f), 0f);
        SpawnKenney("siege-catapult", new Vector3(-14f,0f,-17f), Vector3.one * 1.65f, 25f);
        SpawnKenney("siege-trebuchet", new Vector3(14f,0f,-17f), Vector3.one * 1.45f, -25f);

        SpawnKenney("flag-banner-long", new Vector3(-17f,0f,15f), Vector3.one * 2.3f, 0f);
        SpawnKenney("flag-banner-long", new Vector3(17f,0f,15f), Vector3.one * 2.3f, 180f);
        SpawnKenney("tree-large", new Vector3(-19f,0f,-11f), Vector3.one * 2.5f, 12f);
        SpawnKenney("tree-large", new Vector3(19f,0f,11f), Vector3.one * 2.5f, -18f);
        SpawnKenney("tree-small", new Vector3(18f,0f,-11f), Vector3.one * 2.2f, 35f);
        SpawnKenney("tree-small", new Vector3(-18f,0f,11f), Vector3.one * 2.2f, -30f);
        SpawnKenney("rocks-large", new Vector3(-18f,0f,2f), Vector3.one * 1.8f, 15f);
        SpawnKenney("rocks-large", new Vector3(18f,0f,-2f), Vector3.one * 1.8f, -15f);
        SpawnKenney("rocks-small", new Vector3(-12f,0f,-19f), Vector3.one * 1.7f, 0f);
        SpawnKenney("rocks-small", new Vector3(12f,0f,-19f), Vector3.one * 1.7f, 0f);
    }

    private static void SpawnKenney(string assetName, Vector3 position, Vector3 scale, float yaw)
    {
        string path = "Assets/Art/ThirdParty/KenneyCastleKit/Models/" + assetName + ".fbx";
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (source == null)
        {
            Debug.LogWarning("ARCANE RUSH: missing Kenney asset: " + path);
            return;
        }

        GameObject instance = Object.Instantiate(source);
        instance.name = "Kenney | " + assetName;
        instance.transform.position = position;
        instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        instance.transform.localScale = scale;
        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++) materials[i] = kenneyMaterial;
            renderer.sharedMaterials = materials;
        }
    }

    private static void BuildCentralLandmark()
    {
        // A broken-looking, layered obelisk gives the arena a clear focal point.
        Cube("Obelisk plinth",new Vector3(0,.35f,0),new Vector3(3.2f,.7f,3.2f),darkStone);
        Cube("Obelisk lower step",new Vector3(0,.78f,0),new Vector3(2.5f,.22f,2.5f),trim);
        GameObject obelisk=Primitive(PrimitiveType.Cube,"Floating rune obelisk",new Vector3(0,3.2f,0),new Vector3(1.05f,4.4f,1.05f),stone);
        obelisk.transform.rotation=Quaternion.Euler(0,45,0);
        GameObject core=Primitive(PrimitiveType.Sphere,"Obelisk heart",new Vector3(0,3.1f,0),new Vector3(1.05f,1.55f,1.05f),blueGlow);
        core.transform.rotation=Quaternion.Euler(0,22,0);
        Light light=core.AddComponent<Light>(); light.color=new Color(.04f,.3f,1f); light.intensity=3f; light.range=13f;
        for(int i=0;i<4;i++)
        {
            float a=i*Mathf.PI*.5f;
            Vector3 p=new Vector3(Mathf.Cos(a)*3.3f,1.6f,Mathf.Sin(a)*3.3f);
            GameObject shard=Primitive(PrimitiveType.Sphere,"Orbiting rune shard",p,new Vector3(.5f,1.25f,.5f),cyanGlow);
            shard.transform.rotation=Quaternion.Euler(0,i*90f,35f);
        }
        // Four arches frame the centre from the cardinal directions.
        BuildArch(new Vector3(0,0,10f),0);
        BuildArch(new Vector3(0,0,-10f),180);
        BuildArch(new Vector3(10f,0,0),90);
        BuildArch(new Vector3(-10f,0,0),-90);
    }

    private static void BuildArch(Vector3 p,float yaw)
    {
        GameObject root=new GameObject("Ancient rune arch"); root.transform.position=p; root.transform.rotation=Quaternion.Euler(0,yaw,0);
        ChildCube(root.transform,"Arch left",new Vector3(-2f,2.3f,0),new Vector3(.65f,4.6f,.8f),stone);
        ChildCube(root.transform,"Arch right",new Vector3(2f,2.3f,0),new Vector3(.65f,4.6f,.8f),stone);
        ChildCube(root.transform,"Arch lintel",new Vector3(0,4.5f,0),new Vector3(4.6f,.7f,.9f),trim);
        ChildCube(root.transform,"Arch rune",new Vector3(0,3.7f,-.48f),new Vector3(.22f,1.2f,.08f),cyanGlow);
    }

    private static void BuildParkourCourse()
    {
        Vector3[] platforms={
            new Vector3(-15,1.1f,-8),new Vector3(-12,2.2f,-4),new Vector3(-9,3.2f,0),
            new Vector3(-13,4.3f,5),new Vector3(-8,5.4f,9),
            new Vector3(15,1.1f,8),new Vector3(12,2.2f,4),new Vector3(9,3.2f,0),
            new Vector3(13,4.3f,-5),new Vector3(8,5.4f,-9)
        };
        for(int i=0;i<platforms.Length;i++)
        {
            Vector3 p=platforms[i];
            Cube("Parkour floating platform "+i,p,new Vector3(3.2f,.65f,3.2f),i%2==0?stone:darkStone);
            Cube("Platform luminous edge "+i,p+Vector3.down*.31f,new Vector3(3.25f,.08f,3.25f),blueGlow);
            for(int c=-1;c<=1;c+=2)
                Cube("Platform corner rune",p+new Vector3(c*1.25f,.38f,c*1.25f),new Vector3(.18f,.08f,.18f),cyanGlow);
        }
        // Raised bridges along the side lanes.
        Cube("West raised bridge",new Vector3(-17f,1.1f,0),new Vector3(3f,.45f,13f),stone);
        Cube("East raised bridge",new Vector3(17f,1.1f,0),new Vector3(3f,.45f,13f),stone);
        for(int i=0;i<5;i++)
        {
            Cube("Bridge glowing seam",new Vector3(-17f,1.34f,-5f+i*2.5f),new Vector3(3.05f,.06f,.12f),cyanGlow);
            Cube("Bridge glowing seam",new Vector3(17f,1.34f,-5f+i*2.5f),new Vector3(3.05f,.06f,.12f),cyanGlow);
        }
    }

    private static void BuildTorchesAndCrystals()
    {
        Vector3[] torchPositions={new Vector3(-6,0,-14),new Vector3(6,0,-14),new Vector3(-6,0,14),new Vector3(6,0,14),new Vector3(-19,0,0),new Vector3(19,0,0)};
        foreach(Vector3 p in torchPositions)
        {
            Cylinder("Torch stone base",p+Vector3.up*.35f,.48f,.7f,stone);
            Cylinder("Torch iron stem",p+Vector3.up*1.25f,.13f,1.2f,metal);
            GameObject flame=Primitive(PrimitiveType.Sphere,"Arcane torch flame",p+Vector3.up*2f,new Vector3(.35f,.65f,.35f),orangeGlow);
            Light l=flame.AddComponent<Light>(); l.color=new Color(1f,.32f,.08f); l.intensity=2.4f; l.range=8f;
        }
        Vector3[] crystals={new Vector3(-4,0,-7),new Vector3(4,0,-7),new Vector3(-4,0,7),new Vector3(4,0,7)};
        foreach(Vector3 p in crystals)
        {
            GameObject c=Primitive(PrimitiveType.Sphere,"Ground arcane crystal",p+Vector3.up*.9f,new Vector3(.8f,1.8f,.8f),blueGlow);
            c.transform.rotation=Quaternion.Euler(0,25,12);
            Light l=c.AddComponent<Light>(); l.color=new Color(.04f,.35f,1f); l.intensity=1.5f; l.range=6f;
        }
    }

    private static GameObject CreatePlayer()
    {
        GameObject player=new GameObject("Player");
        player.transform.position=new Vector3(0,1f,-4f);
        CharacterController cc=player.AddComponent<CharacterController>();
        cc.height=2f; cc.radius=.42f; cc.center=new Vector3(0,0,0);
        player.AddComponent<ThirdPersonMotor>();
        player.AddComponent<SpellCaster>();
        player.AddComponent<SpellWheel>();
        player.AddComponent<ArcaneRushUpdater>();
        Transform visual=new GameObject("Mage | low-poly character model").transform;
        visual.SetParent(player.transform,false);
        // Boots, legs, tunic, shoulders, arms and head are separate readable forms.
        Part(visual,PrimitiveType.Cube,"Left boot",new Vector3(-.2f,-.78f,.08f),new Vector3(.28f,.28f,.48f),metal);
        Part(visual,PrimitiveType.Cube,"Right boot",new Vector3(.2f,-.78f,.08f),new Vector3(.28f,.28f,.48f),metal);
        Part(visual,PrimitiveType.Capsule,"Left leg",new Vector3(-.2f,-.42f,0),new Vector3(.25f,.55f,.25f),cloth);
        Part(visual,PrimitiveType.Capsule,"Right leg",new Vector3(.2f,-.42f,0),new Vector3(.25f,.55f,.25f),cloth);
        Part(visual,PrimitiveType.Capsule,"Mage robe",new Vector3(0,.02f,0),new Vector3(.78f,.82f,.48f),cloth);
        Part(visual,PrimitiveType.Sphere,"Chest armor",new Vector3(0,.16f,.24f),new Vector3(.55f,.55f,.16f),metal);
        Part(visual,PrimitiveType.Sphere,"Arcane chest gem",new Vector3(0,.18f,.34f),new Vector3(.19f,.19f,.09f),cyanGlow);
        Part(visual,PrimitiveType.Sphere,"Left shoulder pauldron",new Vector3(-.48f,.37f,0),new Vector3(.36f,.3f,.36f),trim);
        Part(visual,PrimitiveType.Sphere,"Right shoulder pauldron",new Vector3(.48f,.37f,0),new Vector3(.36f,.3f,.36f),trim);
        Part(visual,PrimitiveType.Capsule,"Left arm",new Vector3(-.52f,.02f,0),new Vector3(.2f,.48f,.2f),cloth);
        Part(visual,PrimitiveType.Capsule,"Right arm",new Vector3(.52f,.02f,0),new Vector3(.2f,.48f,.2f),cloth);
        Part(visual,PrimitiveType.Sphere,"Mage hood",new Vector3(0,.73f,0),new Vector3(.52f,.58f,.48f),darkStone);
        Part(visual,PrimitiveType.Sphere,"Face shadow",new Vector3(0,.7f,.25f),new Vector3(.3f,.28f,.12f),metal);
        Part(visual,PrimitiveType.Sphere,"Left eye glow",new Vector3(-.1f,.74f,.355f),new Vector3(.055f,.045f,.025f),cyanGlow);
        Part(visual,PrimitiveType.Sphere,"Right eye glow",new Vector3(.1f,.74f,.355f),new Vector3(.055f,.045f,.025f),cyanGlow);
        // Back-mounted rune and a short arcane staff.
        Part(visual,PrimitiveType.Cube,"Back rune",new Vector3(0,.2f,-.3f),new Vector3(.13f,.8f,.08f),blueGlow);
        Part(visual,PrimitiveType.Cylinder,"Staff",new Vector3(.72f,-.02f,.08f),new Vector3(.055f,.95f,.055f),wood);
        Part(visual,PrimitiveType.Sphere,"Staff crystal",new Vector3(.72f,.55f,.08f),new Vector3(.22f,.36f,.22f),cyanGlow);
        return player;
    }

    private static void CreateTrainingDummy(Vector3 p)
    {
        GameObject root=GameObject.CreatePrimitive(PrimitiveType.Capsule);
        root.name="Training Dummy";
        root.transform.position=p+Vector3.up*1f;
        root.transform.localScale=new Vector3(.85f,1f,.85f);
        root.GetComponent<Renderer>().sharedMaterial=dummyWood;
        Rigidbody rb=root.AddComponent<Rigidbody>(); rb.mass=8f; rb.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
        root.AddComponent<TrainingDummy>();
        Transform model=new GameObject("Dummy | reinforced wooden target").transform; model.SetParent(root.transform,false);
        Part(model,PrimitiveType.Cylinder,"Target post",new Vector3(0,.25f,0),new Vector3(.13f,.95f,.13f),wood);
        Part(model,PrimitiveType.Cube,"Crossbar",new Vector3(0,.25f,0),new Vector3(1.15f,.13f,.16f),wood);
        Part(model,PrimitiveType.Cube,"Left arm brace",new Vector3(-.42f,.25f,0),new Vector3(.16f,.42f,.2f),trim);
        Part(model,PrimitiveType.Cube,"Right arm brace",new Vector3(.42f,.25f,0),new Vector3(.16f,.42f,.2f),trim);
        Part(model,PrimitiveType.Sphere,"Head target",new Vector3(0,.88f,0),new Vector3(.48f,.48f,.35f),dummyWood);
        Part(model,PrimitiveType.Cylinder,"Chest target rim",new Vector3(0,.25f,.105f),new Vector3(.42f,.07f,.42f),metal);
        Part(model,PrimitiveType.Sphere,"Chest target core",new Vector3(0,.25f,.17f),new Vector3(.23f,.23f,.12f),orangeGlow);
        Part(model,PrimitiveType.Cube,"Target base",new Vector3(0,-.8f,0),new Vector3(1.15f,.18f,1.15f),darkStone);
        for(int i=0;i<4;i++)
        {
            float a=i*Mathf.PI*.5f;
            Part(model,PrimitiveType.Cube,"Target bolts",new Vector3(Mathf.Cos(a)*.32f,.25f,.16f+Mathf.Sin(a)*.08f),new Vector3(.08f,.08f,.08f),trim);
        }
    }

    private static void CreateCamera(Transform player)
    {
        GameObject cameraObject=new GameObject("Main Camera"); cameraObject.tag="MainCamera";
        Camera camera=cameraObject.AddComponent<Camera>(); camera.fieldOfView=65f; camera.nearClipPlane=.08f; camera.farClipPlane=180f;
        cameraObject.AddComponent<AudioListener>();
        OrbitCamera orbit=cameraObject.AddComponent<OrbitCamera>(); orbit.SetTarget(player);
        cameraObject.transform.position=new Vector3(0,4,-10);
    }

    private static void CreateLighting()
    {
        GameObject sun=new GameObject("Directional Light | cold dusk");
        Light light=sun.AddComponent<Light>(); light.type=LightType.Directional; light.intensity=1.15f; light.color=new Color(.72f,.82f,1f);
        sun.transform.rotation=Quaternion.Euler(38f,-32f,0);
        GameObject fill=new GameObject("Blue arena fill"); Light fillLight=fill.AddComponent<Light>();
        fillLight.type=LightType.Directional; fillLight.intensity=.32f; fillLight.color=new Color(.2f,.42f,1f);
        fill.transform.rotation=Quaternion.Euler(18f,145f,0);
    }

    private static Material Mat(Color color,float emission=0f)
    {
        Shader shader=Shader.Find("Universal Render Pipeline/Lit");
        if(shader==null) shader=Shader.Find("Standard");
        Material m=new Material(shader); m.color=color;
        if(emission>0f)
        {
            m.EnableKeyword("_EMISSION");
            if(m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor",color*emission);
        }
        return m;
    }

    private static GameObject Primitive(PrimitiveType type,string name,Vector3 position,Vector3 scale,Material material)
    {
        GameObject o=GameObject.CreatePrimitive(type); o.name=name; o.transform.position=position; o.transform.localScale=scale;
        o.GetComponent<Renderer>().sharedMaterial=material; return o;
    }
    private static GameObject Cube(string name,Vector3 p,Vector3 size,Material m)=>Primitive(PrimitiveType.Cube,name,p,size,m);
    private static GameObject Cylinder(string name,Vector3 p,float radius,float height,Material m)=>Primitive(PrimitiveType.Cylinder,name,p,new Vector3(radius*2f,height,radius*2f),m);
    private static void ChildCube(Transform parent,string name,Vector3 p,Vector3 size,Material m)
    {
        GameObject o=Cube(name,parent.TransformPoint(p),size,m); o.transform.SetParent(parent,true);
    }
    private static void Part(Transform parent,PrimitiveType type,string name,Vector3 p,Vector3 scale,Material m)
    {
        GameObject o=GameObject.CreatePrimitive(type); o.name=name; o.transform.SetParent(parent,false); o.transform.localPosition=p;
        o.transform.localScale=scale; o.GetComponent<Renderer>().sharedMaterial=m;
        Collider c=o.GetComponent<Collider>(); if(c!=null) Object.DestroyImmediate(c);
    }
}
#endif
