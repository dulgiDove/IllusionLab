using IllusionGame.Networking;
using Unity.Netcode;
using UnityEngine;

namespace IllusionGame.Map
{
    public sealed class StageEntryLine : MonoBehaviour
    {
        private MapTransitionNetworkState state;
        private MapId mapId;

        public void Bind(MapTransitionNetworkState value, MapId id) { state = value; mapId = id; }

        private void OnTriggerEnter(Collider other)
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
            var player = other.GetComponentInParent<NetworkLobbyPlayer>();
            if (player != null) state?.ServerRecordEntry(mapId, player.OwnerClientId);
        }
    }
}
