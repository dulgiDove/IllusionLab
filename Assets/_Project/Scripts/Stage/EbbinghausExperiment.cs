using Unity.Netcode;
using UnityEngine;

namespace IllusionGame.Map
{
    public sealed class EbbinghausExperiment : MonoBehaviour, IDiscreteAdjustmentExperiment
    {
        public const int MinimumCenterSize = 10;
        public const int MaximumCenterSize = 60;
        public const int AdjustmentStep = 3;
        public const float MetersPerSizeUnit = 0.025f;

        [Header("Centers")]
        [SerializeField] private Transform adjustableCenterCircle;
        [SerializeField] private Transform fixedCenterCircle;

        [Header("Surrounding circles")]
        [SerializeField] private GameObject leftSurroundingCircles;
        [SerializeField] private Transform[] leftSurroundingCircleTransforms;
        [SerializeField] private GameObject rightSurroundingCircles;
        [SerializeField] private Transform[] rightSurroundingCircleTransforms;

        private MapTransitionNetworkState maps;
        private StageQuestionNetworkState questions;
        private StagePresentationController presentation;
        private Mesh runtimeDiscMesh;
        private int localCenterSize = MinimumCenterSize;
        private int configuredSequence = -1;

        public int LocalCenterSize => localCenterSize;
        public int MinimumValue => MinimumCenterSize;
        public int MaximumValue => MaximumCenterSize;
        public int LocalValue => LocalCenterSize;
        public static float SizeToDiameter(int size) => Mathf.Max(1, size) * MetersPerSizeUnit;

        public static bool IsReachableFromStart(int value) =>
            value >= MinimumCenterSize && value <= MaximumCenterSize &&
            (value - MinimumCenterSize) % AdjustmentStep == 0;

        public static int FirstReachableValueInRange(int minimum)
        {
            var offset = Mathf.Max(0, minimum - MinimumCenterSize);
            return MinimumCenterSize + Mathf.CeilToInt(offset / (float)AdjustmentStep) * AdjustmentStep;
        }

        public static int ReachableValueCountInRange(int minimum, int maximum)
        {
            var first = FirstReachableValueInRange(minimum);
            return first > maximum ? 0 : (maximum - first) / AdjustmentStep + 1;
        }

        public static int ReachableValueAtIndex(int minimum, int maximum, int index)
        {
            var count = ReachableValueCountInRange(minimum, maximum);
            if (count == 0) throw new System.ArgumentException("The requested range contains no reachable Ebbinghaus values.");
            if (index < 0 || index >= count) throw new System.ArgumentOutOfRangeException(nameof(index));
            return FirstReachableValueInRange(minimum) + index * AdjustmentStep;
        }

        public static int StepValue(int current, int direction)
        {
            var lastReachable = MinimumCenterSize +
                (MaximumCenterSize - MinimumCenterSize) / AdjustmentStep * AdjustmentStep;
            return Mathf.Clamp(current + Mathf.Clamp(direction, -1, 1) * AdjustmentStep,
                MinimumCenterSize, lastReachable);
        }

        private void Awake()
        {
            runtimeDiscMesh = CreateDiscMesh(64);
            AssignDiscMesh(adjustableCenterCircle);
            AssignDiscMesh(fixedCenterCircle);
            AssignDiscMeshes(leftSurroundingCircleTransforms);
            AssignDiscMeshes(rightSurroundingCircleTransforms);
            SetLocalCenterSize(MinimumCenterSize);
        }

        private void Start()
        {
            maps = FindFirstObjectByType<MapTransitionNetworkState>();
            questions = FindFirstObjectByType<StageQuestionNetworkState>();
            presentation = FindFirstObjectByType<StagePresentationController>();
        }

        private void Update()
        {
            if (maps == null || questions == null) return;

            var sequence = questions.ActiveMapSequence.Value;
            if (sequence != configuredSequence && questions.EbbinghausRightCenterSize.Value > 0)
            {
                configuredSequence = sequence;
                localCenterSize = MinimumCenterSize;
                ApplyConfiguration();
            }

            var state = maps.CurrentStageState.Value;
            var reveal = presentation != null
                ? presentation.ShouldShowRevealVisuals(state)
                : state == StageState.Reveal || state == StageState.Completed;
            if (reveal && NetworkManager.Singleton != null)
            {
                for (var i = 0; i < questions.Players.Count; i++)
                {
                    var player = questions.Players[i];
                    if (player.ClientId == NetworkManager.Singleton.LocalClientId && player.Submitted)
                    {
                        SetLocalCenterSize(Mathf.RoundToInt(player.NumericAnswer));
                        break;
                    }
                }
            }

            if (leftSurroundingCircles != null) leftSurroundingCircles.SetActive(!reveal);
            if (rightSurroundingCircles != null) rightSurroundingCircles.SetActive(!reveal);
        }

