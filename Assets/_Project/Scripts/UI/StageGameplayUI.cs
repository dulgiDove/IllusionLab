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
        private TMP_Text adjustmentDecreaseLabel, adjustmentSubmitLabel, adjustmentIncreaseLabel;
        private Button[] answerButtons;
        private TMP_Text[] answerLabels;
        private Button[] paletteButtons;
        private GameObject choiceRoot, paletteRoot, angleRoot, sizeRoot;
        private CafeWallExperiment cafeExperiment;
        private IDiscreteAdjustmentExperiment discreteExperiment;
        private float localAngle = 3.5f;
        private int localSize;
        private int collectionUpdatedSequence = -1;
        private int collectionDiscoveredSequence = -1;
        private int displayedQuestionSequence = -1;
        private StageState previousStageState = StageState.Entering;
        private bool expanded;
        private StagePresentationController presentation;

        public bool IsExpanded => expanded;
        public bool IsCompactVisible => compactBar != null && compactBar.activeSelf;
        public bool IsRankingVisible => rankingPanel != null && rankingPanel.activeSelf;

        private void Start()
        {
            questions = GetComponent<StageQuestionNetworkState>();
            maps = GetComponent<MapTransitionNetworkState>();
            presentation = GetComponent<StagePresentationController>();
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
            UpdateReveal(state, data, local, snapshots, questions.RevealDeadlineServerTime.Value - now);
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
            var phaseLabel = isCafeWall ? adjustmentPhase ? "조절" : "관찰" : string.Empty;
            compactText.text = local.Submitted
                ? $"스테이지 {questions.ActiveMapSequence.Value + 1} · {data.stageName}  |  제출 완료  |  남은 시간 {seconds:0.0}초"
                : $"스테이지 {questions.ActiveMapSequence.Value + 1} · {data.stageName}{(isCafeWall ? $" · {phaseLabel}" : string.Empty)}  |  남은 시간 {seconds:0.0}초  |  [Q] 열기";
            heading.text = $"스테이지 {questions.ActiveMapSequence.Value + 1} · {data.stageName}";
            question.text = isCafeWall
                ? adjustmentPhase ? "기억한 2번째 선의 기울기를 재현하세요." : "위에서 2번째 선의 기울기를 기억하세요."
                : data.question;
            timer.text = $"남은 시간 {seconds:0.0}초";
            choiceRoot.SetActive(data.interactionType == StageInteractionType.Choice);
            paletteRoot.SetActive(data.interactionType == StageInteractionType.Palette);
            angleRoot.SetActive(data.interactionType == StageInteractionType.AngleAdjustment && adjustmentPhase);
            sizeRoot.SetActive(data.interactionType == StageInteractionType.SizeAdjustment);
            var isPoggendorff = data.stageId == "poggendorff";
            adjustmentDecreaseLabel.text = isPoggendorff ? "내리기" : "줄이기";
            adjustmentSubmitLabel.text = isPoggendorff ? "제출" : "제출 [E]";
            adjustmentIncreaseLabel.text = isPoggendorff ? "올리기" : "늘리기";
            status.text = isCafeWall && !adjustmentPhase
                    ? "관찰 단계 · 조절과 제출은 15초 후 활성화됩니다."
                    : data.interactionType == StageInteractionType.AngleAdjustment
                        ? "A / ←, D / →로 조절 · E로 제출"
                        : data.interactionType == StageInteractionType.SizeAdjustment
                            ? isPoggendorff
                                ? "A / ←로 내리기 · D / →로 올리기 · E로 제출"
                                : "A / ←로 감소 · D / →로 증가 · E로 제출"
                            : string.Empty;
            status.gameObject.SetActive(!string.IsNullOrEmpty(status.text));
            var answerTop = status.gameObject.activeSelf ? .36f : .5f;
            SetRect(choiceRoot, new Vector2(.03f, .08f), new Vector2(.97f, answerTop));
            SetRect(paletteRoot, new Vector2(.03f, .08f), new Vector2(.97f, answerTop));
            SetRect(angleRoot, new Vector2(.03f, .08f), new Vector2(.97f, answerTop));
            SetRect(sizeRoot, new Vector2(.03f, .08f), new Vector2(.97f, answerTop));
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

        private void UpdateReveal(StageState state, StageQuestionData data, StagePlayerSnapshot local,
            IReadOnlyList<StagePlayerSnapshot> snapshots, double remaining)
        {
            var visible = state == StageState.Reveal && (presentation == null || !presentation.IsCinematicActive);
            if (revealPanel.activeSelf != visible)
                Debug.Log($"[M4UI] Reveal panel visible={visible} stage={state}.");
            revealPanel.SetActive(visible);
            if (!visible) return;
            var correct = CorrectAnswerText(data);
            var isCorrect = IsCorrect(data, local);
            var outcome = !local.Submitted
                ? "시간 내에 답하지 못했습니다."
                : !data.scored
                    ? "결과를 확인해 보세요."
                    : isCorrect
                        ? "정답"
                        : "오답";
            var explanation = ExplanationText(data.stageId);
            var hasLocalLogicalPlayer = snapshots.Any(player => player.ClientId == NetworkManager.Singleton.LocalClientId);
            var comparison = hasLocalLogicalPlayer
                ? OtherPlayerComparisonFormatter.Build(data.stageId, data, local.SessionOrder, snapshots, questions.CorrectAnswer.Value)
                : string.Empty;
            var seconds = Mathf.Max(0, (float)remaining);
            var isFinalStage = maps.IsFinalSequence(maps.CurrentMapSequence.Value);
            var progression = isFinalStage
                ? seconds > 0f ? $"출구 이용까지 {seconds:0.0}초" : "출구를 이용할 수 있습니다."
                : seconds > 0f ? $"다음 스테이지까지 {seconds:0.0}초" : "다음 스테이지로 이동할 수 있습니다.";
            reveal.text = string.IsNullOrEmpty(comparison)
                ? $"정답: {correct}\n\n{outcome}\n\n{explanation}\n\n{progression}"
                : $"정답: {correct}\n\n{outcome}\n\n{explanation}\n\n{comparison}\n\n{progression}";
        }

        private string CorrectAnswerText(StageQuestionData data)
        {
            return data.stageId switch
            {
                "grey-strawberries" => "회색",
                "cafe-wall" => "모든 선은 수평입니다.",
                "ebbinghaus" => "두 가운데 원의 크기는 같습니다.",
                "vertical-horizontal" => "가로선과 세로선의 길이는 같습니다.",
                "hering" => "직선",
                "poggendorff" => "두 선은 하나의 직선으로 이어집니다.",
                "shepard-tables" => "두 테이블의 상판은 같습니다.",
                "stepping-feet" => "일정한 속도",
                _ => data.interactionType == StageInteractionType.Palette
                    ? data.PaletteLabel(questions.CorrectAnswer.Value)
                    : data.LabelFor((AnswerType)questions.CorrectAnswer.Value)
            };
        }

        private static string ExplanationText(string stageId)
        {
            return stageId switch
            {
                "grey-strawberries" => "주변의 색과 조명 단서 때문에 뇌가 딸기를 붉은색처럼 보정해 인식합니다.",
                "cafe-wall" => "엇갈려 배치된 타일 때문에 평행한 선들이 기울어진 것처럼 보입니다.",
                "ebbinghaus" => "주변 원의 크기에 따라 가운데 원이 상대적으로 더 크거나 작게 느껴집니다.",
                "vertical-horizontal" => "같은 길이라도 세로 방향의 선을 더 길게 느끼는 경향이 있습니다.",
                "hering" => "주변으로 퍼지는 방사형 선 때문에 직선이 바깥쪽으로 휘어진 것처럼 보입니다.",
                "poggendorff" => "가림막 때문에 끊어진 선의 실제 연결 위치를 다르게 인식하게 됩니다.",
                "shepard-tables" => "방향과 원근감 때문에 같은 상판이 서로 다른 모양과 크기처럼 느껴집니다.",
                "stepping-feet" => "배경과의 명암 대비가 반복해서 변하면서 멈췄다가 움직이는 것처럼 보입니다.",
                _ => string.Empty
            };
        }

        private void UpdateRanking(List<StagePlayerSnapshot> snapshots)
        {
            ranking.text = "RANKING\n" + string.Join("\n", snapshots.OrderByDescending(x => x.Score).ThenBy(x => x.SessionOrder)
                .Select((x, i) => $"{i + 1}. {x.Name}   {x.Score}"));
        }

        private void UpdateCollection(StageState state, StageQuestionData data, StagePlayerSnapshot local)
        {
            if (state != StageState.Question && state != StageState.Reveal && state != StageState.Completed) return;
            var sequence = questions.ActiveMapSequence.Value;
            var shouldDiscover = collectionDiscoveredSequence != sequence;
            var shouldApplyResult = (state == StageState.Reveal || state == StageState.Completed) &&
                                    collectionUpdatedSequence != sequence && local.HasAuthoritativeResult;
            if (!shouldDiscover && !shouldApplyResult) return;
            var collection = LocalSaveService.LoadCollection();
            var mapId = (MapId)maps.CurrentMapId.Value;
            var record = collection.GetOrCreate(mapId, data.stageId);
            if (shouldDiscover)
            {
                record.discovered = true;
                collectionDiscoveredSequence = sequence;
            }
            if (shouldApplyResult)
            {
                record.cleared |= local.Correct;
                collectionUpdatedSequence = sequence;
            }
            record.Normalize(mapId);
            LocalSaveService.SaveCollection(collection);
            Debug.Log($"[COLLECTION] stage={mapId} discovered={record.discovered} cleared={record.cleared} authoritativeResult={shouldApplyResult}.");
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
            localSize = discreteExperiment switch
            {
                EbbinghausExperiment => EbbinghausExperiment.StepValue(localSize, delta),
                VerticalHorizontalExperiment => VerticalHorizontalExperiment.StepValue(localSize, delta),
                _ => Mathf.Clamp(localSize + delta, minimum, maximum)
            };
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
            var left = MakeButton(angleRoot.transform, new Vector2(0f,0f), new Vector2(.28f,1f), "왼쪽으로 회전");
            var submit = MakeButton(angleRoot.transform, new Vector2(.36f,0f), new Vector2(.64f,1f), "제출 [E]");
            var right = MakeButton(angleRoot.transform, new Vector2(.72f,0f), new Vector2(1f,1f), "오른쪽으로 회전");
            left.onClick.AddListener(() => { localAngle = Mathf.Max(-8f, localAngle - .25f); cafeExperiment?.SetLocalAngle(localAngle); });
            right.onClick.AddListener(() => { localAngle = Mathf.Min(8f, localAngle + .25f); cafeExperiment?.SetLocalAngle(localAngle); });
            submit.onClick.AddListener(() => questions.SubmitAngle(localAngle));

            sizeRoot = Ui("Size Adjustment", questionPanel.transform); SetRect(sizeRoot, new Vector2(.03f,.08f), new Vector2(.97f,.36f));
            var decrease = MakeButton(sizeRoot.transform, new Vector2(0f,0f), new Vector2(.28f,1f), "줄이기");
            var submitSize = MakeButton(sizeRoot.transform, new Vector2(.36f,0f), new Vector2(.64f,1f), "제출 [E]");
            var increase = MakeButton(sizeRoot.transform, new Vector2(.72f,0f), new Vector2(1f,1f), "늘리기");
            adjustmentDecreaseLabel = decrease.GetComponentInChildren<TMP_Text>();
            adjustmentSubmitLabel = submitSize.GetComponentInChildren<TMP_Text>();
            adjustmentIncreaseLabel = increase.GetComponentInChildren<TMP_Text>();
            decrease.onClick.AddListener(() => AdjustLocalSize(-1));
            increase.onClick.AddListener(() => AdjustLocalSize(1));
            submitSize.onClick.AddListener(() => questions.SubmitSize(localSize));

            revealPanel = Ui("Reveal Panel", canvasRoot.transform, typeof(Image)); SetRect(revealPanel, new Vector2(.12f, .03f), new Vector2(.78f, .35f)); revealPanel.GetComponent<Image>().color = new Color(.035f, .05f, .08f, .94f);
            reveal = Label("Reveal", revealPanel.transform, new Vector2(.04f, .06f), new Vector2(.96f, .94f), 21); reveal.alignment = TextAlignmentOptions.TopLeft;

            rankingPanel = Ui("Ranking Panel", canvasRoot.transform, typeof(Image)); SetRect(rankingPanel, new Vector2(.836f, .584f), new Vector2(.98f, .92f)); rankingPanel.GetComponent<Image>().color = new Color(.035f, .05f, .08f, .9f);
            ranking = Label("Ranking", rankingPanel.transform, new Vector2(.08f, .05f), new Vector2(.92f, .95f), 22, FontStyles.Bold); ranking.alignment = TextAlignmentOptions.TopLeft;
        }

        private static void SetRect(GameObject target, Vector2 min, Vector2 max) { var rect = target.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static GameObject Ui(string name, Transform parent, params System.Type[] components) { var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); foreach (var type in components) go.AddComponent(type); return go; }
        private static TMP_Text Label(string name, Transform parent, Vector2 min, Vector2 max, float size, FontStyles style = FontStyles.Normal) { var go = Ui(name, parent, typeof(TextMeshProUGUI)); var rect = go.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; var text = go.GetComponent<TMP_Text>(); text.fontSize = size; text.fontStyle = style; text.color = Color.white; text.enableWordWrapping = true; return text; }
        private static Button MakeButton(Transform parent, Vector2 min, Vector2 max, string value) { var go = Ui(value + " Button", parent, typeof(Image), typeof(Button)); var rect = go.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; go.GetComponent<Image>().color = new Color(.12f, .32f, .52f, 1); var text = Label("Label", go.transform, Vector2.zero, Vector2.one, 20, FontStyles.Bold); text.text = value; text.alignment = TextAlignmentOptions.Center; return go.GetComponent<Button>(); }
    }
}
