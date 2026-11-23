using Unity.Netcode;
using UnityEngine;

namespace IllusionGame.Map
{
    public sealed class VerticalHorizontalExperiment : MonoBehaviour, IDiscreteAdjustmentExperiment
    {
        public const int MinimumLength = 20;
        public const int MaximumLength = 70;
        public const int StartingLength = 20;
        public const int TargetLength = 50;
        public const float MetersPerLengthUnit = 0.03f;
        public const float LineThickness = 0.06f;
        public const float RevealDuration = 1.25f;

        [SerializeField] private Transform horizontalLine;
        [SerializeField] private Transform verticalLine;
        [SerializeField] private float comparisonSpacing = 0.35f;

        private MapTransitionNetworkState maps;
        private StageQuestionNetworkState questions;
        private Mesh runtimeQuadMesh;

        private Vector3 junctionLocalPosition;
        private Quaternion questionHorizontalRotation;
        private Quaternion questionVerticalRotation;

        private int localLength = StartingLength;
        private int configuredSequence = -1;

        private bool revealStarted;
        private float revealStartedAt;

        public int MinimumValue => MinimumLength;
        public int MaximumValue => MaximumLength;
        public int LocalValue => localLength;

        public static float LengthToMeters(int value)
            => Mathf.Max(1, value) * MetersPerLengthUnit;

        // Bottom endpoint is fixed at the horizontal-line center.
        // The vertical line grows upward as its length increases.
        public static Vector3 AnchoredVerticalCenter(
            Vector3 bottomEndpoint,
            float visualLength)
        {
            return bottomEndpoint + Vector3.up * (visualLength * 0.5f);
        }

        private void Awake()
        {
            EnsureVisibleMesh(horizontalLine);
            EnsureVisibleMesh(verticalLine);

            if (horizontalLine != null)
            {
                junctionLocalPosition = horizontalLine.localPosition;
                questionHorizontalRotation = horizontalLine.localRotation;
            }

            if (verticalLine != null)
            {
                questionVerticalRotation = verticalLine.localRotation;
            }

            ApplyHorizontalQuestionPose();
            SetLocalValue(StartingLength);
        }

        private void Start()
        {
            maps = FindFirstObjectByType<MapTransitionNetworkState>();
            questions = FindFirstObjectByType<StageQuestionNetworkState>();
        }

        private void Update()
        {
            if (maps == null || questions == null)
                return;

            var sequence = questions.ActiveMapSequence.Value;

            if (sequence != configuredSequence)
            {
                configuredSequence = sequence;
                revealStarted = false;

                ApplyHorizontalQuestionPose();
                SetLocalValue(StartingLength);
            }

            var reveal =
                maps.CurrentStageState.Value == StageState.Reveal ||
                maps.CurrentStageState.Value == StageState.Completed;

            if (!reveal)
            {
                revealStarted = false;
                ApplyHorizontalQuestionPose();
                return;
            }

            ApplySubmittedLocalLength();

            if (!revealStarted)
            {
                revealStarted = true;
                revealStartedAt = Time.unscaledTime;
            }

            var t = Mathf.Clamp01(
                (Time.unscaledTime - revealStartedAt) / RevealDuration);

            AnimateReferenceToComparison(t);
        }

        public void SetLocalValue(int value)
        {
            localLength = Mathf.Clamp(
                value,
                MinimumLength,
                MaximumLength);

            if (verticalLine == null)
                return;

            var length = LengthToMeters(localLength);

            // Keep the bottom endpoint fixed at the horizontal center
            // and extend the line upward.
            verticalLine.localPosition =
                AnchoredVerticalCenter(
                    junctionLocalPosition,
                    length);

            verticalLine.localRotation =
                questionVerticalRotation;

            verticalLine.localScale =
                new Vector3(
                    LineThickness,
                    length,
                    1f);
        }

        private void ApplySubmittedLocalLength()
        {
            if (NetworkManager.Singleton == null ||
                questions == null)
            {
                return;
            }

            for (var i = 0; i < questions.Players.Count; i++)
            {
                var player = questions.Players[i];

                if (player.ClientId ==
                        NetworkManager.Singleton.LocalClientId &&
                    player.Submitted)
                {
                    SetLocalValue(
                        Mathf.RoundToInt(player.NumericAnswer));

                    return;
                }
            }
        }

        private void ApplyHorizontalQuestionPose()
        {
            if (horizontalLine == null)
                return;

            horizontalLine.localPosition =
                junctionLocalPosition;

            horizontalLine.localRotation =
                questionHorizontalRotation;

            horizontalLine.localScale =
                new Vector3(
                    LengthToMeters(TargetLength),
                    LineThickness,
                    1f);
        }

        private void AnimateReferenceToComparison(float t)
        {
            if (horizontalLine == null)
                return;

            var targetLength =
                LengthToMeters(TargetLength);

            // After rotating the horizontal line vertically,
            // place its bottom endpoint at the same height as
            // the player's vertical line bottom endpoint.
            var finalPosition =
                junctionLocalPosition
                + Vector3.right * comparisonSpacing
                + Vector3.up * (targetLength * 0.5f);

            var finalRotation =
                questionHorizontalRotation *
                Quaternion.Euler(0f, 0f, 90f);

            var smooth =
                t * t * (3f - 2f * t);

            horizontalLine.localPosition =
                Vector3.Lerp(
                    junctionLocalPosition,
                    finalPosition,
                    smooth);

            horizontalLine.localRotation =
                Quaternion.Slerp(
                    questionHorizontalRotation,
                    finalRotation,
                    smooth);

            horizontalLine.localScale =
                new Vector3(
                    targetLength,
                    LineThickness,
                    1f);
        }

        private void EnsureVisibleMesh(Transform target)
        {
            if (target == null)
                return;

            if (!target.TryGetComponent(out MeshFilter filter))
                return;

            if (filter.sharedMesh != null)
                return;

            runtimeQuadMesh ??= CreateQuadMesh();
            filter.sharedMesh = runtimeQuadMesh;
        }

        private static Mesh CreateQuadMesh()
        {
            var mesh = new Mesh
            {
                name = "Runtime Vertical-Horizontal Flat Quad",
                hideFlags = HideFlags.DontSave
            };

            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f)
            };

            mesh.uv = new[]
            {
                Vector2.zero,
                Vector2.right,
                Vector2.one,
                Vector2.up
            };

            mesh.triangles = new[]
            {
                0, 2, 1,
                0, 3, 2
            };

            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            return mesh;
        }

        private void OnDestroy()
        {
            if (runtimeQuadMesh == null)
                return;

            if (Application.isPlaying)
            {
                Destroy(runtimeQuadMesh);
            }
            else
            {
                DestroyImmediate(runtimeQuadMesh);
            }
        }
    }
}