        public void SetLocalCenterSize(int size)
        {
            localCenterSize = Mathf.Clamp(size, MinimumCenterSize, MaximumCenterSize);
            ApplyDiameter(adjustableCenterCircle, SizeToDiameter(localCenterSize));
            if (questions != null && questions.EbbinghausLeftSurroundingSize.Value > 0)
                PositionSurrounding(leftSurroundingCircleTransforms, localCenterSize, questions.EbbinghausLeftSurroundingSize.Value);
        }

        public void SetLocalValue(int value) => SetLocalCenterSize(value);

        private void ApplyConfiguration()
        {
            SetLocalCenterSize(MinimumCenterSize);
            var rightCenter = questions.EbbinghausRightCenterSize.Value;
            var rightSurround = questions.EbbinghausRightSurroundingSize.Value;
            var leftSurround = questions.EbbinghausLeftSurroundingSize.Value;
            ApplyDiameter(fixedCenterCircle, SizeToDiameter(rightCenter));
            ApplySurrounding(leftSurroundingCircleTransforms, leftSurround);
            ApplySurrounding(rightSurroundingCircleTransforms, rightSurround);
            PositionSurrounding(leftSurroundingCircleTransforms, localCenterSize, leftSurround);
            PositionSurrounding(rightSurroundingCircleTransforms, rightCenter, rightSurround);
        }

        private static void ApplySurrounding(Transform[] circles, int size)
        {
            if (circles == null) return;
            var diameter = SizeToDiameter(size);
            foreach (var circle in circles) ApplyDiameter(circle, diameter);
        }

        private static void PositionSurrounding(Transform[] circles, int centerSize, int surroundingSize)
        {
            if (circles == null || circles.Length < 4) return;
            var offset = (SizeToDiameter(centerSize) + SizeToDiameter(surroundingSize)) * 0.5f + 0.18f;
            circles[0].localPosition = new Vector3(0f, offset, 0f);
            circles[1].localPosition = new Vector3(0f, -offset, 0f);
            circles[2].localPosition = new Vector3(-offset, 0f, 0f);
            circles[3].localPosition = new Vector3(offset, 0f, 0f);
        }

        private void AssignDiscMeshes(Transform[] circles)
        {
            if (circles == null) return;
            foreach (var circle in circles) AssignDiscMesh(circle);
        }

        private void AssignDiscMesh(Transform target)
        {
            if (target != null && target.TryGetComponent(out MeshFilter filter)) filter.sharedMesh = runtimeDiscMesh;
        }

        private static void ApplyDiameter(Transform target, float diameter)
        {
            if (target != null) target.localScale = new Vector3(diameter, diameter, 1f);
        }

        private static Mesh CreateDiscMesh(int segments)
        {
            var vertices = new Vector3[segments + 1];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[segments * 3];
            vertices[0] = Vector3.zero;
            uv[0] = new Vector2(0.5f, 0.5f);
            for (var i = 0; i < segments; i++)
            {
                var angle = i * Mathf.PI * 2f / segments;
                vertices[i + 1] = new Vector3(Mathf.Cos(angle) * 0.5f, Mathf.Sin(angle) * 0.5f, 0f);
                uv[i + 1] = new Vector2(Mathf.Cos(angle) * 0.5f + 0.5f, Mathf.Sin(angle) * 0.5f + 0.5f);
                var triangle = i * 3;
                triangles[triangle] = 0;
                triangles[triangle + 1] = i + 1;
                triangles[triangle + 2] = (i + 1) % segments + 1;
            }
            var mesh = new Mesh { name = "Runtime Ebbinghaus Flat Disc" };
            mesh.hideFlags = HideFlags.DontSave;
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void OnDestroy()
        {
            if (runtimeDiscMesh == null) return;
            if (Application.isPlaying) Destroy(runtimeDiscMesh);
            else DestroyImmediate(runtimeDiscMesh);
        }
    }
}
