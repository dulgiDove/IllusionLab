using System.Collections.Generic;
using System.Linq;
using IllusionGame.Map;
using IllusionGame.Player;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace IllusionGame.UI
{
    public sealed class ResultsUI : MonoBehaviour
    {
        private StageQuestionNetworkState questions;
        private MapTransitionNetworkState maps;
        private GameObject canvasRoot;
        private TMP_Text rankingText, localText, waitingText;
        private Button returnButton;
        private bool blocked;

        public bool IsVisible => canvasRoot != null && canvasRoot.activeSelf;

        private void Start()
        {
            questions = GetComponent<StageQuestionNetworkState>();
            maps = GetComponent<MapTransitionNetworkState>();
            Build();
            SetVisible(false);
        }

        private void Update()
        {
            var visible = NetworkManager.Singleton != null && NetworkManager.Singleton.IsClient && maps != null && maps.Phase.Value == GamePhase.Results;
            SetVisible(visible);
            if (!visible) return;
            Render();
        }

        private void Render()
        {
            var players = new List<StagePlayerSnapshot>();
            for (var i = 0; i < questions.Players.Count; i++) players.Add(questions.Players[i]);
            var ranked = players.OrderByDescending(x => x.Score).ThenBy(x => x.SessionOrder).ToList();
            rankingText.text = string.Join("\n", ranked.Select((x, i) => $"{i + 1}.  {x.Name}   {x.Score}"));
            var local = ranked.FirstOrDefault(x => x.ClientId == NetworkManager.Singleton.LocalClientId);
            var localRank = ranked.FindIndex(x => x.ClientId == NetworkManager.Singleton.LocalClientId) + 1;
            var stages = new List<string>();
            for (var sequence = 0; sequence <= questions.ActiveMapSequence.Value; sequence++)
            {
                var found = false;
                for (var i = 0; i < questions.StageResults.Count; i++)
                {
                    var result = questions.StageResults[i];
                    if (result.SessionOrder != local.SessionOrder || result.MapSequence != sequence) continue;
                    var mapId = (MapId)result.MapId;
                    var detail = mapId == MapId.GreyStrawberries
                        ? result.Submitted
                            ? $"{PaletteName(result.Answer)} · {(result.Correct ? "Correct" : "Incorrect")} · +{(result.Correct ? 100 : 0)}"
                            : "No answer · +0"
                        : mapId == MapId.CafeWall
                            ? result.Submitted ? $"{result.NumericAnswer:+0.00;-0.00;0.00}° · error {Mathf.Abs(result.NumericAnswer):0.00}° · {(result.Correct ? "Correct" : "Incorrect")}" : "No answer"
                        : mapId == MapId.Ebbinghaus || mapId == MapId.VerticalHorizontal
                            ? result.Submitted ? $"Size {Mathf.RoundToInt(result.NumericAnswer)} · {(result.Correct ? "Correct" : "Incorrect")} · +{(result.Correct ? 100 : 0)}" : "No answer · +0"
                            : result.Submitted ? $"{ChoiceName(mapId, result.Answer)} · {(result.Correct ? "Correct" : "Incorrect")}" : "No answer";
                    stages.Add($"Stage {sequence + 1}: {detail}");
                    found = true; break;
                }
                if (!found) stages.Add($"Stage {sequence + 1}: Not played");
            }
            localText.text = $"YOUR FINAL RANK: #{localRank}\n\n" + string.Join("\n", stages);
            var isHost = NetworkManager.Singleton.IsHost;
            returnButton.gameObject.SetActive(isHost);
            waitingText.gameObject.SetActive(!isHost);
        }

        private void SetVisible(bool value)
        {
            if (canvasRoot != null) canvasRoot.SetActive(value);
            if (blocked == value) return;
            blocked = value;
            GameplayInputBlocker.SetBlocked(this, value);
        }

        private void Build()
        {
            canvasRoot = new GameObject("Results Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasRoot.transform.SetParent(transform, false);
            var canvas = canvasRoot.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
            var scaler = canvasRoot.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080);
            var backdrop = Ui("Backdrop", canvasRoot.transform, typeof(Image)); Rect(backdrop, Vector2.zero, Vector2.one); backdrop.GetComponent<Image>().color = new Color(.015f, .025f, .05f, .96f);
            var panel = Ui("Result Panel", backdrop.transform, typeof(Image)); Rect(panel, new Vector2(.18f,.1f), new Vector2(.82f,.9f)); panel.GetComponent<Image>().color = new Color(.04f,.08f,.14f,1f);
            var title = Label("Title", panel.transform, new Vector2(.05f,.84f), new Vector2(.95f,.97f), 46, FontStyles.Bold); title.text = "GAME RESULT"; title.alignment = TextAlignmentOptions.Center;
            rankingText = Label("Final Ranking", panel.transform, new Vector2(.07f,.35f), new Vector2(.52f,.81f), 27, FontStyles.Bold);
            localText = Label("Local Results", panel.transform, new Vector2(.55f,.35f), new Vector2(.93f,.81f), 25);
            waitingText = Label("Waiting", panel.transform, new Vector2(.2f,.08f), new Vector2(.8f,.22f), 24); waitingText.text = "Waiting for Host to return everyone to Main Menu"; waitingText.alignment = TextAlignmentOptions.Center;
            var buttonObject = Ui("Return to Main Menu", panel.transform, typeof(Image), typeof(Button)); Rect(buttonObject, new Vector2(.32f,.08f), new Vector2(.68f,.22f)); buttonObject.GetComponent<Image>().color = new Color(.12f,.45f,.65f,1f);
            returnButton = buttonObject.GetComponent<Button>(); returnButton.onClick.AddListener(() => maps?.RequestReturnToMainMenu());
            var buttonLabel = Label("Label", buttonObject.transform, Vector2.zero, Vector2.one, 24, FontStyles.Bold); buttonLabel.text = "RETURN TO MAIN MENU"; buttonLabel.alignment = TextAlignmentOptions.Center;
        }

        private void OnDisable() => SetVisible(false);
        private void OnDestroy() => GameplayInputBlocker.SetBlocked(this, false);
        private static string ChoiceName(MapId mapId, int answer)
        {
            if (mapId == MapId.Hering)
                return answer == (int)AnswerType.First ? "직선" : answer == (int)AnswerType.Equal ? "곡선" : "Unknown answer";
            if (mapId == MapId.SteppingFeet)
                return answer == (int)AnswerType.First ? "일정한 속도" : answer == (int)AnswerType.Equal ? "멈췄다가 움직인다" : "Unknown answer";
            return answer == (int)AnswerType.First ? "Yellow" : answer == (int)AnswerType.Equal ? "Same" : "Blue";
        }
        private static string PaletteName(int answer)
        {
            var names = new[] { "Red", "Pink", "Orange", "Gray", "Purple", "Blue" };
            return answer >= 0 && answer < names.Length ? names[answer] : "Unknown color";
        }
        private static GameObject Ui(string name, Transform parent, params System.Type[] types) { var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent,false); foreach(var type in types) go.AddComponent(type); return go; }
        private static void Rect(GameObject go, Vector2 min, Vector2 max) { var rect=go.GetComponent<RectTransform>(); rect.anchorMin=min; rect.anchorMax=max; rect.offsetMin=rect.offsetMax=Vector2.zero; }
        private static TMP_Text Label(string name, Transform parent, Vector2 min, Vector2 max, float size, FontStyles style=FontStyles.Normal) { var go=Ui(name,parent,typeof(TextMeshProUGUI)); Rect(go,min,max); var text=go.GetComponent<TMP_Text>(); text.fontSize=size; text.fontStyle=style; text.color=Color.white; text.enableWordWrapping=true; return text; }
    }
}
