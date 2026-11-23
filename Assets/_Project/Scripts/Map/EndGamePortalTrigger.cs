using IllusionGame.Networking;
using UnityEngine;

namespace IllusionGame.Map
{
    public sealed class EndGamePortalTrigger : MonoBehaviour
    {
        [SerializeField] private GameObject portalVisual;
        private MapTransitionNetworkState state;
        private MapId mapId;
        public void Bind(MapTransitionNetworkState value, MapId id) { state = value; mapId = id; Apply(); }
        private void Update() => Apply();
        private void Apply()
        {
            if (portalVisual != null) portalVisual.SetActive(state != null && state.EndGameExitOpen.Value && state.Phase.Value == GamePhase.Playing);
        }
        private void OnTriggerEnter(Collider other)
        {
            var player = other.GetComponentInParent<NetworkLobbyPlayer>();
            if (player != null && player.IsSpawned) state?.ServerTryEnterEndGame(mapId, player.OwnerClientId);
        }
    }
}
