using System.Linq;
using IllusionGame.Networking;
using IllusionGame.Player;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace IllusionGame.UI
{
    public sealed class LobbyUIController : MonoBehaviour
    {
        public static LobbyUIController Instance { get; private set; }
        [SerializeField] private TMP_Text roomCodeLabel;
        [SerializeField] private TMP_Text playerCountLabel;
        [SerializeField] private TMP_Text playerListLabel;
        [SerializeField] private GameObject sessionStatusUI;
        [SerializeField] private TMP_Text gameStateLabel;
        [SerializeField] private GameObject playerListPanel;
        [SerializeField] private GameObject namePanel;
        [SerializeField] private TMP_InputField nameInput;
        [SerializeField] private GameObject hostDisconnectedPanel;
        [SerializeField] private LobbyNetworkState lobbyState;
        private GameObject controlsPanel;
        private GameObject lobbyExitHint;
        private GameObject lobbyExitPopup;
        private Button mainMenuButton;
        private CursorLockMode cursorLockBeforeExitPopup;
        private bool cursorVisibleBeforeExitPopup;
        private bool exitPopupHasCursorSnapshot;

        private void Awake()
        {
            Instance = this;
            BuildControlsPanel();
            BuildLobbyExitUI();
        }
        private void Start()
        {
            roomCodeLabel.text = $"ROOM CODE : {NetworkSessionManager.Instance?.RoomCode ?? string.Empty}";
            lobbyState.IsPlaying.OnValueChanged += OnGameStateChanged;
            NetworkLobbyPlayer.PlayersChanged += RefreshPlayers;
            NetworkSessionManager.Instance.HostDisconnected += ShowHostDisconnected;
            RefreshPlayers();
            OnGameStateChanged(false, lobbyState.IsPlaying.Value);
        }

        private void Update()
        {
            if (!IsLobbyAvailable() || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
                return;

            if (lobbyExitPopup.activeSelf) CloseLobbyExitPopup();
            else OpenLobbyExitPopup();
        }

        private void OnDestroy()
        {
            GameplayInputBlocker.SetBlocked(namePanel, false);
            GameplayInputBlocker.SetBlocked(hostDisconnectedPanel, false);
            GameplayInputBlocker.SetBlocked(lobbyExitPopup, false);
            if (lobbyState != null) lobbyState.IsPlaying.OnValueChanged -= OnGameStateChanged;
            NetworkLobbyPlayer.PlayersChanged -= RefreshPlayers;
            if (NetworkSessionManager.Instance != null) NetworkSessionManager.Instance.HostDisconnected -= ShowHostDisconnected;
            if (Instance == this) Instance = null;
        }

        public void OpenNamePanel()
        {
            var local = FindObjectsByType<NetworkLobbyPlayer>(FindObjectsSortMode.None).FirstOrDefault(p => p.IsOwner);
            if (local != null) nameInput.text = local.PlayerName.Value.ToString();
            namePanel.SetActive(true);
            GameplayInputBlocker.SetBlocked(namePanel, true);
        }

        public void SubmitName()
        {
            var local = FindObjectsByType<NetworkLobbyPlayer>(FindObjectsSortMode.None).FirstOrDefault(p => p.IsOwner);
            local?.RequestNameChange(nameInput.text);
            CloseNamePanel();
        }

        public void CloseNamePanel()
        {
            namePanel.SetActive(false);
            GameplayInputBlocker.SetBlocked(namePanel, false);
        }

        public void ReturnToMainMenu() => NetworkSessionManager.Instance?.ReturnToMainMenu();

        public void OpenLobbyExitPopup()
        {
            if (!IsLobbyAvailable() || lobbyExitPopup.activeSelf) return;

            cursorLockBeforeExitPopup = Cursor.lockState;
            cursorVisibleBeforeExitPopup = Cursor.visible;
            exitPopupHasCursorSnapshot = true;
            lobbyExitPopup.SetActive(true);
            lobbyExitPopup.transform.SetAsLastSibling();
            GameplayInputBlocker.SetBlocked(lobbyExitPopup, true);
        }

        public void CloseLobbyExitPopup()
        {
            CloseLobbyExitPopup(restoreLobbyCursor: true);
        }

        public void ConfirmLobbyExitToMainMenu()
        {
            if (!IsLobbyAvailable()) return;

            mainMenuButton.interactable = false;
            CloseLobbyExitPopup(restoreLobbyCursor: false);
            NetworkSessionManager.Instance?.ReturnToMainMenu();
        }

        private void RefreshPlayers()
        {
            var players = FindObjectsByType<NetworkLobbyPlayer>(FindObjectsSortMode.None).OrderBy(p => p.OwnerClientId).ToArray();
            playerCountLabel.text = $"Players {players.Length} / {NetworkSessionManager.MaxPlayers}";
            playerListLabel.text = string.Join("\n", players.Select(p => p.PlayerName.Value.ToString()));
        }

        private void OnGameStateChanged(bool previous, bool playing)
        {
            if (playing) CloseLobbyExitPopup(restoreLobbyCursor: false);
            sessionStatusUI.SetActive(!playing);
            gameStateLabel.text = playing ? "PLAYING - NEW JOINS LOCKED" : "WAITING FOR PLAYERS";
            playerListPanel.SetActive(!playing);
            controlsPanel.SetActive(!playing);
            lobbyExitHint.SetActive(!playing);
        }

        private bool IsLobbyAvailable()
        {
            return lobbyState != null && !lobbyState.IsPlaying.Value;
        }

        private void CloseLobbyExitPopup(bool restoreLobbyCursor)
        {
            if (lobbyExitPopup == null) return;

            lobbyExitPopup.SetActive(false);
            GameplayInputBlocker.SetBlocked(lobbyExitPopup, false);

            if (restoreLobbyCursor && exitPopupHasCursorSnapshot && IsLobbyAvailable())
            {
                Cursor.lockState = cursorLockBeforeExitPopup;
                Cursor.visible = cursorVisibleBeforeExitPopup;
            }

            exitPopupHasCursorSnapshot = false;
        }

        private void BuildControlsPanel()
        {
            controlsPanel = new GameObject("ControlsPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            controlsPanel.transform.SetParent(sessionStatusUI.transform, false);

            var panelRect = controlsPanel.GetComponent<RectTransform>();
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(0f, .62f);
            panelRect.pivot = new Vector2(0f, .5f);
            panelRect.anchoredPosition = new Vector2(28f, 0f);
            panelRect.sizeDelta = new Vector2(300f, 230f);

            var panelImage = controlsPanel.GetComponent<Image>();
            panelImage.color = new Color(.03f, .05f, .08f, .94f);
            panelImage.raycastTarget = false;

            var textObject = new GameObject("ControlsText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(controlsPanel.transform, false);
            var textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(24f, 20f);
            textRect.offsetMax = new Vector2(-24f, -20f);

            var controlsText = textObject.GetComponent<TextMeshProUGUI>();
            controlsText.font = playerListLabel.font;
            controlsText.fontSize = 25f;
            controlsText.color = Color.white;
            controlsText.alignment = TextAlignmentOptions.TopLeft;
            controlsText.text = "조작 방법\n\nWASD : 이동\n마우스 : 시점 이동\nE : 상호작용";
            controlsText.raycastTarget = false;
        }

        private void BuildLobbyExitUI()
        {
            lobbyExitHint = CreateHint("LobbyExitHint", transform, "ESC", new Vector2(112f, 48f));
            var exitRect = lobbyExitHint.GetComponent<RectTransform>();
            exitRect.anchorMin = exitRect.anchorMax = Vector2.one;
            exitRect.pivot = Vector2.one;
            exitRect.anchoredPosition = new Vector2(-28f, -28f);

            lobbyExitPopup = new GameObject("LobbyExitPopup", typeof(RectTransform));
            lobbyExitPopup.transform.SetParent(transform, false);
            StretchToParent(lobbyExitPopup.GetComponent<RectTransform>());

            var backgroundDim = new GameObject("BackgroundDim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            backgroundDim.transform.SetParent(lobbyExitPopup.transform, false);
            StretchToParent(backgroundDim.GetComponent<RectTransform>());
            var backgroundImage = backgroundDim.GetComponent<Image>();
            backgroundImage.color = new Color(0f, 0f, 0f, .72f);
            backgroundImage.raycastTarget = true;

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panel.transform.SetParent(lobbyExitPopup.transform, false);
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(.5f, .5f);
            panelRect.pivot = new Vector2(.5f, .5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(520f, 220f);
            var panelImage = panel.GetComponent<Image>();
            panelImage.color = new Color(.03f, .05f, .08f, .98f);
            panelImage.raycastTarget = true;

            var messageObject = new GameObject("MessageText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            messageObject.transform.SetParent(panel.transform, false);
            var messageRect = messageObject.GetComponent<RectTransform>();
            messageRect.anchorMin = new Vector2(.08f, .55f);
            messageRect.anchorMax = new Vector2(.92f, .9f);
            messageRect.offsetMin = messageRect.offsetMax = Vector2.zero;
            var message = messageObject.GetComponent<TextMeshProUGUI>();
            message.font = playerListLabel.font;
            message.fontSize = 29f;
            message.color = Color.white;
            message.alignment = TextAlignmentOptions.Center;
            message.text = "메인 화면으로 나가시겠습니까?";
            message.raycastTarget = false;

            var mainMenu = CreateButton("MainMenuButton", panel.transform, "메인메뉴로", new Vector2(190f, 58f), ConfirmLobbyExitToMainMenu);
            var mainMenuRect = mainMenu.GetComponent<RectTransform>();
            mainMenuRect.anchorMin = mainMenuRect.anchorMax = new Vector2(.29f, .24f);
            mainMenuRect.anchoredPosition = Vector2.zero;
            mainMenuButton = mainMenu.GetComponent<Button>();

            var returnToLobby = CreateButton("ReturnToLobbyButton", panel.transform, "로비로", new Vector2(190f, 58f), CloseLobbyExitPopup);
            var returnRect = returnToLobby.GetComponent<RectTransform>();
            returnRect.anchorMin = returnRect.anchorMax = new Vector2(.71f, .24f);
            returnRect.anchoredPosition = Vector2.zero;

            lobbyExitPopup.SetActive(false);
        }

        private GameObject CreateHint(string objectName, Transform parent, string label, Vector2 size)
        {
            var hintObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            hintObject.transform.SetParent(parent, false);
            hintObject.GetComponent<RectTransform>().sizeDelta = size;

            var image = hintObject.GetComponent<Image>();
            image.color = new Color(.12f, .18f, .24f, .98f);
            image.raycastTarget = false;

            var textObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(hintObject.transform, false);
            StretchToParent(textObject.GetComponent<RectTransform>());
            var text = textObject.GetComponent<TextMeshProUGUI>();
            text.font = playerListLabel.font;
            text.fontSize = 24f;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;
            text.text = label;
            text.raycastTarget = false;
            return hintObject;
        }

        private GameObject CreateButton(string objectName, Transform parent, string label, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var rect = buttonObject.GetComponent<RectTransform>();
            rect.sizeDelta = size;

            var image = buttonObject.GetComponent<Image>();
            image.color = new Color(.12f, .18f, .24f, .98f);
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);

            var textObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(buttonObject.transform, false);
            StretchToParent(textObject.GetComponent<RectTransform>());
            var text = textObject.GetComponent<TextMeshProUGUI>();
            text.font = playerListLabel.font;
            text.fontSize = 24f;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;
            text.text = label;
            text.raycastTarget = false;
            return buttonObject;
        }

        private static void StretchToParent(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void ShowHostDisconnected()
        {
            hostDisconnectedPanel.SetActive(true);
            GameplayInputBlocker.SetBlocked(hostDisconnectedPanel, true);
        }
    }
}
