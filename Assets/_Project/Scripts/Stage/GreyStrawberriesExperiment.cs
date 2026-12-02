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
        private StagePresentationController presentation;
        private StageState? appliedState;
        private bool? appliedReveal;

        private void Awake()
        {
            if (displayRenderer == null && imageScreen != null)
                displayRenderer = imageScreen.GetComponent<Renderer>();

            if (comparisonPanel != null)
                comparisonPanel.SetActive(false);

            ApplyState(StageState.Entering);
        }

        private void Start()
        {
            maps = FindFirstObjectByType<MapTransitionNetworkState>();
            presentation = FindFirstObjectByType<StagePresentationController>();
        }

        private void Update()
        {
            var state = maps == null ? StageState.Entering : maps.CurrentStageState.Value;
            var reveal = presentation != null
                ? presentation.ShouldShowRevealVisuals(state)
                : state == StageState.Reveal || state == StageState.Completed;
            ApplyState(state, reveal);
        }

        private void ApplyState(StageState state, bool timedReveal = false)
        {
            if (appliedState == state && appliedReveal == timedReveal)
                return;

            appliedState = state;
            appliedReveal = timedReveal;
            var entering = state == StageState.Entering;
            var showReveal = timedReveal || state == StageState.Completed;

            if (standbyScreen != null) standbyScreen.SetActive(entering);
            if (imageScreen != null) imageScreen.SetActive(!entering);
            if (comparisonPanel != null) comparisonPanel.SetActive(false);

            var material = showReveal ? revealMaterial : questionMaterial;
            if (displayRenderer != null && material != null)
                displayRenderer.sharedMaterial = material;
        }
    }
}
