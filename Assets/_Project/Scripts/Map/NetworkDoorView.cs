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
        private bool closingAnimationInProgress;
        public bool IsFullyClosed => doorPanel != null && Vector3.Distance(doorPanel.localPosition, closedLocalPosition) < .01f;
        public bool IsVisuallyClosed => IsFullyClosed;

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
            if (open)
            {
                closingAnimationInProgress = false;
            }
            else if (!IsFullyClosed && !closingAnimationInProgress)
            {
                closingAnimationInProgress = true;
                Debug.Log($"[DOORCLOSE] Started source={sourceMapId} distance={Vector3.Distance(doorPanel.localPosition, closedLocalPosition):F3}.");
            }
            doorPanel.localPosition = Vector3.MoveTowards(doorPanel.localPosition, open ? openLocalPosition : closedLocalPosition, moveSpeed * Time.deltaTime);
            if (closingAnimationInProgress && IsFullyClosed)
            {
                closingAnimationInProgress = false;
                Debug.Log($"[DOORCLOSE] Fully closed source={sourceMapId}.");
            }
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

        public GameObject CreateClosedSeal(Transform parent)
        {
            var seal = Instantiate(gameObject, transform.position, transform.rotation, parent);
            seal.name = "Closed Rear Connection Seal";
            var clonedDoor = seal.GetComponent<NetworkDoorView>();
            if (clonedDoor != null && clonedDoor.doorPanel != null)
                clonedDoor.doorPanel.localPosition = clonedDoor.closedLocalPosition;

            foreach (var interactable in seal.GetComponentsInChildren<NextStageInteractable>(true))
                Destroy(interactable.gameObject);
            foreach (var behaviour in seal.GetComponentsInChildren<MonoBehaviour>(true))
            {
                behaviour.enabled = false;
                Destroy(behaviour);
            }

            seal.SetActive(true);
            return seal;
        }
    }
}
