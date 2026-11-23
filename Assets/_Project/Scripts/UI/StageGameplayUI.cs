using System.Collections.Generic;
using System.Linq;
using IllusionGame.Core;
using IllusionGame.Map;
using IllusionGame.Player;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace IllusionGame.UI
{
    public sealed class StageGameplayUI : MonoBehaviour
    {
        private StageQuestionNetworkState questions;
        private MapTransitionNetworkState maps;
        private GameObject canvasRoot, compactBar, questionPanel, revealPanel, rankingPanel;
        private TMP_Text compactText, heading, question, timer, status, reveal, ranking;
        private Button[] answerButtons;
        private TMP_Text[] answerLabels;
        private Button[] paletteButtons;
        private GameObject choiceRoot, paletteRoot, angleRoot, sizeRoot;
        private CafeWallExperiment cafeExperiment;
        private IDiscreteAdjustmentExperiment discreteExperiment;
        private float localAngle = 3.5f;
        private int localSize;
        private int collectionUpdatedSequence = -1;
        private int displayedQuestionSequence = -1;
        private StageState previousStageState = StageState.Entering;
        private bool expanded;

        public bool IsExpanded => expanded;
        public bool IsCompactVisible => compactBar != null && compactBar.activeSelf;
        public bool IsRankingVisible => rankingPanel != null && rankingPanel.activeSelf;

        private void Start()
        {
            questions = GetComponent<StageQuestionNetworkState>();
            maps = GetComponent<MapTransitionNetworkState>();
            Build();
            HideAllAndReleaseBlocker();
        }

        private void Update()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsClient || maps == null || questions == null)
            {
                HideAllAndReleaseBlocker();
                return;
            }

            var activeMap = maps.CurrentMapId.Value != (int)MapId.None && maps.Phase.Value == GamePhase.Playing;
            canvasRoot.SetActive(activeMap);
            rankingPanel.SetActive(activeMap);
            if (!activeMap)
            {
                SetExpanded(false);
                compactBar.SetActive(false); questionPanel.SetActive(false); revealPanel.SetActive(false);
                previousStageState = maps.CurrentStageState.Value;
                return;
            }

            var state = maps.CurrentStageState.Value;
            if (previousStageState == StageState.Question && state != StageState.Question) SetExpanded(false);
            if (state == StageState.Question && (previousStageState != StageState.Question || displayedQuestionSequence != questions.ActiveMapSequence.Value))
            {
                displayedQuestionSequence = questions.ActiveMapSequence.Value;
                discreteExperiment = null;
                SetExpanded(false);
            }
            previousStageState = state;

            var module = FindObjectsByType<MapModule>(FindObjectsSortMode.None).FirstOrDefault(x => (int)x.MapId == maps.CurrentMapId.Value);
            var data = module?.QuestionData;
            if (data == null)
            {
                SetExpanded(false);
                compactBar.SetActive(false); questionPanel.SetActive(false); revealPanel.SetActive(false);
                return;
            }

            var snapshots = new List<StagePlayerSnapshot>();
            for (var i = 0; i < questions.Players.Count; i++) snapshots.Add(questions.Players[i]);
            var local = snapshots.FirstOrDefault(x => x.ClientId == NetworkManager.Singleton.LocalClientId);
            if (data.interactionType == StageInteractionType.AngleAdjustment && cafeExperiment == null)
                cafeExperiment = module.GetComponentInChildren<CafeWallExperiment>(true);
            if (data.interactionType == StageInteractionType.SizeAdjustment && discreteExperiment == null)
            {
                discreteExperiment = module.GetComponentsInChildren<MonoBehaviour>(true).OfType<IDiscreteAdjustmentExperiment>().FirstOrDefault();
                localSize = discreteExperiment != null ? discreteExperiment.LocalValue : Mathf.RoundToInt(data.minimumNumericAnswer);
            }
            var now = NetworkManager.Singleton.ServerTime.Time;
            UpdateRanking(snapshots);
            UpdateQuestion(state, data, local, questions.QuestionDeadlineServerTime.Value - now);
            UpdateReveal(state, data, local, questions.RevealDeadlineServerTime.Value - now);
            UpdateCollection(state, data, local);
        }

        public void TryToggleQuestionPanel()
        {
            if (maps == null || questions == null || maps.CurrentStageState.Value != StageState.Question || NetworkManager.Singleton == null) return;
            var local = GetLocalSnapshot();
            if (local.Submitted || NetworkManager.Singleton.ServerTime.Time >= questions.QuestionDeadlineServerTime.Value) return;
            SetExpanded(!expanded);
        }

