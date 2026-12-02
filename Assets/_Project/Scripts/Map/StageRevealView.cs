using UnityEngine;

namespace IllusionGame.Map
{
    public sealed class StageRevealView : MonoBehaviour
    {
        [SerializeField] private GameObject[] contextObjects;
        [SerializeField] private Transform movableObject;
        [SerializeField] private Transform revealPose;
        private MapTransitionNetworkState state;
        private StagePresentationController presentation;
        private Vector3 originalPosition;
        private Quaternion originalRotation;

        public void Bind(MapTransitionNetworkState value)
        {
            state = value;
            presentation = FindFirstObjectByType<StagePresentationController>();
            if (movableObject != null) { originalPosition = movableObject.localPosition; originalRotation = movableObject.localRotation; }
        }

        private void Update()
        {
            if (state == null) return;
            if (presentation == null) presentation = FindFirstObjectByType<StagePresentationController>();
            var stageState = state.CurrentStageState.Value;
            var reveal = presentation != null
                ? presentation.ShouldShowRevealVisuals(stageState)
                : stageState == StageState.Reveal || stageState == StageState.Completed;
            foreach (var item in contextObjects) if (item != null) item.SetActive(!reveal);
            if (movableObject != null && revealPose != null)
            {
                movableObject.localPosition = reveal ? revealPose.localPosition : originalPosition;
                movableObject.localRotation = reveal ? revealPose.localRotation : originalRotation;
            }
        }
    }
}
