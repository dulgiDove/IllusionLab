using System.Linq;
using IllusionGame.Networking;
using IllusionGame.Player;
using TMPro;
using Unity.Netcode;
using UnityEngine;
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

        private void Awake() => Instance = this;
        private void Start()
        {
            roomCodeLabel.text = $"ROOM CODE : {NetworkSessionManager.Instance?.RoomCode ?? string.Empty}";
            lobbyState.IsPlaying.OnValueChanged += OnGameStateChanged;
            NetworkLobbyPlayer.PlayersChanged += RefreshPlayers;
            NetworkSessionManager.Instance.HostDisconnected += ShowHostDisconnected;
            RefreshPlayers();
            OnGameStateChanged(false, lobbyState.IsPlaying.Value);
        }

        private void OnDestroy()
        {
            GameplayInputBlocker.SetBlocked(namePanel, false);
            GameplayInputBlocker.SetBlocked(hostDisconnectedPanel, false);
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

        private void RefreshPlayers()
        {
            var players = FindObjectsByType<NetworkLobbyPlayer>(FindObjectsSortMode.None).OrderBy(p => p.OwnerClientId).ToArray();
            playerCountLabel.text = $"Players {players.Length} / {NetworkSessionManager.MaxPlayers}";
            playerListLabel.text = string.Join("\n", players.Select(p => p.PlayerName.Value.ToString()));
        }

        private void OnGameStateChanged(bool previous, bool playing)
        {
            sessionStatusUI.SetActive(!playing);
            gameStateLabel.text = playing ? "PLAYING - NEW JOINS LOCKED" : "WAITING FOR PLAYERS";
            playerListPanel.SetActive(!playing);
        }

        private void ShowHostDisconnected()
        {
            hostDisconnectedPanel.SetActive(true);
            GameplayInputBlocker.SetBlocked(hostDisconnectedPanel, true);
        }
    }
}
