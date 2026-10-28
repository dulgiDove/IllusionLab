using IllusionGame.Player;
using Unity.Netcode;
using UnityEngine;

namespace IllusionGame.Map
{
    public sealed class NextStageInteractable : MonoBehaviour, IInteractable
    {
        private MapTransitionNetworkState state;
        private MapId mapId;
        public string InteractionPrompt => NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost ? "Open next stage" : "Host only";
        public void Bind(MapTransitionNetworkState value, MapId id) { state = value; mapId = id; }
        public void Interact(GameObjectInteractor interactor)
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost) state?.RequestNextStage(mapId);
        }
    }
}
