using UnityEngine;

namespace IllusionGame.Map
{
    public sealed class CafeWallExperiment : MonoBehaviour
    {
        [SerializeField] private GameObject patternRoot;
        [SerializeField] private Transform localAdjustableLine;
        [SerializeField] private GameObject trueHorizontalLine;
        private MapTransitionNetworkState maps;
        private StageQuestionNetworkState questions;
        private float localAngle = 3.5f;

        public float LocalAngle => localAngle;
        public void SetLocalAngle(float value)
        {
            localAngle = Mathf.Clamp(value, -8f, 8f);
            if (localAdjustableLine != null) localAdjustableLine.localRotation = Quaternion.Euler(0f, 0f, localAngle);
        }

public const double ObservationDurationSeconds = 15d;

        public static bool IsAdjustmentPhase(double remainingQuestionSeconds)
        {
            return remainingQuestionSeconds <= ObservationDurationSeconds;
        }


        private void Start()
        {
            maps = FindFirstObjectByType<MapTransitionNetworkState>();
            questions = FindFirstObjectByType<StageQuestionNetworkState>();
            SetLocalAngle(localAngle);
        }

private void Update()
        {
            var state = maps == null ? StageState.Entering : maps.CurrentStageState.Value;
            var reveal = state == StageState.Reveal || state == StageState.Completed;
            var remaining = questions != null && Unity.Netcode.NetworkManager.Singleton != null
                ? questions.QuestionDeadlineServerTime.Value - Unity.Netcode.NetworkManager.Singleton.ServerTime.Time
                : double.PositiveInfinity;
            var adjustmentPhase = state == StageState.Question && IsAdjustmentPhase(remaining);

            if (patternRoot != null) patternRoot.SetActive(!reveal && (state != StageState.Question || !adjustmentPhase));
            if (trueHorizontalLine != null) trueHorizontalLine.SetActive(reveal);
            if (localAdjustableLine != null)
            {
                localAdjustableLine.gameObject.SetActive(adjustmentPhase || reveal);
                if (reveal && questions != null && Unity.Netcode.NetworkManager.Singleton != null)
                    for (var i = 0; i < questions.Players.Count; i++)
                        if (questions.Players[i].ClientId == Unity.Netcode.NetworkManager.Singleton.LocalClientId && questions.Players[i].Submitted)
                            SetLocalAngle(questions.Players[i].NumericAnswer);
            }
        }
    }
}
