using Unity.Netcode;
using UnityEngine;

namespace ArcaneRush
{
    public sealed class PlayerAppearance : MonoBehaviour
    {
        public const string CharacterPreferenceKey = "arcaneRush.characterIndex";
        public const string NicknamePreferenceKey = "arcaneRush.nickname";

        private TextMesh nameplate;
        private Camera billboardCamera;

        private void Start()
        {
            // Network players receive their appearance through NetworkVariables.
            if (GetComponent<NetworkObject>() != null) return;

            Apply(
                PlayerPrefs.GetInt(CharacterPreferenceKey, 0),
                PlayerPrefs.GetString(NicknamePreferenceKey, "Player"));
            PlaceOnGround();
        }

        public void Apply(int characterIndex, string nickname)
        {
            characterIndex = 0;
            const string resourcePath = "Characters/OnlyCharacter";
            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null)
            {
                Debug.LogError("ARCANE RUSH: character prefab is missing from Resources: " + resourcePath);
                return;
            }

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child.name.StartsWith("Character Visual |"))
                    Destroy(child.gameObject);
            }

            GameObject visual = Instantiate(prefab, transform, false);
            visual.name = "Character Visual | Elemental Warrior";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            EnsureImportedMaterialColors(visual);
            NormalizeVisual(visual, 1.8f);

            Animation animation = visual.GetComponentInChildren<Animation>(true);
            if (animation == null)
            {
                animation = visual.AddComponent<Animation>();
                Debug.LogWarning("ARCANE RUSH: imported elemental warrior has no Legacy Animation component; verify glTFast animation import settings.");
            }
            else
            {
                animation.playAutomatically = false;
                animation.wrapMode = WrapMode.Loop;
                int importedClips = 0;
                foreach (AnimationState state in animation)
                {
                    if (state == null) continue;
                    state.wrapMode = state.name == "Cast" ? WrapMode.Once : WrapMode.Loop;
                    importedClips++;
                }
                Debug.Log("ARCANE RUSH: elemental warrior animation clips available=" + importedClips +
                    ", Idle=" + (animation.GetClip("Idle") != null) +
                    ", Run=" + (animation.GetClip("Run") != null) +
                    ", Cast=" + (animation.GetClip("Cast") != null) + ".");
            }
            ThirdPersonMotor motor = GetComponent<ThirdPersonMotor>();
            if (motor != null) motor.ConfigureAnimation(animation);

            EnsureNameplate();
            nameplate.text = SanitizeNickname(nickname);
        }

        public static void EnsureImportedMaterialColors(GameObject visual, bool forceVertexColorShader = false)
        {
            if (visual == null) return;

            // This shader explicitly multiplies the glTF base texture/factor by mesh vertex
            // colors. Replacing glTFast materials with URP/Lit alone drops that vertex data.
            Shader importedShader = Resources.Load<Shader>("Shaders/GLTFVertexColorLit");
            if (importedShader == null) importedShader = Shader.Find("ArcaneRush/GLTF Vertex Color Lit");
            if (importedShader == null) importedShader = Shader.Find("Universal Render Pipeline/Lit");
            if (importedShader == null) importedShader = Shader.Find("Standard");
            if (importedShader == null)
            {
                Debug.LogWarning("ARCANE RUSH: no compatible shader was found for imported materials.");
                return;
            }
            if (forceVertexColorShader && importedShader.name != "ArcaneRush/GLTF Vertex Color Lit")
                throw new System.InvalidOperationException("The map requires the dedicated GLTF vertex-color shader, but it was not loaded.");

            int converted = 0;
            int textured = 0;
            int vertexColorMeshes = 0;
            foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                Mesh mesh = GetRendererMesh(renderer);
                if (HasVertexColors(mesh)) vertexColorMeshes++;
            }

            foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null) continue;
                Material[] materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material source = materials[i];
                    if (source == null) continue;
                    string shaderName = source.shader != null ? source.shader.name : string.Empty;
                    bool unsupported = source.shader == null || !source.shader.isSupported;
                    // Keep character glTFast PBR materials intact. The Breeze Island map is
                    // different: its 943 imported meshes carry COLOR_0 vertex-color streams,
                    // so force the dedicated shader that actually multiplies those colors.
                    if (!forceVertexColorShader && !unsupported) continue;
                    if (source.shader == importedShader) continue;

                    string sourceBaseTextureProperty = null;
                    string[] textureProperties = source.GetTexturePropertyNames();
                    string[] preferredBaseProperties =
                    {
                        "_MainTex", "_BaseMap", "_BaseColorTexture", "_BaseColorMap",
                        "_BaseColorTextureTransform"
                    };

                    // A declared property is not necessarily populated. Only select a texture
                    // property after confirming that it actually contains a texture.
                    foreach (string preferred in preferredBaseProperties)
                    {
                        if (!source.HasProperty(preferred)) continue;
                        if (source.GetTexture(preferred) == null) continue;
                        sourceBaseTextureProperty = preferred;
                        break;
                    }
                    if (sourceBaseTextureProperty == null)
                    {
                        foreach (string property in textureProperties)
                        {
                            if (!source.HasProperty(property)) continue;
                            if (source.GetTexture(property) == null) continue;
                            sourceBaseTextureProperty = property;
                            break;
                        }
                    }

                    Texture baseMap = sourceBaseTextureProperty != null
                        ? source.GetTexture(sourceBaseTextureProperty)
                        : source.mainTexture;
                    Color baseColor = Color.white;
                    string[] colorProperties =
                    {
                        "_BaseColorFactor", "_ColorFactor", "_BaseColor", "_Color"
                    };
                    foreach (string property in colorProperties)
                    {
                        if (!source.HasProperty(property)) continue;
                        baseColor = source.GetColor(property);
                        break;
                    }

                    Material compatible = new Material(importedShader);
                    compatible.name = source.name + " | ARCANE vertex-color material";
                    if (compatible.HasProperty("_BaseColor"))
                        compatible.SetColor("_BaseColor", baseColor);
                    if (compatible.HasProperty("_Color"))
                        compatible.SetColor("_Color", baseColor);
                    if (baseMap != null)
                    {
                        if (compatible.HasProperty("_BaseMap")) compatible.SetTexture("_BaseMap", baseMap);
                        if (compatible.HasProperty("_MainTex")) compatible.SetTexture("_MainTex", baseMap);
                        compatible.mainTexture = baseMap;
                        if (sourceBaseTextureProperty != null)
                        {
                            Vector2 tiling = source.GetTextureScale(sourceBaseTextureProperty);
                            Vector2 offset = source.GetTextureOffset(sourceBaseTextureProperty);
                            if (compatible.HasProperty("_BaseMap"))
                            {
                                compatible.SetTextureScale("_BaseMap", tiling);
                                compatible.SetTextureOffset("_BaseMap", offset);
                            }
                        }
                        textured++;
                    }

                    materials[i] = compatible;
                    changed = true;
                    converted++;
                }
                if (changed) renderer.sharedMaterials = materials;

                // Many character GLBs use skinned meshes without vertex-color streams.
                // A missing COLOR stream must contribute white, not black/gray.
                Mesh rendererMesh = GetRendererMesh(renderer);
                float useVertexColor = HasVertexColors(rendererMesh) ? 1f : 0f;
                MaterialPropertyBlock block = new MaterialPropertyBlock();
                for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
                {
                    Material material = materials[materialIndex];
                    if (material == null || !material.HasProperty("_UseVertexColor")) continue;
                    renderer.GetPropertyBlock(block, materialIndex);
                    block.SetFloat("_UseVertexColor", useVertexColor);
                    renderer.SetPropertyBlock(block, materialIndex);
                }
            }

            Debug.Log("ARCANE RUSH: restored imported GLB material pipeline. Converted materials=" +
                converted + ", textured materials=" + textured +
                ", meshes with vertex colors=" + vertexColorMeshes + ".");
        }

        private static Mesh GetRendererMesh(Renderer renderer)
        {
            if (renderer == null) return null;
            SkinnedMeshRenderer skinned = renderer as SkinnedMeshRenderer;
            if (skinned != null) return skinned.sharedMesh;
            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            return filter != null ? filter.sharedMesh : null;
        }

        private static bool HasVertexColors(Mesh mesh)
        {
            if (mesh == null || mesh.vertexCount == 0) return false;
            return mesh.colors32 != null && mesh.colors32.Length == mesh.vertexCount;
        }

        public void PlaceOnGround()
        {
            CharacterController controller = GetComponent<CharacterController>();
            bool restoreController = controller != null && controller.enabled;
            if (restoreController) controller.enabled = false;

            Physics.SyncTransforms();
            Vector3 origin = transform.position + Vector3.up * 100f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 300f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                transform.position = new Vector3(transform.position.x, hit.point.y + .06f, transform.position.z);
            }

            if (restoreController) controller.enabled = true;
        }

        public static string SanitizeNickname(string value)
        {
            string safe = string.IsNullOrWhiteSpace(value) ? "Player" : value.Trim();
            if (safe.Length > 16) safe = safe.Substring(0, 16);
            return safe;
        }

        public static void NormalizeVisual(GameObject visual, float targetHeight)
        {
            if (visual == null) return;
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                if (renderers[i] != null) bounds.Encapsulate(renderers[i].bounds);

            float scale = targetHeight / Mathf.Max(bounds.size.y, .01f);
            visual.transform.localScale *= scale;

            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                if (renderers[i] != null) bounds.Encapsulate(renderers[i].bounds);
            float baseY = visual.transform.parent != null ? visual.transform.parent.position.y : 0f;
            visual.transform.position += Vector3.up * (baseY - bounds.min.y);
        }

        private void EnsureNameplate()
        {
            if (nameplate != null) return;
            GameObject label = new GameObject("Player nameplate");
            label.transform.SetParent(transform, false);
            label.transform.localPosition = new Vector3(0f, 2.25f, 0f);
            nameplate = label.AddComponent<TextMesh>();
            nameplate.anchor = TextAnchor.MiddleCenter;
            nameplate.alignment = TextAlignment.Center;
            nameplate.characterSize = .06f;
            nameplate.fontSize = 32;
            nameplate.color = Color.white;
            nameplate.text = "Player";
        }

        private void LateUpdate()
        {
            if (nameplate == null) return;
            if (billboardCamera == null) billboardCamera = Camera.main;
            if (billboardCamera != null)
                nameplate.transform.rotation = Quaternion.LookRotation(
                    nameplate.transform.position - billboardCamera.transform.position);
        }
    }
}
