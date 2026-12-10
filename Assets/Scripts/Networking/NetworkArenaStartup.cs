using Unity.Netcode;
using UnityEngine;

namespace ArcaneRush
{
    public sealed class NetworkArenaStartup : MonoBehaviour
    {
        private void Start()
        {
            NetworkManager manager = NetworkManager.Singleton;
            if (manager == null || !manager.IsListening) return;

            GameObject offlinePlayer = GameObject.Find("Player | Quaternius Wizard");
            if (offlinePlayer != null) Destroy(offlinePlayer);
        }
    }
}
