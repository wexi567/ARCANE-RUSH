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

        public void ApplyServerDamage(float amount)
        {
            if (!IsServer || amount <= 0f || Health.Value <= 0f) return;
            Health.Value = Mathf.Max(0f, Health.Value - amount);
            if (Health.Value <= 0f) StartCoroutine(RespawnAfterDelay());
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
                : new Vector3(0f, 2f, 5f);
            if (controller != null) controller.enabled = true;
        }

        private void OnGUI()
        {
            if (!IsOwner || !IsSpawned) return;
            GUI.Label(new Rect(24f, 24f, 220f, 30f), "HP  " + Mathf.CeilToInt(Health.Value) + " / 100");
        }
    }
}
