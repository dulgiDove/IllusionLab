using UnityEngine;

namespace IllusionGame.Map
{
    public sealed class PoggendorffExperiment : MonoBehaviour, IDiscreteAdjustmentExperiment
    {
        public const int MinimumSnap = -3;
        public const int MaximumSnap = 3;
        public const float SnapSpacing = 0.55f;

        [SerializeField] private Transform leftAdjustableSegment;
        [SerializeField] private GameObject occluder;
        [SerializeField] private GameObject trueContinuation;
        private MapTransitionNetworkState maps;
        private StagePresentationController presentation;
        private Vector3 leftOrigin;
        private int localValue;
        private bool revealApplied;

        public int MinimumValue => MinimumSnap;
        public int MaximumValue => MaximumSnap;
        public int LocalValue => localValue;

        private void Awake()
        {
            if (leftAdjustableSegment == null) leftAdjustableSegment = transform.Find("Left Adjustable Segment");
            if (occluder == null) occluder = transform.Find("Occluder")?.gameObject;
            if (trueContinuation == null) trueContinuation = transform.Find("True Continuation")?.gameObject;
            if (leftAdjustableSegment != null) leftOrigin = leftAdjustableSegment.localPosition;
            if (trueContinuation != null) trueContinuation.SetActive(false);
        }

        private void Start()
        {
            maps = FindFirstObjectByType<MapTransitionNetworkState>();
            presentation = FindFirstObjectByType<StagePresentationController>();
        }

        private void Update()
        {
            if (maps == null) return;
            var state = maps.CurrentStageState.Value;
            var reveal = presentation != null
                ? presentation.ShouldShowRevealVisuals(state)
                : state == StageState.Reveal || state == StageState.Completed;
            if (reveal == revealApplied) return;
            revealApplied = reveal;
            if (occluder != null) occluder.SetActive(!reveal);
            if (trueContinuation != null) trueContinuation.SetActive(reveal);
            SetColor(leftAdjustableSegment, reveal ? new Color(1f, .25f, .12f) : Color.black);
        }

        public void SetLocalValue(int value)
        {
            localValue = Mathf.Clamp(value, MinimumSnap, MaximumSnap);
            if (leftAdjustableSegment != null)
                leftAdjustableSegment.localPosition = leftOrigin + Vector3.up * (localValue * SnapSpacing);
        }

        private static void SetColor(Transform target, Color color)
        {
            var renderer = target == null ? null : target.GetComponent<Renderer>();
            if (renderer == null) return;
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block); block.SetColor("_BaseColor", color); block.SetColor("_Color", color); renderer.SetPropertyBlock(block);
        }
    }
}
