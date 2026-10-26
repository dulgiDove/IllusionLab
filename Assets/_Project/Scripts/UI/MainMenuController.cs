using TMPro;
using UnityEngine;

namespace IllusionGame.UI
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private PanelStackController panelStack;
        [SerializeField] private GameObject gameStartPanel;
        [SerializeField] private GameObject collectionPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject exitPanel;
        [SerializeField] private TMP_Text placeholderMessage;

        public void OpenGameStart() => panelStack.Open(gameStartPanel);
        public void OpenCollection() => panelStack.Open(collectionPanel);
        public void OpenSettings() => panelStack.Open(settingsPanel);
        public void OpenExitConfirmation() => panelStack.Open(exitPanel);
        public void CloseGameStart() => panelStack.Close(gameStartPanel);
        public void CloseCollection() => panelStack.Close(collectionPanel);
        public void CloseSettings() => panelStack.Close(settingsPanel);
        public void CloseExitConfirmation() => panelStack.Close(exitPanel);

        public void ShowCreateRoomPlaceholder()
        {
            ShowPlaceholder("Create Room networking will be added in Milestone 2.");
        }

        public void ShowJoinRoomPlaceholder()
        {
            ShowPlaceholder("Join Room networking will be added in Milestone 2.");
        }

        public void ConfirmExit()
        {
#if UNITY_EDITOR
            Debug.Log("Exit confirmed. Application.Quit is suppressed while running in the Unity Editor.");
            CloseExitConfirmation();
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
