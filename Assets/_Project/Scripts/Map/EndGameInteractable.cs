using IllusionGame.Player;
using Unity.Netcode;
using UnityEngine;

namespace IllusionGame.Map
{
    public sealed class EndGameInteractable : MonoBehaviour, IInteractable
    {
        private MapTransitionNetworkState state;
        private MapId mapId;
        public string InteractionPrompt => NetworkManager.Singleton == null || !NetworkManager.Singleton.IsHost ? "Host only" :
            state != null && state.EndGameExitOpen.Value ? "EndGame exit is open" :
            state != null && state.CurrentStageState.Value == StageState.Completed ? "Open EndGame exit" : "Available after final reveal";
        public void Bind(MapTransitionNetworkState value, MapId id) { state = value; mapId = id; }
        public void Interact(GameObjectInteractor interactor)
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsHost) return;
            state?.RequestOpenEndGame(mapId);
        }
    }
}
