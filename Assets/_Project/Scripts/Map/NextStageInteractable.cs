using IllusionGame.Player;
using Unity.Netcode;
using UnityEngine;

namespace IllusionGame.Map
{
    public sealed class NextStageInteractable : MonoBehaviour, IInteractable
    {
        private MapTransitionNetworkState state;
        private MapId mapId;
        private bool available = true;
        public string InteractionPrompt => !available ? "Final stage - use End Game" :
            NetworkManager.Singleton == null || !NetworkManager.Singleton.IsHost ? "Host only" :
            state != null && state.CurrentStageState.Value == StageState.Completed ? "Open next stage" : "Available after reveal";
        public void Bind(MapTransitionNetworkState value, MapId id) { state = value; mapId = id; }
        public void SetAvailable(bool value) => available = value;
        public void Interact(GameObjectInteractor interactor)
        {
            if (available && NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost && state != null && !state.IsFinalSequence(state.CurrentMapSequence.Value) && state.CurrentStageState.Value == StageState.Completed) state.RequestNextStage(mapId);
        }
    }
}
