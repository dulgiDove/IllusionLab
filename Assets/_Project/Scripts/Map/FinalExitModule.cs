using UnityEngine;

namespace IllusionGame.Map
{
    public sealed class FinalExitModule : MonoBehaviour
    {
        [SerializeField] private EndGameInteractable endGameButton;
        [SerializeField] private EndGamePortalTrigger endGameTrigger;
        [SerializeField] private bool deactivateTriggerUntilOpen;
        private MapTransitionNetworkState state;

        public void Bind(MapTransitionNetworkState state, MapId finalMapId)
        {
            this.state = state;
            endGameButton?.Bind(state, finalMapId);
            endGameTrigger?.Bind(state, finalMapId);
            ApplyTriggerAvailability();
        }

        private void Update() => ApplyTriggerAvailability();

        private void ApplyTriggerAvailability()
        {
            if (!deactivateTriggerUntilOpen || endGameTrigger == null) return;
            var open = state != null && state.EndGameExitOpen.Value && state.Phase.Value == GamePhase.Playing;
            endGameTrigger.gameObject.SetActive(open);
        }
    }
}
