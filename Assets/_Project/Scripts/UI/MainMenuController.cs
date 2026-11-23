using TMPro;
using UnityEngine;
using IllusionGame.Networking;

namespace IllusionGame.UI
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private PanelStackController panelStack;
        [SerializeField] private GameObject gameStartPanel;
        [SerializeField] private GameObject joinRoomPanel;
        [SerializeField] private GameObject collectionPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject exitPanel;
        [SerializeField] private TMP_Text placeholderMessage;
        [SerializeField] private TMP_InputField roomCodeInput;
        [SerializeField] private NetworkSessionManager networkSession;

        public void OpenGameStart() => panelStack.Open(gameStartPanel);
        public void OpenCollection() => panelStack.Open(collectionPanel);
        public void OpenSettings() => panelStack.Open(settingsPanel);
        public void OpenExitConfirmation() => panelStack.Open(exitPanel);
        public void CloseGameStart() => panelStack.Close(gameStartPanel);
        public void CloseJoinRoom() => panelStack.Close(joinRoomPanel);
        public void CloseCollection() => panelStack.Close(collectionPanel);
        public void CloseSettings() => panelStack.Close(settingsPanel);
        public void CloseExitConfirmation() => panelStack.Close(exitPanel);

        private void Start()
        {
            networkSession = NetworkSessionManager.Instance;

            if (networkSession != null)
                networkSession.StatusChanged += ShowPlaceholder;
        }

        private void OnDestroy()
        {
            if (networkSession != null) networkSession.StatusChanged -= ShowPlaceholder;
        }

        public void ShowCreateRoomPlaceholder()
        {
            var session = NetworkSessionManager.Instance;

            if (session == null)
            {
                Debug.LogError("[MainMenu] NetworkSessionManager.Instance is missing.");
                return;
            }

            session.CreateRoom("Player");
        }

        public void ShowJoinRoomPlaceholder()
        {
            ShowPlaceholder(string.Empty);
            if (roomCodeInput != null) roomCodeInput.text = string.Empty;
            panelStack.Open(joinRoomPanel);
            roomCodeInput?.ActivateInputField();
        }

        public void SubmitJoinRoom()
        {
            var normalizedCode =
                NetworkSessionManager.NormalizeRoomCode(
                    roomCodeInput == null
                        ? string.Empty
                        : roomCodeInput.text);

            if (roomCodeInput != null)
                roomCodeInput.text = normalizedCode;

            var session = NetworkSessionManager.Instance;

            if (session == null)
            {
                Debug.LogError("[MainMenu] NetworkSessionManager.Instance is missing.");
                return;
            }

            session.JoinRoom(normalizedCode, "Player");
        }

        public void ConfirmExit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void ShowPlaceholder(string message)
        {
            if (placeholderMessage != null)
                placeholderMessage.text = message;
        }
    }
}
