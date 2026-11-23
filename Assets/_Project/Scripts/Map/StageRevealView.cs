using UnityEngine;

namespace IllusionGame.Map
{
    public sealed class StageRevealView : MonoBehaviour
    {
        [SerializeField] private GameObject[] contextObjects;
        [SerializeField] private Transform movableObject;
        [SerializeField] private Transform revealPose;
        private MapTransitionNetworkState state;
        private Vector3 originalPosition;
        private Quaternion originalRotation;

        public void Bind(MapTransitionNetworkState value)
        {
            state = value;
            if (movableObject != null) { originalPosition = movableObject.localPosition; originalRotation = movableObject.localRotation; }
        }

        private void Update()
        {
            if (state == null) return;
            var reveal = state.CurrentStageState.Value == StageState.Reveal || state.CurrentStageState.Value == StageState.Completed;
            foreach (var item in contextObjects) if (item != null) item.SetActive(!reveal);
            if (movableObject != null && revealPose != null)
            {
                movableObject.localPosition = reveal ? revealPose.localPosition : originalPosition;
                movableObject.localRotation = reveal ? revealPose.localRotation : originalRotation;
            }
        }
    }
}
