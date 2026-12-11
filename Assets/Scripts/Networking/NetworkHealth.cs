using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace ArcaneRush
{
    [RequireComponent(typeof(NetworkObject))]
    public sealed class NetworkHealth : NetworkBehaviour
    {
        public readonly NetworkVariable<float> Health = new NetworkVariable<float>(
            100f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private float lastDamage;
        private float damagePopupTimer;

        public void ApplyServerDamage(float amount)
        {
            if (!IsServer || amount <= 0f || Health.Value <= 0f) return;
            float applied = Mathf.Min(amount, Health.Value);
            Health.Value = Mathf.Max(0f, Health.Value - applied);
            DamagePopupClientRpc(applied);
            if (Health.Value <= 0f) StartCoroutine(RespawnAfterDelay());
        }

        [ClientRpc]
        private void DamagePopupClientRpc(float amount)
        {
            lastDamage = amount;
            damagePopupTimer = 1.15f;
        }

        private IEnumerator RespawnAfterDelay()
        {
            yield return new WaitForSeconds(2f);
            Health.Value = 100f;
            RespawnOwnerClientRpc();
        }

        [ClientRpc]
        private void RespawnOwnerClientRpc()
        {
            if (!IsOwner) return;
            CharacterController controller = GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            transform.position = OwnerClientId == NetworkManager.ServerClientId
                ? new Vector3(0f, 2f, -5f)
                : new Vector3(((int)(OwnerClientId % 3) - 1) * 4f, 2f, 5f + ((int)(OwnerClientId / 3)) * 3f);
            if (controller != null) controller.enabled = true;
        }

        private void Update()
        {
            if (damagePopupTimer > 0f) damagePopupTimer -= Time.deltaTime;
        }

        private void OnGUI()
        {
            if (!IsSpawned) return;
            Camera camera = Camera.main;
            if (camera == null) return;

            Vector3 screen = camera.WorldToScreenPoint(transform.position + Vector3.up * 2.35f);
            if (screen.z > 0f)
            {
                float x = screen.x - 48f;
                float y = Screen.height - screen.y;
                Rect background = new Rect(x, y, 96f, 9f);
                GUI.color = new Color(.035f, .045f, .06f, .92f);
                GUI.DrawTexture(background, Texture2D.whiteTexture);
                GUI.color = Health.Value > 50f ? new Color(.18f, .82f, .42f) :
                    Health.Value > 25f ? new Color(1f, .68f, .16f) : new Color(.95f, .2f, .18f);
                GUI.DrawTexture(new Rect(x + 1f, y + 1f, 94f * Mathf.Clamp01(Health.Value / 100f), 7f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(x - 5f, y - 21f, 106f, 19f), Mathf.CeilToInt(Health.Value) + " / 100", SmallLabel());

                if (damagePopupTimer > 0f)
                {
                    float rise = (1.15f - damagePopupTimer) * 24f;
                    GUIStyle damageStyle = new GUIStyle(GUI.skin.label);
                    damageStyle.alignment = TextAnchor.MiddleCenter;
                    damageStyle.fontSize = 19;
                    damageStyle.fontStyle = FontStyle.Bold;
                    damageStyle.normal.textColor = new Color(1f, .28f, .2f, Mathf.Clamp01(damagePopupTimer));
                    GUI.Label(new Rect(x - 8f, y - 48f - rise, 112f, 26f), "-" + Mathf.CeilToInt(lastDamage), damageStyle);
                }
            }

            if (IsOwner)
            {
                GUI.color = Color.white;
                GUI.Label(new Rect(24f, 24f, 250f, 28f), "HEALTH  " + Mathf.CeilToInt(Health.Value) + " / 100", SmallLabel());
                GUI.color = new Color(.035f, .045f, .06f, .92f);
                GUI.DrawTexture(new Rect(24f, 52f, 230f, 13f), Texture2D.whiteTexture);
                GUI.color = new Color(.2f, .82f, .43f);
                GUI.DrawTexture(new Rect(26f, 54f, 226f * Mathf.Clamp01(Health.Value / 100f), 9f), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
        }

        private static GUIStyle SmallLabel()
        {
            GUIStyle style = new GUIStyle(GUI.skin.label);
            style.alignment = TextAnchor.MiddleCenter;
            style.fontSize = 12;
            style.fontStyle = FontStyle.Bold;
            style.normal.textColor = Color.white;
            return style;
        }
    }
}