using UnityEngine;

namespace IllusionGame.Map
{
    public sealed class NetworkDoorView : MonoBehaviour
    {
        [SerializeField] private Transform doorPanel;
        [SerializeField] private Renderer indicatorRenderer;
        [SerializeField] private MapId sourceMapId;
        [SerializeField] private Vector3 closedLocalPosition;
        [SerializeField] private Vector3 openLocalPosition = new(0f, 6f, 0f);
        [SerializeField] private float moveSpeed = 4f;
        private MapTransitionNetworkState state;
        private Material indicatorMaterial;

        public void Bind(MapTransitionNetworkState value, MapId source)
        {
            state = value;
            sourceMapId = source;
            if (doorPanel != null) closedLocalPosition = doorPanel.localPosition;
            if (indicatorRenderer != null) indicatorMaterial = indicatorRenderer.material;
            ApplyImmediate();
        }

        private void Start()
        {
            if (state == null) state = FindFirstObjectByType<MapTransitionNetworkState>();
            if (indicatorRenderer != null && indicatorMaterial == null) indicatorMaterial = indicatorRenderer.material;
            ApplyImmediate();
        }

        private void Update()
        {
            if (state == null || doorPanel == null) return;
            var isActiveDoor = state.ActiveDoorSourceMapId.Value == (int)sourceMapId;
            var open = isActiveDoor && state.DoorState.Value == NetworkDoorState.Open;
            doorPanel.localPosition = Vector3.MoveTowards(doorPanel.localPosition, open ? openLocalPosition : closedLocalPosition, moveSpeed * Time.deltaTime);
            if (indicatorMaterial != null)
                indicatorMaterial.color = open ? Color.green : Color.red;
        }

        private void ApplyImmediate()
        {
            if (state == null || doorPanel == null) return;
            var open = state.ActiveDoorSourceMapId.Value == (int)sourceMapId && state.DoorState.Value == NetworkDoorState.Open;
            doorPanel.localPosition = open ? openLocalPosition : closedLocalPosition;
            if (indicatorMaterial != null) indicatorMaterial.color = open ? Color.green : Color.red;
        }
    }
}
