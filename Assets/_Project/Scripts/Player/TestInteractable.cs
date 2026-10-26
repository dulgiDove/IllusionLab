using UnityEngine;

namespace IllusionGame.Player
{
    public sealed class TestInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private Color idleColor = new(0.12f, 0.55f, 0.9f);
        [SerializeField] private Color activeColor = new(0.2f, 0.9f, 0.35f);
        private bool active;

        public string InteractionPrompt => active ? "Reset test object" : "Activate test object";

        private void Awake()
        {
            if (targetRenderer == null)
                targetRenderer = GetComponentInChildren<Renderer>();
            UpdateVisual();
        }

        public void Interact(GameObjectInteractor interactor)
        {
            active = !active;
            UpdateVisual();
            Debug.Log($"Milestone 1 interaction test: {(active ? "activated" : "reset")}.");
        }

        private void UpdateVisual()
        {
            if (targetRenderer != null)
                targetRenderer.material.color = active ? activeColor : idleColor;
        }
    }
}
