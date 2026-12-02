using System;
using System.Collections.Generic;
using System.Collections;
using System.Text;
using System.Threading.Tasks;
using IllusionGame.Map;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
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
        public const double ReconnectWindowSeconds = 180d;
        private const string RoomCodeCharacters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        private const char PayloadSeparator = '|';
        private const string ReconnectIdKeyPrefix = "IllusionGame.ReconnectId.";
        private const string MultiplayerSessionIdKeyPrefix = "IllusionGame.MultiplayerSessionId.";
        public static NetworkSessionManager Instance { get; private set; }

        public event Action<string> StatusChanged;
        public event Action HostDisconnected;
        public IReadOnlyDictionary<string, SessionPlayerData> SessionPlayers => sessionPlayers;
        public bool GameStarted { get; private set; }
        public string RoomCode { get; private set; } = string.Empty;

        private readonly Dictionary<string, SessionPlayerData> sessionPlayers = new();
        private readonly Dictionary<ulong, string> reconnectIdsByClient = new();
        private readonly HashSet<string> expiredReconnectIds = new();
        private readonly HashSet<ulong> reconnectingClients = new();
        private readonly Dictionary<string, string> localReconnectIds = new();
        private NetworkManager manager;
        private ISession multiplayerSession;
        private Task servicesInitializationTask;
        private bool wasConnected;
        private int nextSessionOrder;
        private bool sessionEnding;
        private bool connectionOperationInProgress;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            manager = GetComponent<NetworkManager>();
            manager.ConnectionApprovalCallback = ApproveConnection;
            manager.OnClientConnectedCallback += OnClientConnected;
            manager.OnClientDisconnectCallback += OnClientDisconnected;
            StartCoroutine(ServerReconnectExpiryLoop());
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
            if (manager.IsListening || connectionOperationInProgress) return false;
            CreateRoomAsync(playerName);
            return true;
        }

        public bool JoinRoom(string roomCode, string playerName)
        {
            if (manager.IsListening || connectionOperationInProgress) return false;
            var normalizedCode = NormalizeRoomCode(roomCode);
            if (!IsValidRoomCode(normalizedCode))
            {
                StatusChanged?.Invoke("Room code must be 6 letters or numbers.");
                return false;
            }
            JoinRoomAsync(normalizedCode, playerName);
            return true;
        }

        private async void CreateRoomAsync(string playerName)
        {
            connectionOperationInProgress = true;
            ResetRuntimeSessionState();
            manager.NetworkConfig.ConnectionData = EncodePayload(string.Empty, playerName, string.Empty);
            StatusChanged?.Invoke("Creating room...");

            try
            {
                await EnsureServicesReadyAsync();
                var options = new SessionOptions
                {
                    MaxPlayers = MaxPlayers,
                    IsPrivate = true,
                    Name = $"Illusion Game {DateTime.UtcNow:yyyyMMddHHmmss}"
                }.WithRelayNetwork();

                multiplayerSession = await MultiplayerService.Instance.CreateSessionAsync(options);
                RoomCode = NormalizeRoomCode(multiplayerSession.Code);
                Debug.Log($"[MPS] Relay-backed session created id={multiplayerSession.Id} code={RoomCode} players={multiplayerSession.PlayerCount}/{multiplayerSession.MaxPlayers}.");
                manager.SceneManager.LoadScene("Lobby", LoadSceneMode.Single);
                StatusChanged?.Invoke("Connected.");
            }
            catch (Exception exception)
            {
                await CleanupFailedConnectionAsync();
                ReportConnectionFailure(GetCreateFailureMessage(exception), exception);
            }
            finally
            {
                connectionOperationInProgress = false;
            }
        }

        private async void JoinRoomAsync(string roomCode, string playerName)
        {
            connectionOperationInProgress = true;
            RoomCode = roomCode;
            wasConnected = false;
            var reconnectId = LoadReconnectId(RoomCode);
            manager.NetworkConfig.ConnectionData = EncodePayload(RoomCode, playerName, reconnectId);
            StatusChanged?.Invoke("Joining room...");

            try
            {
                await EnsureServicesReadyAsync();
                if (multiplayerSession != null &&
                    string.Equals(NormalizeRoomCode(multiplayerSession.Code), RoomCode, StringComparison.Ordinal) &&
                    multiplayerSession.State == SessionState.Disconnected)
                {
                    await multiplayerSession.ReconnectAsync();
                }
                else if (!string.IsNullOrWhiteSpace(reconnectId) && TryLoadMultiplayerSessionId(RoomCode, out var sessionId))
                {
                    try
                    {
                        multiplayerSession = await MultiplayerService.Instance.ReconnectToSessionAsync(sessionId);
                    }
                    catch (SessionException reconnectException) when (
                        reconnectException.Error is SessionError.SessionNotFound or SessionError.SessionDeleted or SessionError.NotInLobby)
                    {
                        ClearMultiplayerSessionId(RoomCode);
                        multiplayerSession = await MultiplayerService.Instance.JoinSessionByCodeAsync(RoomCode);
                    }
                }
                else
                {
                    multiplayerSession = await MultiplayerService.Instance.JoinSessionByCodeAsync(RoomCode);
                }

                StoreMultiplayerSessionId(RoomCode, multiplayerSession.Id);
                Debug.Log($"[MPS] Joined Relay-backed session id={multiplayerSession.Id} code={multiplayerSession.Code} players={multiplayerSession.PlayerCount}/{multiplayerSession.MaxPlayers}.");
                StatusChanged?.Invoke("Connected.");
            }
            catch (Exception exception)
            {
                await CleanupFailedConnectionAsync();
                ReportConnectionFailure(GetJoinFailureMessage(exception), exception);
            }
            finally
            {
                connectionOperationInProgress = false;
            }
        }

        private async Task EnsureServicesReadyAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                var initializationOptions = new InitializationOptions();
                var commandLineArguments = Environment.GetCommandLineArgs();
                if (Array.IndexOf(commandLineArguments, "-m2host") >= 0) initializationOptions.SetProfile("illusion-validation-host");
                else if (Array.IndexOf(commandLineArguments, "-m2client") >= 0) initializationOptions.SetProfile("illusion-validation-client");
                servicesInitializationTask ??= UnityServices.InitializeAsync(initializationOptions);
                try { await servicesInitializationTask; }
                catch { servicesInitializationTask = null; throw; }
            }

            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        public void SetGameStarted()
        {
            if (!manager.IsServer) return;
            SyncSessionNamesFromLobbyPlayers();
            GameStarted = true;
            LockMultiplayerSessionAsync();
            Debug.Log("[M2] Server state changed to Playing; new joins locked.");
        }

        private void SyncSessionNamesFromLobbyPlayers()
        {
            foreach (var client in manager.ConnectedClientsList)
            {
                var lobbyPlayer = client.PlayerObject != null
                    ? client.PlayerObject.GetComponent<NetworkLobbyPlayer>()
                    : null;
                var currentName = lobbyPlayer?.PlayerName.Value.ToString();
                if (string.IsNullOrWhiteSpace(currentName)) continue;

                var data = GetSessionPlayer(client.ClientId);
                if (data != null) data.playerName = currentName;
            }
        }

        private async void LockMultiplayerSessionAsync()
        {
            if (multiplayerSession is not IHostSession hostSession) return;
            try
            {
                hostSession.IsLocked = true;
                await hostSession.SavePropertiesAsync();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[MPS] Could not lock the service session; NGO approval remains locked: {exception}");
            }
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

        public void StoreLocalReconnectId(string reconnectId)
        {
            if (string.IsNullOrWhiteSpace(RoomCode) || string.IsNullOrWhiteSpace(reconnectId)) return;
            localReconnectIds[RoomCode] = reconnectId;
            try
            {
                PlayerPrefs.SetString(ReconnectIdKeyPrefix + RoomCode, reconnectId);
                PlayerPrefs.Save();
                Debug.Log($"[RECONNECT] Client retained reconnect identity for room={RoomCode}.");
            }
            catch (PlayerPrefsException exception)
            {
                Debug.LogWarning($"[RECONNECT] Could not persist reconnect identity on this platform: {exception.Message}");
            }
        }

        public void ReturnToMainMenu()
        {
            StartCoroutine(ReturnToMainMenuLocal());
        }

        public void BeginSynchronizedReturn()
        {
            if (sessionEnding) return;
            sessionEnding = true;
            StartCoroutine(ReturnToMainMenuLocal());
        }

        private IEnumerator ReturnToMainMenuLocal()
        {
            var task = LeaveSessionAndReturnAsync();
            while (!task.IsCompleted) yield return null;
        }

        private async Task LeaveSessionAndReturnAsync()
        {
            var leavingRoomCode = RoomCode;
            if (!string.IsNullOrWhiteSpace(leavingRoomCode))
            {
                ClearLocalReconnectId(leavingRoomCode);
                ClearMultiplayerSessionId(leavingRoomCode);
            }

            await Task.Delay(250);
            try
            {
                if (multiplayerSession is IHostSession hostSession)
                    await hostSession.DeleteAsync();
                else if (multiplayerSession != null)
                    await multiplayerSession.LeaveAsync();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[MPS] Session cleanup failed; falling back to NGO shutdown: {exception}");
            }
            finally
            {
                multiplayerSession = null;
            }

            if (manager != null && manager.IsListening) manager.Shutdown();
            while (manager != null && manager.ShutdownInProgress) await Task.Yield();
            ResetRuntimeSessionState();
            SceneManager.LoadScene("MainMenu");
        }

        private void ResetRuntimeSessionState()
        {
            sessionPlayers.Clear(); reconnectIdsByClient.Clear(); expiredReconnectIds.Clear(); reconnectingClients.Clear();
            nextSessionOrder = 0; sessionEnding = false; GameStarted = false; RoomCode = string.Empty; wasConnected = false;
        }

        private void ClearLocalReconnectId(string roomCode)
        {
            localReconnectIds.Remove(roomCode);
            try { PlayerPrefs.DeleteKey(ReconnectIdKeyPrefix + roomCode); PlayerPrefs.Save(); }
            catch (PlayerPrefsException exception) { Debug.LogWarning($"[M5] Could not clear reconnect identity: {exception.Message}"); }
        }

        private static void StoreMultiplayerSessionId(string roomCode, string sessionId)
        {
            if (string.IsNullOrWhiteSpace(roomCode) || string.IsNullOrWhiteSpace(sessionId)) return;
            try { PlayerPrefs.SetString(MultiplayerSessionIdKeyPrefix + roomCode, sessionId); PlayerPrefs.Save(); }
            catch (PlayerPrefsException exception) { Debug.LogWarning($"[MPS] Could not persist session identity: {exception.Message}"); }
        }

        private static bool TryLoadMultiplayerSessionId(string roomCode, out string sessionId)
        {
            try { sessionId = PlayerPrefs.GetString(MultiplayerSessionIdKeyPrefix + roomCode, string.Empty); }
            catch (PlayerPrefsException) { sessionId = string.Empty; }
            return !string.IsNullOrWhiteSpace(sessionId);
        }

        private static void ClearMultiplayerSessionId(string roomCode)
        {
            try { PlayerPrefs.DeleteKey(MultiplayerSessionIdKeyPrefix + roomCode); PlayerPrefs.Save(); }
            catch (PlayerPrefsException exception) { Debug.LogWarning($"[MPS] Could not clear session identity: {exception.Message}"); }
        }

        private void ApproveConnection(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            DecodePayload(request.Payload, request.ClientNetworkId, out _, out var name, out var requestedReconnectId);
            var reservedSlots = CountReservedPlayerSlots();
            var full = reservedSlots >= MaxPlayers;
            SessionPlayerData reconnectData = null;
            var validReconnect = !sessionEnding && TryGetReconnectSession(requestedReconnectId, out reconnectData);
            response.Approved = !sessionEnding && (validReconnect || (!GameStarted && !full));
            response.CreatePlayerObject = response.Approved;
            response.Pending = false;
            response.Reason = GameStarted && expiredReconnectIds.Contains(requestedReconnectId) ? "Reconnect window expired."
                : GameStarted && !validReconnect ? "The game has already started."
                : full && !validReconnect ? "The room is full." : string.Empty;
            Debug.Log($"[M2] Approval client={request.ClientNetworkId} approved={response.Approved} reconnect={validReconnect} reason='{response.Reason}' connected={manager.ConnectedClientsIds.Count}/{MaxPlayers}");
            if (!response.Approved) return;

            var reconnectId = validReconnect ? reconnectData.reconnectId : Guid.NewGuid().ToString("N");
            reconnectIdsByClient[request.ClientNetworkId] = reconnectId;
            if (validReconnect)
            {
                var previousClientId = reconnectData.clientId;
                reconnectIdsByClient.Remove(reconnectData.clientId);
                reconnectIdsByClient[request.ClientNetworkId] = reconnectId;
                reconnectData.clientId = request.ClientNetworkId;
                reconnectData.connected = true;
                reconnectData.disconnectedServerTime = 0d;
                reconnectingClients.Add(request.ClientNetworkId);
                Debug.Log($"[RECONNECT] Rebound session={reconnectId} oldClient={previousClientId} newClient={request.ClientNetworkId} name='{reconnectData.playerName}' score={reconnectData.score} answer={reconnectData.currentAnswer} submitted={reconnectData.hasSubmittedAnswer}.");
            }
            else
            {
                sessionPlayers[reconnectId] = new SessionPlayerData
                {
                    reconnectId = reconnectId, clientId = request.ClientNetworkId, playerName = name, connected = true,
                    sessionOrder = nextSessionOrder++
                };
            }
        }

        private int CountReservedPlayerSlots()
        {
            if (!manager.IsServer)
                return manager.ConnectedClientsIds.Count;

            var now = manager.ServerTime.Time;
            var count = 0;

            foreach (var data in sessionPlayers.Values)
            {
                if (data.connected)
                {
                    count++;
                    continue;
                }

                if (now - data.disconnectedServerTime <= ReconnectWindowSeconds)
                {
                    count++;
                }
            }

            return count;
        }

        private void OnClientConnected(ulong clientId)
        {
            if (clientId == manager.LocalClientId) wasConnected = true;
            StatusChanged?.Invoke("Connected.");
            Debug.Log($"[M2] Client connected id={clientId}; local={manager.LocalClientId}; connected={manager.ConnectedClientsIds.Count}/{MaxPlayers}");
            if (manager.IsServer) StartCoroutine(ServerFinishClientConnection(clientId));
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
                reconnectingClients.Remove(clientId);
                FindFirstObjectByType<MapTransitionNetworkState>()?.ServerHandleClientDisconnected(clientId);
                FindFirstObjectByType<StageQuestionNetworkState>()?.ServerHandleConnectionChanged();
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

        private static byte[] EncodePayload(string roomCode, string playerName, string reconnectId)
        {
            var cleanName = string.IsNullOrWhiteSpace(playerName) ? "Player" : playerName.Trim();
            cleanName = cleanName.Substring(0, Mathf.Min(cleanName.Length, 16));
            return Encoding.UTF8.GetBytes($"{roomCode}{PayloadSeparator}{cleanName}{PayloadSeparator}{reconnectId ?? string.Empty}");
        }

        private static void DecodePayload(byte[] payload, ulong clientId, out string roomCode, out string playerName, out string reconnectId)
        {
            var value = payload == null ? string.Empty : Encoding.UTF8.GetString(payload);
            var fields = value.Split(PayloadSeparator);
            roomCode = fields.Length < 2 ? string.Empty : NormalizeRoomCode(fields[0]);
            var name = fields.Length < 2 ? string.Empty : fields[1].Trim();
            reconnectId = fields.Length < 3 ? string.Empty : fields[2].Trim();
            playerName = string.IsNullOrWhiteSpace(name) ? $"Player{clientId + 1:00}" : name.Substring(0, Mathf.Min(name.Length, 16));
        }

        private string LoadReconnectId(string roomCode)
        {
            if (localReconnectIds.TryGetValue(roomCode, out var cached)) return cached;
            try { return PlayerPrefs.GetString(ReconnectIdKeyPrefix + roomCode, string.Empty); }
            catch (PlayerPrefsException) { return string.Empty; }
        }

        private async Task CleanupFailedConnectionAsync()
        {
            try
            {
                if (multiplayerSession != null)
                    await multiplayerSession.LeaveAsync();
            }
            catch (Exception cleanupException)
            {
                Debug.LogWarning($"[MPS] Failed-operation cleanup also failed: {cleanupException}");
            }
            finally
            {
                multiplayerSession = null;
            }

            if (manager != null && manager.IsListening) manager.Shutdown();
            RoomCode = string.Empty;
            wasConnected = false;
        }

        private void ReportConnectionFailure(string playerMessage, Exception exception)
        {
            Debug.LogError($"[MPS] {playerMessage} {exception}");
            StatusChanged?.Invoke(playerMessage);
        }

        private static string GetJoinFailureMessage(Exception exception)
        {
            if (exception is ServicesInitializationException)
                return "Multiplayer Services could not initialize.";
            if (exception is AuthenticationException)
                return "Could not sign in to Multiplayer Services.";
            if (exception is SessionException sessionException)
            {
                if (sessionException.Message.IndexOf("full", StringComparison.OrdinalIgnoreCase) >= 0)
                    return "The room is full.";
                return sessionException.Error switch
                {
                    SessionError.SessionNotFound or SessionError.SessionDeleted or SessionError.InvalidSessionIdentifier or SessionError.InvalidParameter => "Room code is invalid or expired.",
                    SessionError.InvalidOperation or SessionError.SessionConflict => "Could not join this room right now.",
                    SessionError.NetworkManagerStartFailed or SessionError.NetworkSetupFailed or SessionError.TransportInvalid => "Could not connect through Relay.",
                    SessionError.NotAuthorized => "Could not authenticate with Multiplayer Services.",
                    _ => "Could not join room."
                };
            }

            return "Could not join room. Check your internet connection.";
        }

        private static string GetCreateFailureMessage(Exception exception)
        {
            if (exception is ServicesInitializationException)
                return "Multiplayer Services could not initialize.";
            if (exception is AuthenticationException)
                return "Could not sign in to Multiplayer Services.";
            if (exception is SessionException sessionException &&
                sessionException.Error is SessionError.NetworkManagerStartFailed or SessionError.NetworkSetupFailed or SessionError.TransportInvalid)
                return "Could not create the Relay connection.";
            return "Could not create room. Check your internet connection.";
        }

        private bool TryGetReconnectSession(string reconnectId, out SessionPlayerData data)
        {
            data = null;
            if (string.IsNullOrWhiteSpace(reconnectId) || !sessionPlayers.TryGetValue(reconnectId, out var candidate) || candidate.connected)
                return false;
            if (manager.ServerTime.Time - candidate.disconnectedServerTime > ReconnectWindowSeconds)
            {
                ExpireReconnectSession(reconnectId, candidate);
                return false;
            }
            data = candidate;
            return true;
        }

        private IEnumerator ServerFinishClientConnection(ulong clientId)
        {
            var timeout = Time.realtimeSinceStartup + 5f;
            while (manager.IsServer && manager.ConnectedClients.TryGetValue(clientId, out var client) &&
                   client.PlayerObject == null && Time.realtimeSinceStartup < timeout)
                yield return null;
            if (!manager.IsServer || !manager.ConnectedClients.TryGetValue(clientId, out var connectedClient) || connectedClient.PlayerObject == null)
                yield break;

            var data = GetSessionPlayer(clientId);
            var player = connectedClient.PlayerObject.GetComponent<NetworkLobbyPlayer>();
            player?.ServerDeliverReconnectId(data?.reconnectId);
            if (reconnectingClients.Remove(clientId))
                FindFirstObjectByType<MapTransitionNetworkState>()?.ServerHandleClientReconnected(clientId);
            FindFirstObjectByType<StageQuestionNetworkState>()?.ServerHandleConnectionChanged();
        }

        private IEnumerator ServerReconnectExpiryLoop()
        {
            var wait = new WaitForSecondsRealtime(5f);
            while (true)
            {
                yield return wait;
                if (!manager.IsServer) continue;
                var now = manager.ServerTime.Time;
                var expired = new List<KeyValuePair<string, SessionPlayerData>>();
                foreach (var pair in sessionPlayers)
                    if (!pair.Value.connected && now - pair.Value.disconnectedServerTime > ReconnectWindowSeconds)
                        expired.Add(pair);
                foreach (var pair in expired) ExpireReconnectSession(pair.Key, pair.Value);
            }
        }

        private void ExpireReconnectSession(string reconnectId, SessionPlayerData data)
        {
            sessionPlayers.Remove(reconnectId);
            reconnectIdsByClient.Remove(data.clientId);
            expiredReconnectIds.Add(reconnectId);
            Debug.Log($"[RECONNECT] Session expired reconnectId={reconnectId} serverNow={manager.ServerTime.Time:F3}.");
        }
    }
}
