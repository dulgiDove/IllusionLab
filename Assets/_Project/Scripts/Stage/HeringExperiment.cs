using UnityEngine;

namespace IllusionGame.Map
{
    public sealed class HeringExperiment : MonoBehaviour
    {
        [SerializeField] private GameObject radialLines;
        [SerializeField] private Transform centerLineLeft;
        [SerializeField] private Transform centerLineRight;

        private MapTransitionNetworkState maps;

        public GameObject RadialLines => radialLines;
        public Transform CenterLineLeft => centerLineLeft;
        public Transform CenterLineRight => centerLineRight;
        public static bool ShouldShowRadials(StageState state) => state != StageState.Reveal && state != StageState.Completed;

        private void Start()
        {
            maps = FindFirstObjectByType<MapTransitionNetworkState>();
            ApplyRevealState();
        }

        private void Update() => ApplyRevealState();

        private void ApplyRevealState()
        {
            if (maps == null || radialLines == null) return;
            radialLines.SetActive(ShouldShowRadials(maps.CurrentStageState.Value));
        }
    }
}
