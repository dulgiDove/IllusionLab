using System;
using System.Collections.Generic;
using System.Text;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IllusionGame.Networking
{
    [RequireComponent(typeof(NetworkManager), typeof(UnityTransport))]
    public sealed class NetworkSessionManager : MonoBehaviour
    {
        public const int MaxPlayers = 4;
        public const ushort DefaultPort = 7777;
        public const int RoomCodeLength = 6;
        private const string RoomCodeCharacters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        private const char PayloadSeparator = '|';
        public static NetworkSessionManager Instance { get; private set; }

        public event Action<string> StatusChanged;
        public event Action HostDisconnected;
        public IReadOnlyDictionary<string, SessionPlayerData> SessionPlayers => sessionPlayers;
        public bool GameStarted { get; private set; }
        public string RoomCode { get; private set; } = string.Empty;

        private readonly Dictionary<string, SessionPlayerData> sessionPlayers = new();
        private readonly Dictionary<ulong, string> reconnectIdsByClient = new();
        private NetworkManager manager;
        private UnityTransport transport;
        private bool wasConnected;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            manager = GetComponent<NetworkManager>();
            transport = GetComponent<UnityTransport>();
            manager.ConnectionApprovalCallback = ApproveConnection;
            manager.OnClientConnectedCallback += OnClientConnected;
            manager.OnClientDisconnectCallback += OnClientDisconnected;
        }

        private void OnDestroy()
        {
            if (manager != null)
            {
                manager.OnClientConnectedCallback -= OnClientConnected;
                manager.OnClientDisconnectCallback -= OnClientDisconnected;
            }
            if (Instance == this) Instance = null;
        }

        public bool CreateRoom(string playerName)
        {
            if (manager.IsListening) return false;
            GameStarted = false;
            RoomCode = GenerateRoomCode();
            Debug.Log($"[M2] Generated room code {RoomCode}.");
            manager.NetworkConfig.ConnectionData = EncodePayload(RoomCode, playerName);
            transport.SetConnectionData("127.0.0.1", DefaultPort, "0.0.0.0");
            var started = manager.StartHost();
            if (started) manager.SceneManager.LoadScene("Lobby", LoadSceneMode.Single);
            StatusChanged?.Invoke(started ? "Creating local room..." : "Could not start host.");
            return started;
        }

        public bool JoinRoom(string roomCode, string playerName)
        {
            if (manager.IsListening) return false;
            var normalizedCode = NormalizeRoomCode(roomCode);
            if (!IsValidRoomCode(normalizedCode))
            {
                StatusChanged?.Invoke("Room code must be 6 letters or numbers.");
                return false;
            }
            RoomCode = normalizedCode;
            wasConnected = false;
            manager.NetworkConfig.ConnectionData = EncodePayload(RoomCode, playerName);
            transport.SetConnectionData("127.0.0.1", DefaultPort);
            var started = manager.StartClient();
            StatusChanged?.Invoke(started ? "Joining room..." : "Could not start client.");
            return started;
        }

        public void SetGameStarted()
        {
            if (manager.IsServer) { GameStarted = true; Debug.Log("[M2] Server state changed to Playing; new joins locked."); }
        }

        public SessionPlayerData GetSessionPlayer(ulong clientId)
        {
            return reconnectIdsByClient.TryGetValue(clientId, out var id) && sessionPlayers.TryGetValue(id, out var data) ? data : null;
        }

        public void UpdateSessionName(ulong clientId, string value)
        {
            var data = GetSessionPlayer(clientId);
            if (data != null) data.playerName = value;
        }

        public void ReturnToMainMenu()
        {
            if (manager != null && manager.IsListening) manager.Shutdown();
            GameStarted = false;
            RoomCode = string.Empty;
            SceneManager.LoadScene("MainMenu");
        }

        private void ApproveConnection(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            DecodePayload(request.Payload, request.ClientNetworkId, out var requestedCode, out var name);
            var full = manager.ConnectedClientsIds.Count >= MaxPlayers;
            var correctRoom = string.Equals(requestedCode, RoomCode, StringComparison.Ordinal);
            response.Approved = correctRoom && !GameStarted && !full;
            response.CreatePlayerObject = response.Approved;
            response.Pending = false;
            response.Reason = !correctRoom ? "Room code not found." : GameStarted ? "The game has already started." : full ? "The room is full." : string.Empty;
            Debug.Log($"[M2] Approval client={request.ClientNetworkId} approved={response.Approved} reason='{response.Reason}' connected={manager.ConnectedClientsIds.Count}/{MaxPlayers}");
            if (!response.Approved) return;

            var reconnectId = Guid.NewGuid().ToString("N");
            reconnectIdsByClient[request.ClientNetworkId] = reconnectId;
            sessionPlayers[reconnectId] = new SessionPlayerData
            {
                reconnectId = reconnectId, clientId = request.ClientNetworkId, playerName = name, connected = true
            };
        }

        private void OnClientConnected(ulong clientId)
        {
            if (clientId == manager.LocalClientId) wasConnected = true;
            StatusChanged?.Invoke("Connected.");
            Debug.Log($"[M2] Client connected id={clientId}; local={manager.LocalClientId}; connected={manager.ConnectedClientsIds.Count}/{MaxPlayers}");
        }

        private void OnClientDisconnected(ulong clientId)
        {
            if (manager.IsServer)
            {
                var data = GetSessionPlayer(clientId);
                if (data != null)
                {
                    data.connected = false;
                    data.disconnectedServerTime = manager.ServerTime.Time;
                }
            }
            if (!manager.IsServer && clientId == manager.LocalClientId && wasConnected)
                HostDisconnected?.Invoke();
            else if (!manager.IsServer && clientId == manager.LocalClientId && !string.IsNullOrWhiteSpace(manager.DisconnectReason))
                StatusChanged?.Invoke(manager.DisconnectReason);
            Debug.Log($"[M2] Client disconnected id={clientId}; reason='{manager.DisconnectReason}'");
        }

        public static string NormalizeRoomCode(string roomCode) => roomCode?.Trim().ToUpperInvariant() ?? string.Empty;

        public static bool IsValidRoomCode(string roomCode)
        {
            if (roomCode == null || roomCode.Length != RoomCodeLength) return false;
            for (var i = 0; i < roomCode.Length; i++)
                if (RoomCodeCharacters.IndexOf(roomCode[i]) < 0) return false;
            return true;
        }

        public static string GenerateRoomCode()
        {
            var chars = new char[RoomCodeLength];
            for (var i = 0; i < chars.Length; i++)
                chars[i] = RoomCodeCharacters[UnityEngine.Random.Range(0, RoomCodeCharacters.Length)];
            return new string(chars);
        }

        private static byte[] EncodePayload(string roomCode, string playerName)
        {
            var cleanName = string.IsNullOrWhiteSpace(playerName) ? "Player" : playerName.Trim();
            cleanName = cleanName.Substring(0, Mathf.Min(cleanName.Length, 16));
            return Encoding.UTF8.GetBytes($"{roomCode}{PayloadSeparator}{cleanName}");
        }

        private static void DecodePayload(byte[] payload, ulong clientId, out string roomCode, out string playerName)
        {
            var value = payload == null ? string.Empty : Encoding.UTF8.GetString(payload);
            var separator = value.IndexOf(PayloadSeparator);
            roomCode = separator < 0 ? string.Empty : NormalizeRoomCode(value.Substring(0, separator));
            var name = separator < 0 ? string.Empty : value.Substring(separator + 1).Trim();
            playerName = string.IsNullOrWhiteSpace(name) ? $"Player{clientId + 1:00}" : name.Substring(0, Mathf.Min(name.Length, 16));
        }
    }
}
