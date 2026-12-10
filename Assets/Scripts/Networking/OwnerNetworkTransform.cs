using Unity.Netcode.Components;

namespace ArcaneRush
{
    // Player movement is predicted locally and replicated by the owning client.
    public sealed class OwnerNetworkTransform : NetworkTransform
    {
        protected override bool OnIsServerAuthoritative() => false;
    }
}