private void UpdateQuestion(StageState state, StageQuestionData data, StagePlayerSnapshot local, double remaining)
        {
            var inQuestion = state == StageState.Question;
            compactBar.SetActive(inQuestion);
            if (!inQuestion) { SetExpanded(false); return; }

            var seconds = Mathf.Max(0, (float)remaining);
            var isCafeWall = data.stageId == "cafe-wall";
            var adjustmentPhase = !isCafeWall || CafeWallExperiment.IsAdjustmentPhase(remaining);
            var phaseLabel = isCafeWall ? adjustmentPhase ? "ADJUST" : "OBSERVE" : string.Empty;
            compactText.text = local.Submitted
                ? $"Stage {questions.ActiveMapSequence.Value + 1} · {data.stageName}  |  Submitted ✓  |  {seconds:0}s"
                : $"Stage {questions.ActiveMapSequence.Value + 1} · {data.stageName}{(isCafeWall ? $" · {phaseLabel}" : string.Empty)}  |  {seconds:0}s  |  [Q] Open";
            heading.text = $"STAGE {questions.ActiveMapSequence.Value + 1}  ·  {data.stageName}";
            question.text = isCafeWall
                ? adjustmentPhase ? "기억한 2번째 선의 기울기를 재현하세요." : "위에서 2번째 선의 기울기를 기억하세요."
                : data.question;
            timer.text = $"QUESTION  {seconds:0.0}s";
            choiceRoot.SetActive(data.interactionType == StageInteractionType.Choice);
            paletteRoot.SetActive(data.interactionType == StageInteractionType.Palette);
            angleRoot.SetActive(data.interactionType == StageInteractionType.AngleAdjustment && adjustmentPhase);
            sizeRoot.SetActive(data.interactionType == StageInteractionType.SizeAdjustment);
            status.text = local.Submitted
                ? SubmittedLabel(data, local)
                : isCafeWall && !adjustmentPhase
                    ? "관찰 단계 · 조절과 제출은 15초 후 활성화됩니다."
                    : data.interactionType == StageInteractionType.AngleAdjustment
                        ? "A / ← and D / → adjust · E submits"
                        : data.interactionType == StageInteractionType.SizeAdjustment
                            ? "A / ← decreases · D / → increases · E submits"
                        : "Choose once — selection submits immediately";
            var choiceCount = Mathf.Clamp(data.choiceCount, 2, answerButtons.Length);
            var choiceLabels = new[] { data.firstLabel, data.equalLabel, data.secondLabel };
            for (var i = 0; i < answerButtons.Length; i++)
            {
                var available = i < choiceCount;
                answerButtons[i].gameObject.SetActive(available);
                answerButtons[i].interactable = available && !local.Submitted && remaining > 0;
                if (!available) continue;
                answerLabels[i].text = choiceLabels[i];
                var rect = answerButtons[i].GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(i / (float)choiceCount + .01f, 0f);
                rect.anchorMax = new Vector2((i + 1f) / choiceCount - .01f, 1f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
            for (var i = 0; i < paletteButtons.Length; i++)
            {
                var available = data.paletteColors != null && i < data.paletteColors.Length;
                paletteButtons[i].gameObject.SetActive(available);
                paletteButtons[i].interactable = available && !local.Submitted && remaining > 0;
                if (available) paletteButtons[i].GetComponent<Image>().color = data.paletteColors[i];
            }

            if (expanded && !local.Submitted && adjustmentPhase && data.interactionType == StageInteractionType.AngleAdjustment && Keyboard.current != null)
            {
                var direction = (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed ? -1f : 0f) +
                                (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed ? 1f : 0f);
                if (direction != 0f)
                {
                    localAngle = Mathf.Clamp(localAngle + direction * 15f * Time.unscaledDeltaTime, data.minimumNumericAnswer, data.maximumNumericAnswer);
                    cafeExperiment?.SetLocalAngle(localAngle);
                }
                if (Keyboard.current.eKey.wasPressedThisFrame) questions.SubmitAngle(localAngle);
            }

            if (expanded && !local.Submitted && data.interactionType == StageInteractionType.SizeAdjustment && Keyboard.current != null)
            {
                if (Keyboard.current.aKey.wasPressedThisFrame || Keyboard.current.leftArrowKey.wasPressedThisFrame) AdjustLocalSize(-1);
                if (Keyboard.current.dKey.wasPressedThisFrame || Keyboard.current.rightArrowKey.wasPressedThisFrame) AdjustLocalSize(1);
                if (Keyboard.current.eKey.wasPressedThisFrame) questions.SubmitSize(localSize);
            }

            if (local.Submitted && expanded) SetExpanded(false);
            if (!local.Submitted && Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame) TryToggleQuestionPanel();
            questionPanel.SetActive(expanded);
        }

        private void UpdateReveal(StageState state, StageQuestionData data, StagePlayerSnapshot local, double remaining)
        {
            var visible = state == StageState.Reveal;
            if (revealPanel.activeSelf != visible)
                Debug.Log($"[M4UI] Reveal panel visible={visible} stage={state}.");
            revealPanel.SetActive(visible);
            if (!visible) return;
            var correct = data.interactionType == StageInteractionType.AngleAdjustment
                ? "True horizontal: 0.00°"
                : data.interactionType == StageInteractionType.SizeAdjustment
                    ? data.stageId == "poggendorff"
                        ? "The occluder is removed; the extended true diagonal is compared with your preserved submitted segment."
                        : data.stageId == "vertical-horizontal"
                        ? "The reference line has rotated beside your submitted line for a true-length comparison."
                        : "The two center circles are shown at their true sizes."
                : data.interactionType == StageInteractionType.Palette
                    ? data.PaletteLabel(questions.CorrectAnswer.Value)
                    : data.scored ? data.LabelFor((AnswerType)questions.CorrectAnswer.Value) : "Perception comparison (unscored)";
            var mine = local.Submitted ? SubmittedLabel(data, local) : "No answer";
            var isCorrect = IsCorrect(data, local);
            var outcome = !data.scored ? "PERCEPTION · UNSCORED" : isCorrect ? "CORRECT" : "INCORRECT / NO ANSWER";
            var peerResults = string.Join("\n", Enumerable.Range(0, questions.Players.Count).Select(i => questions.Players[i]).OrderBy(x => x.SessionOrder)
                .Select(x => $"{x.Name}: {(x.Submitted ? SubmittedLabel(data, x) : "No answer")}"));
            var time = $"\nNext stage available in {Mathf.Max(0, (float)remaining):0.0}s";
            reveal.text = $"{data.completeBanner}\n{correct}\nYour answer: {mine}\n{outcome}  +{local.StageGain}\n\n{peerResults}\n\n{data.explanation}{time}";
        }

        private void UpdateRanking(List<StagePlayerSnapshot> snapshots)
        {
            ranking.text = "RANKING\n" + string.Join("\n", snapshots.OrderByDescending(x => x.Score).ThenBy(x => x.SessionOrder)
                .Select((x, i) => $"{i + 1}. {x.Name}   {x.Score}"));
        }

        private void UpdateCollection(StageState state, StageQuestionData data, StagePlayerSnapshot local)
        {
            if ((state != StageState.Reveal && state != StageState.Completed) || collectionUpdatedSequence == questions.ActiveMapSequence.Value) return;
            collectionUpdatedSequence = questions.ActiveMapSequence.Value;
            var collection = LocalSaveService.LoadCollection();
            var record = collection.GetOrCreate(data.stageId);
            record.played = true;
            record.unscored = !data.scored;
            var correct = IsCorrect(data, local);
            record.correct = record.correct || (data.scored && correct);
            LocalSaveService.SaveCollection(collection);
            Debug.Log($"[M4] Collection updated stage={data.stageId} played=true correct={record.correct}.");
        }

        private StagePlayerSnapshot GetLocalSnapshot()
        {
            if (NetworkManager.Singleton == null) return default;
            for (var i = 0; i < questions.Players.Count; i++)
                if (questions.Players[i].ClientId == NetworkManager.Singleton.LocalClientId) return questions.Players[i];
            return default;
        }

        private void SetExpanded(bool value)
        {
            if (expanded == value)
            {
                GameplayInputBlocker.SetBlocked(this, value);
                if (questionPanel != null) questionPanel.SetActive(value);
                return;
            }
            expanded = value;
            GameplayInputBlocker.SetBlocked(this, expanded);
            if (questionPanel != null) questionPanel.SetActive(expanded);
            Debug.Log($"[M4UI] Question panel {(expanded ? "expanded" : "collapsed")} blocker={GameplayInputBlocker.IsBlocked}.");
        }

        private static string SubmittedLabel(StageQuestionData data, StagePlayerSnapshot snapshot)
        {
            if (data.interactionType == StageInteractionType.Palette) return data.PaletteLabel(snapshot.Answer);
            if (data.interactionType == StageInteractionType.AngleAdjustment) return $"{snapshot.NumericAnswer:+0.00;-0.00;0.00}° (error {Mathf.Abs(snapshot.NumericAnswer - data.correctNumericAnswer):0.00}°)";
            if (data.interactionType == StageInteractionType.SizeAdjustment)
                return data.stageId == "poggendorff"
                    ? "Submitted position"
                    : data.stageId == "vertical-horizontal"
                    ? $"Length {Mathf.RoundToInt(snapshot.NumericAnswer)}"
                    : $"Size {Mathf.RoundToInt(snapshot.NumericAnswer)}";
            return data.LabelFor((AnswerType)snapshot.Answer);
        }

        private bool IsCorrect(StageQuestionData data, StagePlayerSnapshot snapshot)
        {
            if (!snapshot.Submitted) return false;
            if (data.interactionType == StageInteractionType.AngleAdjustment)
                return Mathf.Abs(snapshot.NumericAnswer - data.correctNumericAnswer) <= data.numericCorrectTolerance;
            if (data.interactionType == StageInteractionType.SizeAdjustment)
                return StageQuestionNetworkState.IsExactSizeMatch(Mathf.RoundToInt(snapshot.NumericAnswer), questions.CorrectAnswer.Value);
            return snapshot.Answer == questions.CorrectAnswer.Value;
        }

        private void AdjustLocalSize(int delta)
        {
            var minimum = discreteExperiment?.MinimumValue ?? 0;
            var maximum = discreteExperiment?.MaximumValue ?? 0;
            localSize = Mathf.Clamp(localSize + delta, minimum, maximum);
            discreteExperiment?.SetLocalValue(localSize);
        }

        private void HideAllAndReleaseBlocker()
        {
            SetExpanded(false);
            if (canvasRoot != null) canvasRoot.SetActive(false);
            if (compactBar != null) compactBar.SetActive(false);
            if (questionPanel != null) questionPanel.SetActive(false);
            if (revealPanel != null) revealPanel.SetActive(false);
            if (rankingPanel != null) rankingPanel.SetActive(false);
        }

        private void OnDisable() => HideAllAndReleaseBlocker();
        private void OnDestroy() => GameplayInputBlocker.SetBlocked(this, false);

        private void Build()
        {
            canvasRoot = new GameObject("Stage Gameplay Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasRoot.transform.SetParent(transform, false);
            var canvas = canvasRoot.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 50;
            var scaler = canvasRoot.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080);

            compactBar = Ui("Question Compact Bar", canvasRoot.transform, typeof(Image)); SetRect(compactBar, new Vector2(.22f, .02f), new Vector2(.72f, .075f)); compactBar.GetComponent<Image>().color = new Color(.035f, .05f, .08f, .94f);
            compactText = Label("Compact Status", compactBar.transform, new Vector2(.03f, .08f), new Vector2(.97f, .92f), 21, FontStyles.Bold); compactText.alignment = TextAlignmentOptions.Center;

            questionPanel = Ui("Question Panel", canvasRoot.transform, typeof(Image)); SetRect(questionPanel, new Vector2(.12f, .08f), new Vector2(.78f, .4f)); questionPanel.GetComponent<Image>().color = new Color(.035f, .05f, .08f, .97f);
            heading = Label("Heading", questionPanel.transform, new Vector2(.03f, .78f), new Vector2(.72f, .97f), 28, FontStyles.Bold);
            question = Label("Question", questionPanel.transform, new Vector2(.03f, .55f), new Vector2(.96f, .8f), 25);
            timer = Label("Timer", questionPanel.transform, new Vector2(.73f, .8f), new Vector2(.97f, .97f), 24, FontStyles.Bold);
            status = Label("Status", questionPanel.transform, new Vector2(.03f, .4f), new Vector2(.96f, .55f), 19);
            answerButtons = new Button[3]; answerLabels = new TMP_Text[3];
            choiceRoot = Ui("Choice Answers", questionPanel.transform); SetRect(choiceRoot, new Vector2(.03f,.08f), new Vector2(.97f,.36f));
            for (var i = 0; i < 3; i++)
            {
                var index = i;
                answerButtons[i] = MakeButton(choiceRoot.transform, new Vector2(i * .335f, 0f), new Vector2(.315f + i * .335f, 1f), i == 0 ? "First" : i == 1 ? "Equal" : "Second");
                answerLabels[i] = answerButtons[i].GetComponentInChildren<TMP_Text>();
                answerButtons[i].onClick.AddListener(() => questions.SubmitAnswer((AnswerType)index));
            }

            paletteRoot = Ui("Palette Answers", questionPanel.transform); SetRect(paletteRoot, new Vector2(.03f,.08f), new Vector2(.97f,.36f));
            paletteButtons = new Button[6];
            for (var i = 0; i < paletteButtons.Length; i++)
            {
                var index = i;
                paletteButtons[i] = MakeButton(paletteRoot.transform, new Vector2(i / 6f + .01f, .05f), new Vector2((i + 1f) / 6f - .01f, .95f), string.Empty);
                paletteButtons[i].onClick.AddListener(() => questions.SubmitPalette(index));
            }
            angleRoot = Ui("Angle Adjustment", questionPanel.transform); SetRect(angleRoot, new Vector2(.03f,.08f), new Vector2(.97f,.36f));
            var left = MakeButton(angleRoot.transform, new Vector2(0f,0f), new Vector2(.28f,1f), "ROTATE LEFT");
            var submit = MakeButton(angleRoot.transform, new Vector2(.36f,0f), new Vector2(.64f,1f), "SUBMIT [E]");
            var right = MakeButton(angleRoot.transform, new Vector2(.72f,0f), new Vector2(1f,1f), "ROTATE RIGHT");
            left.onClick.AddListener(() => { localAngle = Mathf.Max(-8f, localAngle - .25f); cafeExperiment?.SetLocalAngle(localAngle); });
            right.onClick.AddListener(() => { localAngle = Mathf.Min(8f, localAngle + .25f); cafeExperiment?.SetLocalAngle(localAngle); });
            submit.onClick.AddListener(() => questions.SubmitAngle(localAngle));

            sizeRoot = Ui("Size Adjustment", questionPanel.transform); SetRect(sizeRoot, new Vector2(.03f,.08f), new Vector2(.97f,.36f));
            var decrease = MakeButton(sizeRoot.transform, new Vector2(0f,0f), new Vector2(.28f,1f), "SMALLER");
            var submitSize = MakeButton(sizeRoot.transform, new Vector2(.36f,0f), new Vector2(.64f,1f), "SUBMIT [E]");
            var increase = MakeButton(sizeRoot.transform, new Vector2(.72f,0f), new Vector2(1f,1f), "LARGER");
            decrease.onClick.AddListener(() => AdjustLocalSize(-1));
            increase.onClick.AddListener(() => AdjustLocalSize(1));
            submitSize.onClick.AddListener(() => questions.SubmitSize(localSize));

            revealPanel = Ui("Reveal Panel", canvasRoot.transform, typeof(Image)); SetRect(revealPanel, new Vector2(.12f, .03f), new Vector2(.78f, .35f)); revealPanel.GetComponent<Image>().color = new Color(.035f, .05f, .08f, .94f);
            reveal = Label("Reveal", revealPanel.transform, new Vector2(.04f, .06f), new Vector2(.96f, .94f), 21); reveal.alignment = TextAlignmentOptions.TopLeft;

            rankingPanel = Ui("Ranking Panel", canvasRoot.transform, typeof(Image)); SetRect(rankingPanel, new Vector2(.8f, .36f), new Vector2(.98f, .92f)); rankingPanel.GetComponent<Image>().color = new Color(.035f, .05f, .08f, .9f);
            ranking = Label("Ranking", rankingPanel.transform, new Vector2(.08f, .05f), new Vector2(.92f, .95f), 22, FontStyles.Bold); ranking.alignment = TextAlignmentOptions.TopLeft;
        }

        private static void SetRect(GameObject target, Vector2 min, Vector2 max) { var rect = target.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static GameObject Ui(string name, Transform parent, params System.Type[] components) { var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); foreach (var type in components) go.AddComponent(type); return go; }
        private static TMP_Text Label(string name, Transform parent, Vector2 min, Vector2 max, float size, FontStyles style = FontStyles.Normal) { var go = Ui(name, parent, typeof(TextMeshProUGUI)); var rect = go.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; var text = go.GetComponent<TMP_Text>(); text.fontSize = size; text.fontStyle = style; text.color = Color.white; text.enableWordWrapping = true; return text; }
        private static Button MakeButton(Transform parent, Vector2 min, Vector2 max, string value) { var go = Ui(value + " Button", parent, typeof(Image), typeof(Button)); var rect = go.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; go.GetComponent<Image>().color = new Color(.12f, .32f, .52f, 1); var text = Label("Label", go.transform, Vector2.zero, Vector2.one, 20, FontStyles.Bold); text.text = value; text.alignment = TextAlignmentOptions.Center; return go.GetComponent<Button>(); }
    }
}
