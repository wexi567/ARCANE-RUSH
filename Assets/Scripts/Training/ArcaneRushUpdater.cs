using UnityEngine;

namespace ArcaneRush
{
    // Compatibility component for older generated scenes.
    // Updates are handled by the external ARCANE RUSH Launcher.
    public sealed class ArcaneRushUpdater : MonoBehaviour
    {
        private void Start() { Destroy(this); }
    }
}