using UnityEngine;

namespace IllusionGame.Map
{
    public enum FinalExitPresentationType
    {
        Portal,
        WallButton
    }

    [System.Serializable]
    public sealed class StageQuestionData
    {
        public string stageId;
        public string stageName;
        [TextArea] public string question;
        public string firstLabel;
        public string equalLabel;
        public string secondLabel;
        [Range(2, 3)] public int choiceCount = 3;
        public StageInteractionType interactionType = StageInteractionType.Choice;
        public bool scored = true;
        public string testBanner;
        public string completeBanner;
        public string[] paletteLabels;
        public Color[] paletteColors;
        public float minimumNumericAnswer = -8f;
        public float maximumNumericAnswer = 8f;
        public float correctNumericAnswer;
        public float numericCorrectTolerance = 2f;
        public AnswerType correctAnswer = AnswerType.Equal;
        [Min(0)] public int correctPaletteIndex;
        [Min(1f)] public float questionTimeLimit = 20f;
        [TextArea] public string explanation;

        public string LabelFor(AnswerType answer) => answer == AnswerType.First ? firstLabel : answer == AnswerType.Equal ? equalLabel : secondLabel;

        public string PaletteLabel(int index) => paletteLabels != null && index >= 0 && index < paletteLabels.Length ? paletteLabels[index] : $"Color {index + 1}";
    }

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
        [SerializeField] private StageQuestionData questionData = new();
        [SerializeField] private StageRevealView revealView;
        [SerializeField] private GameObject nextStagePath;
        [SerializeField] private Transform finalExitAnchor;
        [SerializeField] private Transform revealCameraPoint;
        [SerializeField] private FinalExitPresentationType finalExitPresentation;

        public MapId MapId => mapId;
        public Transform EnterPoint => enterPoint;
        public Transform ExitPoint => exitPoint;
        public Transform ForceMovePoint => forceMovePoint;
        public StageQuestionData QuestionData => questionData;
        public NetworkDoorView NextStageDoor => nextStageDoor;
        public Transform FinalExitAnchor => finalExitAnchor;
        public Transform RevealCameraPoint => revealCameraPoint;
        public FinalExitPresentationType FinalExitPresentation => finalExitPresentation;
        public bool HasReachedEntryLine(Vector3 worldPosition) => Vector3.Dot(worldPosition - stageEntryLine.position, stageEntryLine.forward) >= -1f;

        public void Bind(MapTransitionNetworkState state)
        {
            stageEntryLine.GetComponent<StageEntryLine>().Bind(state, mapId);
            nextStageDoor.Bind(state, mapId);
            nextStageButton.Bind(state, mapId);
            revealView?.Bind(state);
            var isFinal = state.IsFinalSequence(state.CurrentMapSequence.Value);
            if (nextStagePath != null) nextStagePath.SetActive(true);
            nextStageButton?.SetAvailable(!isFinal);
        }
    }
}
