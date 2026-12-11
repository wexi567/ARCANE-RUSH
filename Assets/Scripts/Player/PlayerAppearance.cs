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
            characterIndex = Mathf.Clamp(characterIndex, 0, 1);
            string resourcePath = characterIndex == 1
                ? "Characters/AlternativeCharacter"
                : "Characters/MainCharacter";
            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null)
            {
                Debug.LogError("ARCANE RUSH: character prefab is missing from Resources: " + resourcePath);
                return;
            }

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child.name == "Imported animated wizard" ||
                    child.name.StartsWith("Character Visual |"))
                    Destroy(child.gameObject);
            }

            GameObject visual = Instantiate(prefab, transform, false);
            visual.name = characterIndex == 1
                ? "Character Visual | Alternative"
                : "Character Visual | Main";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            NormalizeVisual(visual, 1.8f);

            Animation animation = visual.GetComponentInChildren<Animation>(true);
            if (animation == null) animation = visual.AddComponent<Animation>();
            ThirdPersonMotor motor = GetComponent<ThirdPersonMotor>();
            if (motor != null) motor.ConfigureAnimation(animation);

            EnsureNameplate();
            nameplate.text = SanitizeNickname(nickname);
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
