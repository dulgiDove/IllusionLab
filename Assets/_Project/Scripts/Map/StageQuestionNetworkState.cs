using System;
using System.Linq;
using IllusionGame.Networking;
using IllusionGame.UI;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace IllusionGame.Map
{
    public struct StagePlayerSnapshot : INetworkSerializable, IEquatable<StagePlayerSnapshot>
    {
        public ulong ClientId;
        public int SessionOrder;
        public FixedString64Bytes Name;
        public int Score;
        public int StageGain;
        public int Answer;
        public float NumericAnswer;
        public bool Submitted;
        public bool HasAuthoritativeResult;
        public bool Correct;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ClientId); serializer.SerializeValue(ref SessionOrder);
            serializer.SerializeValue(ref Name); serializer.SerializeValue(ref Score);
            serializer.SerializeValue(ref StageGain); serializer.SerializeValue(ref Answer); serializer.SerializeValue(ref NumericAnswer); serializer.SerializeValue(ref Submitted);
            serializer.SerializeValue(ref HasAuthoritativeResult); serializer.SerializeValue(ref Correct);
        }

        public bool Equals(StagePlayerSnapshot other) => ClientId == other.ClientId && SessionOrder == other.SessionOrder && Name.Equals(other.Name) && Score == other.Score && StageGain == other.StageGain && Answer == other.Answer && NumericAnswer.Equals(other.NumericAnswer) && Submitted == other.Submitted && HasAuthoritativeResult == other.HasAuthoritativeResult && Correct == other.Correct;
    }

    public struct SessionStageResultSnapshot : INetworkSerializable, IEquatable<SessionStageResultSnapshot>
    {
        public int SessionOrder;
        public int MapSequence;
        public int MapId;
        public bool Submitted;
        public bool Correct;
        public int Answer;
        public float NumericAnswer;
        public StageResultType ResultType;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref SessionOrder); serializer.SerializeValue(ref MapSequence);
            serializer.SerializeValue(ref MapId); serializer.SerializeValue(ref Submitted); serializer.SerializeValue(ref Correct);
            serializer.SerializeValue(ref Answer); serializer.SerializeValue(ref NumericAnswer); serializer.SerializeValue(ref ResultType);
        }

        public bool Equals(SessionStageResultSnapshot other) => SessionOrder == other.SessionOrder && MapSequence == other.MapSequence && MapId == other.MapId && Submitted == other.Submitted && Correct == other.Correct && Answer == other.Answer && NumericAnswer.Equals(other.NumericAnswer) && ResultType == other.ResultType;
    }

    [RequireComponent(typeof(NetworkObject))]
    public sealed class StageQuestionNetworkState : NetworkBehaviour
    {
        public const double RevealDurationSeconds = 10d;
        public const int EbbinghausRightCenterMinimum = 40;
        public const int EbbinghausRightCenterMaximum = 60;
        public const int EbbinghausRightSurroundingMinimum = 20;
        public const int EbbinghausRightSurroundingMaximum = 30;
        public const int EbbinghausLeftSurroundingMinimum = 70;
        public const int EbbinghausLeftSurroundingMaximum = 80;
        public const int PoggendorffCorrectSnap = 0;
        public readonly NetworkVariable<double> QuestionDeadlineServerTime = new(0d);
        public readonly NetworkVariable<double> RevealDeadlineServerTime = new(0d);
        public readonly NetworkVariable<int> ActiveMapSequence = new(-1);
        public readonly NetworkVariable<int> CorrectAnswer = new(-1);
        public readonly NetworkVariable<StageInteractionType> InteractionType = new(StageInteractionType.Choice);
        public readonly NetworkVariable<int> EbbinghausRightCenterSize = new(0);
        public readonly NetworkVariable<int> EbbinghausRightSurroundingSize = new(0);
        public readonly NetworkVariable<int> EbbinghausLeftSurroundingSize = new(0);
        public readonly NetworkVariable<int> VerticalHorizontalTargetLength = new(0);
        public NetworkList<StagePlayerSnapshot> Players { get; private set; }
        public NetworkList<SessionStageResultSnapshot> StageResults { get; private set; }

        [Header("Local stage presentation")]
        [SerializeField] private AudioClip questionStartClip;
        [SerializeField] private AudioClip revealStartClip;
        [SerializeField] private AudioClip completedStartClip;

        private MapTransitionNetworkState mapState;
        private bool questionResolved;
        private bool revealResolved;

        private void Awake()
        {
            Players = new NetworkList<StagePlayerSnapshot>();
            StageResults = new NetworkList<SessionStageResultSnapshot>();
        }

        public override void OnNetworkSpawn()
        {
            mapState = GetComponent<MapTransitionNetworkState>();
            if (mapState == null) mapState = FindFirstObjectByType<MapTransitionNetworkState>();
            if (GetComponent<StageGameplayUI>() == null) gameObject.AddComponent<StageGameplayUI>();
            if (GetComponent<ResultsUI>() == null) gameObject.AddComponent<ResultsUI>();
            if (GetComponent<StagePresentationController>() == null)
                gameObject.AddComponent<StagePresentationController>().Initialize(questionStartClip, revealStartClip, completedStartClip);
        }

        private void Update()
        {
            if (!IsServer || mapState == null) return;
            var now = NetworkManager.ServerTime.Time;
            if (mapState.CurrentStageState.Value == StageState.Question && !questionResolved &&
                (now >= QuestionDeadlineServerTime.Value || AllConnectedPlayersSubmitted()))
                ServerFinishQuestion();
            else if (mapState.CurrentStageState.Value == StageState.Reveal && !revealResolved && now >= RevealDeadlineServerTime.Value)
            {
                revealResolved = true;
                mapState.ServerSetStageState(StageState.Completed);
                Debug.Log($"[M4] Reveal completed sequence={ActiveMapSequence.Value} serverNow={now:F3}.");
            }
        }

        public void ServerBeginQuestion(int mapSequence, MapId mapId)
        {
            if (!IsServer || mapState == null || mapSequence == ActiveMapSequence.Value) return;
            var data = FindStageData(mapId);
            if (data == null) { Debug.LogError($"[M4] Missing question data for {mapId}."); return; }
            ActiveMapSequence.Value = mapSequence;
            if (mapId == MapId.Ebbinghaus)
            {
                var reachableTargetCount = EbbinghausExperiment.ReachableValueCountInRange(
                    EbbinghausRightCenterMinimum, EbbinghausRightCenterMaximum);
                EbbinghausRightCenterSize.Value = EbbinghausExperiment.ReachableValueAtIndex(
                    EbbinghausRightCenterMinimum, EbbinghausRightCenterMaximum,
                    UnityEngine.Random.Range(0, reachableTargetCount));
                EbbinghausRightSurroundingSize.Value = UnityEngine.Random.Range(EbbinghausRightSurroundingMinimum, EbbinghausRightSurroundingMaximum + 1);
                EbbinghausLeftSurroundingSize.Value = UnityEngine.Random.Range(EbbinghausLeftSurroundingMinimum, EbbinghausLeftSurroundingMaximum + 1);
            }
            else
            {
                EbbinghausRightCenterSize.Value = 0;
                EbbinghausRightSurroundingSize.Value = 0;
                EbbinghausLeftSurroundingSize.Value = 0;
            }
            if (mapId == MapId.VerticalHorizontal)
            {
                var reachableTargetCount = VerticalHorizontalExperiment.ReachableValueCountInRange(
                    VerticalHorizontalExperiment.TargetMinimum, VerticalHorizontalExperiment.TargetMaximum);
                VerticalHorizontalTargetLength.Value = VerticalHorizontalExperiment.ReachableValueAtIndex(
                    VerticalHorizontalExperiment.TargetMinimum, VerticalHorizontalExperiment.TargetMaximum,
                    UnityEngine.Random.Range(0, reachableTargetCount));
            }
            else
            {
                VerticalHorizontalTargetLength.Value = 0;
            }
            CorrectAnswer.Value = data.interactionType == StageInteractionType.SizeAdjustment
                ? GetAuthoritativeSizeTarget(mapId)
                : data.interactionType == StageInteractionType.Palette
                ? data.correctPaletteIndex
                : (int)data.correctAnswer;
            InteractionType.Value = data.interactionType;
            QuestionDeadlineServerTime.Value = NetworkManager.ServerTime.Time + data.questionTimeLimit;
            RevealDeadlineServerTime.Value = 0d;
            questionResolved = false; revealResolved = false;
            foreach (var session in NetworkSessionManager.Instance.SessionPlayers.Values)
            {
                session.hasSubmittedAnswer = false; session.currentAnswer = -1; session.currentNumericAnswer = 0f;
                session.submittedMapSequence = mapSequence; session.stageScoreGain = 0;
            }
            RebuildSnapshots();
            Debug.Log($"[M4] Question started map={mapId} sequence={mapSequence} deadline={QuestionDeadlineServerTime.Value:F3} correct={CorrectAnswer.Value}.");
        }

        public void SubmitAnswer(AnswerType answer)
        {
            if (IsClient) SubmitAnswerRpc((int)answer, 0f, StageInteractionType.Choice);
        }

        public void SubmitPalette(int paletteIndex)
        {
            if (IsClient) SubmitAnswerRpc(paletteIndex, 0f, StageInteractionType.Palette);
        }

        public void SubmitAngle(float angle)
        {
            if (IsClient) SubmitAnswerRpc(-1, angle, StageInteractionType.AngleAdjustment);
        }

        public void SubmitSize(int size)
        {
            if (IsClient) SubmitAnswerRpc(-1, size, StageInteractionType.SizeAdjustment);
        }

        public static bool IsExactSizeMatch(int submittedSize, int targetSize) => submittedSize == targetSize;

        public int GetAuthoritativeSizeTarget(MapId mapId) => mapId == MapId.Ebbinghaus
            ? EbbinghausRightCenterSize.Value
            : mapId == MapId.VerticalHorizontal ? VerticalHorizontalTargetLength.Value
            : mapId == MapId.Poggendorff ? PoggendorffCorrectSnap : 0;

[Rpc(SendTo.Server)]
        private void SubmitAnswerRpc(int answer, float numericAnswer, StageInteractionType submittedType, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var session = NetworkSessionManager.Instance?.GetSessionPlayer(sender);
            var data = mapState == null ? null : FindStageData((MapId)mapState.CurrentMapId.Value);
            var now = NetworkManager.ServerTime.Time;
            var cafeObservationLocked = mapState != null &&
                (MapId)mapState.CurrentMapId.Value == MapId.CafeWall &&
                submittedType == StageInteractionType.AngleAdjustment &&
                now < QuestionDeadlineServerTime.Value - CafeWallExperiment.ObservationDurationSeconds;
            var payloadValid = data != null && submittedType == data.interactionType &&
                (submittedType == StageInteractionType.Choice && answer >= 0 && answer < Mathf.Clamp(data.choiceCount, 2, 3) ||
                 submittedType == StageInteractionType.Palette && data.paletteColors != null && answer >= 0 && answer < data.paletteColors.Length ||
                 submittedType == StageInteractionType.AngleAdjustment && float.IsFinite(numericAnswer) && numericAnswer >= data.minimumNumericAnswer && numericAnswer <= data.maximumNumericAnswer ||
                 submittedType == StageInteractionType.SizeAdjustment && float.IsFinite(numericAnswer) && numericAnswer == Mathf.Round(numericAnswer) &&
                    numericAnswer >= data.minimumNumericAnswer && numericAnswer <= data.maximumNumericAnswer);
            if (mapState == null || mapState.Phase.Value != GamePhase.Playing || mapState.CurrentStageState.Value != StageState.Question || questionResolved ||
                now >= QuestionDeadlineServerTime.Value || cafeObservationLocked || !payloadValid ||
                session == null || session.submittedMapSequence != ActiveMapSequence.Value || session.hasSubmittedAnswer)
            {
                Debug.Log($"[M4] Answer rejected client={sender} answer={answer} stage={mapState?.CurrentStageState.Value} observationLocked={cafeObservationLocked}.");
                return;
            }
            session.currentAnswer = answer; session.currentNumericAnswer = numericAnswer; session.hasSubmittedAnswer = true;
            RebuildSnapshots();
            Debug.Log($"[FINALDEMO] Answer accepted client={sender} type={submittedType} answer={answer} numeric={numericAnswer:F2} sequence={ActiveMapSequence.Value}.");
            if (AllConnectedPlayersSubmitted()) ServerFinishQuestion();
        }

        public void ServerHandleConnectionChanged()
        {
            if (!IsServer) return;
            RebuildSnapshots();
            if (mapState != null && mapState.CurrentStageState.Value == StageState.Question && !questionResolved && AllConnectedPlayersSubmitted())
                ServerFinishQuestion();
        }

        private bool AllConnectedPlayersSubmitted()
        {
            var connected = NetworkManager.ConnectedClientsIds;
            return connected.Count > 0 && connected.All(id =>
            {
                var data = NetworkSessionManager.Instance?.GetSessionPlayer(id);
                return data != null && data.submittedMapSequence == ActiveMapSequence.Value && data.hasSubmittedAnswer;
            });
        }

        private void ServerFinishQuestion()
        {
            if (questionResolved) return;
            questionResolved = true;
            var stageData = FindStageData((MapId)mapState.CurrentMapId.Value);
            foreach (var session in NetworkSessionManager.Instance.SessionPlayers.Values)
            {
                var submitted = session.submittedMapSequence == ActiveMapSequence.Value && session.hasSubmittedAnswer;
                var correct = submitted && (stageData.interactionType == StageInteractionType.AngleAdjustment
                    ? Mathf.Abs(session.currentNumericAnswer - stageData.correctNumericAnswer) <= stageData.numericCorrectTolerance
                    : stageData.interactionType == StageInteractionType.SizeAdjustment
                        ? IsExactSizeMatch(Mathf.RoundToInt(session.currentNumericAnswer), GetAuthoritativeSizeTarget((MapId)mapState.CurrentMapId.Value))
                        : session.currentAnswer == CorrectAnswer.Value);
                session.stageScoreGain = stageData.scored && correct ? 100 : 0;
                session.score += session.stageScoreGain;
                var result = session.stageResults.FirstOrDefault(x => x.mapSequence == ActiveMapSequence.Value);
                if (result == null)
                {
                    result = new SessionStageResult { mapSequence = ActiveMapSequence.Value, mapId = mapState.CurrentMapId.Value };
                    session.stageResults.Add(result);
                }
                result.submitted = submitted;
                result.correct = stageData.scored && correct;
                result.answer = session.currentAnswer;
                result.numericAnswer = session.currentNumericAnswer;
                result.resultType = (int)(!submitted ? StageResultType.NoAnswer : !stageData.scored ? StageResultType.Perception : correct ? StageResultType.Correct : StageResultType.Incorrect);
            }
            RevealDeadlineServerTime.Value = NetworkManager.ServerTime.Time + RevealDurationSeconds;
            mapState.ServerSetStageState(StageState.Reveal);
            RebuildSnapshots();
            Debug.Log($"[M4] Question resolved sequence={ActiveMapSequence.Value} revealDeadline={RevealDeadlineServerTime.Value:F3}.");
        }

        private void RebuildSnapshots()
        {
            Players.Clear();
            if (NetworkSessionManager.Instance == null) return;
            var exposeAnswers = mapState != null &&
                (mapState.CurrentStageState.Value == StageState.Reveal || mapState.CurrentStageState.Value == StageState.Completed);
            foreach (var data in NetworkSessionManager.Instance.SessionPlayers.Values.OrderBy(x => x.sessionOrder))
            {
                var result = data.stageResults.FirstOrDefault(x => x.mapSequence == ActiveMapSequence.Value);
                Players.Add(new StagePlayerSnapshot { ClientId = data.clientId, SessionOrder = data.sessionOrder, Name = data.playerName,
                    Score = data.score, StageGain = data.stageScoreGain,
                    Answer = exposeAnswers ? data.currentAnswer : -1,
                    NumericAnswer = exposeAnswers ? data.currentNumericAnswer : 0f,
                    Submitted = data.hasSubmittedAnswer && data.submittedMapSequence == ActiveMapSequence.Value,
                    HasAuthoritativeResult = exposeAnswers && result != null,
                    Correct = exposeAnswers && result != null && result.correct });
            }
        }

        public void ServerFreezeResults()
        {
            if (!IsServer) return;
            RebuildSnapshots();
            StageResults.Clear();
            foreach (var player in NetworkSessionManager.Instance.SessionPlayers.Values.OrderBy(x => x.sessionOrder))
                foreach (var result in player.stageResults.OrderBy(x => x.mapSequence))
                    StageResults.Add(new SessionStageResultSnapshot { SessionOrder = player.sessionOrder, MapSequence = result.mapSequence,
                        MapId = result.mapId, Submitted = result.submitted, Correct = result.correct, Answer = result.answer,
                        NumericAnswer = result.numericAnswer, ResultType = (StageResultType)result.resultType });
        }

        private StageQuestionData FindStageData(MapId mapId) =>
            FindObjectsByType<MapModule>(FindObjectsSortMode.None).FirstOrDefault(x => x.MapId == mapId)?.QuestionData;
    }
}
