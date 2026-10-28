using UnityEngine;

namespace IllusionGame.Map
{
    public sealed class MapModule : MonoBehaviour
    {
        [SerializeField] private MapId mapId;
        [SerializeField] private Transform enterPoint;
        [SerializeField] private Transform entranceCorridor;
        [SerializeField] private Transform stageEntryLine;
        [SerializeField] private Transform forceMovePoint;
        [SerializeField] private Transform stageArea;
        [SerializeField] private Transform exitPoint;
        [SerializeField] private NetworkDoorView nextStageDoor;
        [SerializeField] private NextStageInteractable nextStageButton;

        public MapId MapId => mapId;
        public Transform EnterPoint => enterPoint;
        public Transform ExitPoint => exitPoint;
        public Transform ForceMovePoint => forceMovePoint;
        public bool HasReachedEntryLine(Vector3 worldPosition) => Vector3.Dot(worldPosition - stageEntryLine.position, stageEntryLine.forward) >= -1f;

        public void Bind(MapTransitionNetworkState state)
        {
            stageEntryLine.GetComponent<StageEntryLine>().Bind(state, mapId);
            nextStageDoor.Bind(state, mapId);
            nextStageButton.Bind(state, mapId);
        }
    }
}
