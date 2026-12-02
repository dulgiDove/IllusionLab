using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

namespace IllusionGame.Map
{
    public sealed class CafeWallExperiment : MonoBehaviour
    {
        public const double ObservationDurationSeconds = 15d;
        public const float FullPatternHoldDuration = 0.6f;
        public const float TileFadeDuration = 0.6f;
        public const float LinesOnlyHoldDuration = 0.5f;

        [SerializeField] private GameObject patternRoot;
        [SerializeField] private Transform localAdjustableLine;
        [SerializeField] private GameObject trueHorizontalLine;

        private readonly Dictionary<Renderer, Material[]> originalTileMaterials = new();
        private readonly Dictionary<Material, Material> tileMaterialInstances = new();
        private readonly Dictionary<Material, Color> tileMaterialColors = new();

        private MapTransitionNetworkState maps;
        private StageQuestionNetworkState questions;
        private StagePresentationController presentation;
        private Renderer[] tileRenderers;
        private Transform secondPatternLine;
        private Transform thirdPatternLine;
        private Vector3 questionLineLocalPosition;
        private float localAngle = 3.5f;
        private bool revealPrepared;

        public float LocalAngle => localAngle;

        private void Awake()
        {
            questionLineLocalPosition = localAdjustableLine != null
                ? localAdjustableLine.localPosition
                : Vector3.zero;
            CachePatternParts();
        }

        private void Start()
        {
            maps = FindFirstObjectByType<MapTransitionNetworkState>();
            questions = FindFirstObjectByType<StageQuestionNetworkState>();
            presentation = FindFirstObjectByType<StagePresentationController>();
            SetLocalAngle(localAngle);
        }

        public void SetLocalAngle(float value)
        {
            localAngle = Mathf.Clamp(value, -8f, 8f);
            if (localAdjustableLine != null)
                localAdjustableLine.localRotation = Quaternion.Euler(0f, 0f, localAngle);
        }

        public static bool IsAdjustmentPhase(double remainingQuestionSeconds)
            => remainingQuestionSeconds <= ObservationDurationSeconds;

        private void Update()
        {
            var state = maps == null ? StageState.Entering : maps.CurrentStageState.Value;
            var remaining = questions != null && NetworkManager.Singleton != null
                ? questions.QuestionDeadlineServerTime.Value - NetworkManager.Singleton.ServerTime.Time
                : double.PositiveInfinity;
            var adjustmentPhase = state == StageState.Question && IsAdjustmentPhase(remaining);

            if (state == StageState.Question)
            {
                ResetRevealPresentation();
                SetQuestionPresentation(adjustmentPhase);
                return;
            }

            if (state == StageState.Reveal)
            {
                var visualStarted = presentation != null
                    ? presentation.ShouldShowRevealVisuals(state)
                    : true;
                if (!visualStarted)
                {
                    HoldAdjustmentPresentation();
                    return;
                }

                var elapsed = presentation != null
                    ? presentation.RevealVisualElapsedSeconds(state)
                    : 0f;
                ApplyRevealPresentation(elapsed);
                return;
            }

            if (state == StageState.Completed)
            {
                ApplyRevealPresentation(float.PositiveInfinity);
                return;
            }

            ResetRevealPresentation();
            if (patternRoot != null) patternRoot.SetActive(true);
            if (localAdjustableLine != null) localAdjustableLine.gameObject.SetActive(false);
            if (trueHorizontalLine != null) trueHorizontalLine.SetActive(false);
        }

        private void SetQuestionPresentation(bool adjustmentPhase)
        {
            if (patternRoot != null) patternRoot.SetActive(!adjustmentPhase);
            if (localAdjustableLine != null) localAdjustableLine.gameObject.SetActive(adjustmentPhase);
            if (trueHorizontalLine != null) trueHorizontalLine.SetActive(false);
        }

        private void HoldAdjustmentPresentation()
        {
            ResetRevealPresentation();
            if (patternRoot != null) patternRoot.SetActive(false);
            if (localAdjustableLine != null) localAdjustableLine.gameObject.SetActive(true);
            if (trueHorizontalLine != null) trueHorizontalLine.SetActive(false);
        }

        private void ApplyRevealPresentation(float elapsed)
        {
            PrepareRevealPresentation();
            ApplySubmittedLocalAngle();

            if (patternRoot != null) patternRoot.SetActive(true);
            if (trueHorizontalLine != null) trueHorizontalLine.SetActive(false);

            var fadeProgress = Mathf.Clamp01(
                (elapsed - FullPatternHoldDuration) / TileFadeDuration);
            SetTileFade(1f - fadeProgress);

            var showPlayerLine = elapsed >=
                FullPatternHoldDuration + TileFadeDuration + LinesOnlyHoldDuration;
            if (localAdjustableLine != null)
                localAdjustableLine.gameObject.SetActive(showPlayerLine);
        }

