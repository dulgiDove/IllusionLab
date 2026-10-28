using Unity.Netcode.Components;

namespace IllusionGame.Networking
{
    public sealed class OwnerNetworkTransform : NetworkTransform
    {
        protected override bool OnIsServerAuthoritative() => false;
    }
}
