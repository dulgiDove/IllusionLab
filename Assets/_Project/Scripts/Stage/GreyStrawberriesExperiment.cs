using UnityEngine;

namespace IllusionGame.Map
{
    public sealed class GreyStrawberriesExperiment : MonoBehaviour
    {
        [SerializeField] private GameObject standbyScreen;
        [SerializeField] private GameObject imageScreen;
        [SerializeField] private Renderer displayRenderer;
        [SerializeField] private Material questionMaterial;
        [SerializeField] private Material revealMaterial;
        [SerializeField] private GameObject comparisonPanel;
        private MapTransitionNetworkState maps;
        private StageState? appliedState;

        private void Awake()
        {
            if (displayRenderer == null && imageScreen != null)
                displayRenderer = imageScreen.GetComponent<Renderer>();

            if (comparisonPanel != null)
                comparisonPanel.SetActive(false);

            ApplyState(StageState.Entering);
        }

        private void Start() => maps = FindFirstObjectByType<MapTransitionNetworkState>();

        private void Update()
        {
            var state = maps == null ? StageState.Entering : maps.CurrentStageState.Value;
            ApplyState(state);
        }

        private void ApplyState(StageState state)
        {
            if (appliedState == state)
                return;

            appliedState = state;
            var entering = state == StageState.Entering;
            var showReveal = state == StageState.Reveal || state == StageState.Completed;

            if (standbyScreen != null) standbyScreen.SetActive(entering);
            if (imageScreen != null) imageScreen.SetActive(!entering);
            if (comparisonPanel != null) comparisonPanel.SetActive(false);

            var material = showReveal ? revealMaterial : questionMaterial;
            if (displayRenderer != null && material != null)
                displayRenderer.sharedMaterial = material;
        }
    }
}