        private void PrepareRevealPresentation()
        {
            if (revealPrepared) return;
            revealPrepared = true;
            AssignTileMaterialInstances();
            PositionAdjustableLineForReveal();
            SetTileFade(1f);
        }

        private void ResetRevealPresentation()
        {
            if (!revealPrepared) return;
            revealPrepared = false;
            RestoreOriginalTileMaterials();
            if (localAdjustableLine != null)
                localAdjustableLine.localPosition = questionLineLocalPosition;
        }

        private void CachePatternParts()
        {
            if (patternRoot == null)
            {
                tileRenderers = System.Array.Empty<Renderer>();
                return;
            }

            var renderers = patternRoot.GetComponentsInChildren<Renderer>(true);
            tileRenderers = renderers
                .Where(renderer => renderer.name.StartsWith("Tile "))
                .ToArray();

            var linesFromTop = renderers
                .Where(renderer => renderer.name.StartsWith("Parallel Mortar "))
                .OrderByDescending(renderer => renderer.transform.localPosition.y)
                .Select(renderer => renderer.transform)
                .ToArray();
            if (linesFromTop.Length >= 3)
            {
                secondPatternLine = linesFromTop[1];
                thirdPatternLine = linesFromTop[2];
            }
        }

        private void PositionAdjustableLineForReveal()
        {
            if (localAdjustableLine == null || secondPatternLine == null || thirdPatternLine == null)
                return;

            var midpointWorld = (secondPatternLine.position + thirdPatternLine.position) * 0.5f;
            var midpointLocal = localAdjustableLine.parent.InverseTransformPoint(midpointWorld);
            midpointLocal.z = questionLineLocalPosition.z;
            localAdjustableLine.localPosition = midpointLocal;
        }

        private void ApplySubmittedLocalAngle()
        {
            if (questions == null || NetworkManager.Singleton == null) return;
            for (var i = 0; i < questions.Players.Count; i++)
            {
                var player = questions.Players[i];
                if (player.ClientId != NetworkManager.Singleton.LocalClientId || !player.Submitted) continue;
                SetLocalAngle(player.NumericAnswer);
                return;
            }
        }

        private void AssignTileMaterialInstances()
        {
            foreach (var tileRenderer in tileRenderers)
            {
                tileRenderer.enabled = true;
                if (!originalTileMaterials.ContainsKey(tileRenderer))
                    originalTileMaterials[tileRenderer] = tileRenderer.sharedMaterials;

                var originals = originalTileMaterials[tileRenderer];
                var instances = new Material[originals.Length];
                for (var i = 0; i < originals.Length; i++)
                {
                    var original = originals[i];
                    if (original == null) continue;
                    if (!tileMaterialInstances.TryGetValue(original, out var instance))
                    {
                        instance = new Material(original) { name = original.name + " (Cafe Reveal Instance)" };
                        ConfigureTransparent(instance);
                        tileMaterialInstances.Add(original, instance);
                        tileMaterialColors.Add(instance, ReadColor(original));
                    }
                    instances[i] = instance;
                }
                tileRenderer.sharedMaterials = instances;
            }
        }

        private void SetTileFade(float alpha)
        {
            alpha = Mathf.Clamp01(alpha);
            foreach (var pair in tileMaterialColors)
            {
                var color = pair.Value;
                color.a *= alpha;
                if (pair.Key.HasProperty("_BaseColor")) pair.Key.SetColor("_BaseColor", color);
                if (pair.Key.HasProperty("_Color")) pair.Key.SetColor("_Color", color);
            }
            foreach (var tileRenderer in tileRenderers)
                tileRenderer.enabled = alpha > 0.001f;
        }

        private void RestoreOriginalTileMaterials()
        {
            foreach (var pair in originalTileMaterials)
            {
                if (pair.Key == null) continue;
                pair.Key.sharedMaterials = pair.Value;
                pair.Key.enabled = true;
            }
        }

        private static Color ReadColor(Material material)
        {
            if (material.HasProperty("_BaseColor")) return material.GetColor("_BaseColor");
            if (material.HasProperty("_Color")) return material.GetColor("_Color");
            return Color.white;
        }

        private static void ConfigureTransparent(Material material)
        {
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
            if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
            if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
        }

        private void OnDestroy()
        {
            foreach (var material in tileMaterialInstances.Values)
            {
                if (material == null) continue;
                if (Application.isPlaying) Destroy(material);
                else DestroyImmediate(material);
            }
        }
    }
}
