using System.Collections;
using System.Linq;
using IllusionGame.Player;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace IllusionGame.Map
{
    /// <summary>Local-only camera, UI, and audio response to authoritative stage-state entry.</summary>
    public sealed class StagePresentationController : MonoBehaviour
    {
        public const float RevealPostArrivalDelay = 0.2f;

        [SerializeField, Min(0.05f)] private float moveToRevealDuration = 0.7f;
        [SerializeField, Min(0f)] private float focusedRevealDuration = 3f;
        [SerializeField, Min(0.05f)] private float returnDuration = 0.6f;

        private MapTransitionNetworkState maps;
        private StageQuestionNetworkState questions;
        private AudioSource audioSource;
        private AudioClip questionClip, revealClip, completedClip;
        private Camera revealCamera;
        private Camera gameplayCamera;
        private GameObject messageRoot;
        private Coroutine cinematic;
        private bool initialized;

        public bool IsCinematicActive => cinematic != null;
        public bool IsRevealViewEstablished { get; private set; }
        public float MoveToRevealDuration => moveToRevealDuration;
        public float RevealVisualDelay => moveToRevealDuration + RevealPostArrivalDelay;

        public bool ShouldShowRevealVisuals(StageState state)
        {
            if (state == StageState.Completed) return true;
            if (state != StageState.Reveal || questions == null) return false;
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening) return true;
            return NetworkManager.Singleton.ServerTime.Time >= RevealVisualStartServerTime;
        }

        public double RevealVisualStartServerTime => questions == null
            ? 0d
            : questions.RevealDeadlineServerTime.Value - StageQuestionNetworkState.RevealDurationSeconds + RevealVisualDelay;

        public float RevealVisualElapsedSeconds(StageState state)
        {
            if (state == StageState.Completed) return float.PositiveInfinity;
            if (!ShouldShowRevealVisuals(state) || NetworkManager.Singleton == null) return 0f;
            return Mathf.Max(0f, (float)(NetworkManager.Singleton.ServerTime.Time - RevealVisualStartServerTime));
        }

        public void Initialize(AudioClip question, AudioClip reveal, AudioClip completed)
        {
            questionClip = question;
            revealClip = reveal;
            completedClip = completed;
            initialized = true;
            TryBind();
        }

        private void Start() => TryBind();

        private void TryBind()
        {
            if (!initialized || maps != null) return;
            maps = GetComponent<MapTransitionNetworkState>();
            questions = GetComponent<StageQuestionNetworkState>();
            if (maps == null || questions == null) return;

            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            maps.CurrentStageState.OnValueChanged += OnStageStateChanged;

            // Late join/reconnect intentionally adopts only the current Reveal camera state.
            // It does not replay a historical state-entry sound.
            if (maps.CurrentStageState.Value == StageState.Reveal)
                BeginRevealCinematic(true);
        }

        private void OnStageStateChanged(StageState previous, StageState current)
        {
            if (previous == current || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsClient) return;
            switch (current)
            {
                case StageState.Question:
                    Play(questionClip);
                    break;
                case StageState.Reveal:
                    Play(revealClip);
                    BeginRevealCinematic(false);
                    break;
                case StageState.Completed:
                    Play(completedClip);
                    break;
            }
        }

        private void Play(AudioClip clip)
        {
            if (clip != null) audioSource.PlayOneShot(clip);
        }

        private void BeginRevealCinematic(bool reconnecting)
        {
            if (cinematic != null) StopCoroutine(cinematic);
            cinematic = StartCoroutine(RunRevealCinematic(reconnecting));
        }

        private IEnumerator RunRevealCinematic(bool reconnecting)
        {
            while (maps != null && maps.CurrentStageState.Value == StageState.Reveal && Camera.main == null)
                yield return null;

            gameplayCamera = Camera.main;
            var module = FindObjectsByType<MapModule>(FindObjectsSortMode.None)
                .FirstOrDefault(x => (int)x.MapId == maps.CurrentMapId.Value);
            var target = module != null ? module.RevealCameraPoint : null;
            if (gameplayCamera == null || target == null)
            {
                Debug.LogWarning($"[PRESENTATION] Reveal cinematic skipped: camera={gameplayCamera != null}, point={target != null}.");
                cinematic = null;
                yield break;
            }

            EnsureCamera(gameplayCamera);
            EnsureMessage();
            GameplayInputBlocker.SetBlocked(this, true);
            IsRevealViewEstablished = false;

            var elapsed = reconnecting && NetworkManager.Singleton != null
                ? Mathf.Max(0f, (float)(StageQuestionNetworkState.RevealDurationSeconds -
                    (questions.RevealDeadlineServerTime.Value - NetworkManager.Singleton.ServerTime.Time)))
                : 0f;

            revealCamera.transform.SetPositionAndRotation(gameplayCamera.transform.position, gameplayCamera.transform.rotation);
            revealCamera.enabled = true;
            gameplayCamera.enabled = false;
            messageRoot.SetActive(true);

            if (elapsed < moveToRevealDuration)
            {
                var startPosition = revealCamera.transform.position;
                var startRotation = revealCamera.transform.rotation;
                for (var t = elapsed; t < moveToRevealDuration && IsReveal(); t += Time.unscaledDeltaTime)
                {
                    var eased = Smooth(t / moveToRevealDuration);
                    revealCamera.transform.SetPositionAndRotation(
                        Vector3.LerpUnclamped(startPosition, target.position, eased),
                        Quaternion.SlerpUnclamped(startRotation, target.rotation, eased));
                    yield return null;
                }
            }
            revealCamera.transform.SetPositionAndRotation(target.position, target.rotation);
            IsRevealViewEstablished = true;

            var focusElapsed = Mathf.Max(0f, elapsed - moveToRevealDuration);
            while (focusElapsed < focusedRevealDuration && IsReveal())
            {
                focusElapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            var returnStartPosition = revealCamera.transform.position;
            var returnStartRotation = revealCamera.transform.rotation;
            for (var t = 0f; t < returnDuration && IsReveal(); t += Time.unscaledDeltaTime)
            {
                var eased = Smooth(t / returnDuration);
                revealCamera.transform.SetPositionAndRotation(
                    Vector3.LerpUnclamped(returnStartPosition, gameplayCamera.transform.position, eased),
                    Quaternion.SlerpUnclamped(returnStartRotation, gameplayCamera.transform.rotation, eased));
                yield return null;
            }

            revealCamera.transform.SetPositionAndRotation(gameplayCamera.transform.position, gameplayCamera.transform.rotation);
            gameplayCamera.enabled = true;
            revealCamera.enabled = false;
            messageRoot.SetActive(false);
            GameplayInputBlocker.SetBlocked(this, false);
            IsRevealViewEstablished = false;
            cinematic = null;
        }

        private bool IsReveal() => maps != null && maps.CurrentStageState.Value == StageState.Reveal;
        private static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        private void EnsureCamera(Camera gameplayCamera)
        {
            if (revealCamera != null) return;
            var cameraObject = new GameObject("Local Reveal Camera");
            cameraObject.transform.SetParent(transform, false);
            revealCamera = cameraObject.AddComponent<Camera>();
            revealCamera.CopyFrom(gameplayCamera);
            revealCamera.enabled = false;
        }

        private void EnsureMessage()
        {
            if (messageRoot != null) return;
            messageRoot = new GameObject("Reveal Cinematic Message", typeof(Canvas), typeof(CanvasScaler));
            messageRoot.transform.SetParent(transform, false);
            var canvas = messageRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;
            var scaler = messageRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var labelObject = new GameObject("Message", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(messageRoot.transform, false);
            var rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.3f, 0.055f);
            rect.anchorMax = new Vector2(0.7f, 0.12f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var label = labelObject.GetComponent<TextMeshProUGUI>();
            label.text = "정답을 공개합니다";
            label.fontSize = 30f;
            label.fontStyle = FontStyles.Bold;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            messageRoot.SetActive(false);
        }

        private void OnDisable() => ReleasePresentation();

        private void OnDestroy()
        {
            if (maps != null) maps.CurrentStageState.OnValueChanged -= OnStageStateChanged;
            ReleasePresentation();
        }

        private void ReleasePresentation()
        {
            GameplayInputBlocker.SetBlocked(this, false);
            if (messageRoot != null) messageRoot.SetActive(false);
            if (revealCamera != null) revealCamera.enabled = false;
            IsRevealViewEstablished = false;
            if (gameplayCamera != null) gameplayCamera.enabled = true;
        }
    }
}
