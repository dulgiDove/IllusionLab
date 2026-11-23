using IllusionGame.Networking;
using Unity.Netcode;
using UnityEngine;

namespace IllusionGame.Map
{
    public sealed class StageEntryLine : MonoBehaviour
    {
        private MapTransitionNetworkState state;
        private MapId mapId;

        private void Awake()
        {
            // The prefab marker is a thin floor strip. Give only its trigger collider enough
            // vertical coverage for CharacterController skin/contact offsets.
            var trigger = GetComponent<BoxCollider>();
            if (trigger == null || !trigger.isTrigger || trigger.size.y >= 30f) return;
            var size = trigger.size;
            size.y = 30f;
            trigger.size = size;
            var center = trigger.center;
            center.y = 15f;
            trigger.center = center;
        }

        public void Bind(MapTransitionNetworkState value, MapId id) { state = value; mapId = id; }

        private void OnTriggerEnter(Collider other) => TryRecordEntry(other);

        // CharacterController movement can miss OnTriggerEnter on a thin line during a physics step.
        // Staying inside the line is still the same trigger-owned entry path and is duplicate guarded.
        private void OnTriggerStay(Collider other) => TryRecordEntry(other);

        private void TryRecordEntry(Collider other)
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
            var player = other.GetComponentInParent<NetworkLobbyPlayer>();
            if (player != null) state?.ServerRecordEntry(mapId, player.OwnerClientId);
        }
    }
}
