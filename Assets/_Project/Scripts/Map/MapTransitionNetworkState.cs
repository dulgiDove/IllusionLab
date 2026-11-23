using System.Collections;
using System.Collections.Generic;
using System.Linq;
using IllusionGame.Networking;
using Unity.Netcode;
using UnityEngine;

namespace IllusionGame.Map
{
    public sealed class MapTransitionNetworkState : NetworkBehaviour
    {
        public const double EntryTimeoutSeconds = 60d;
        [SerializeField] private MapRegistry registry;
        [SerializeField] private NetworkDoorView lobbyDoor;
        [SerializeField] private Transform lobbyConnectionPoint;

        public readonly NetworkVariable<int> CurrentMapId = new((int)MapId.None);
        public readonly NetworkVariable<int> PreviousMapId = new((int)MapId.None);
        public readonly NetworkVariable<int> CurrentMapSequence = new(-1);
        public readonly NetworkVariable<int> ActiveDoorSourceMapId = new((int)MapId.None);
        public readonly NetworkVariable<NetworkDoorState> DoorState = new(NetworkDoorState.Closed);
        public readonly NetworkVariable<StageState> CurrentStageState = new(StageState.Entering);
        public readonly NetworkVariable<double> EntryDeadlineServerTime = new(0d);
        public readonly NetworkVariable<GamePhase> Phase = new(GamePhase.Playing);
        public readonly NetworkVariable<bool> EndGameExitOpen = new(false);
        public NetworkList<ulong> EnteredClientIds { get; private set; }

        private readonly Dictionary<MapId, MapModule> spawnedModules = new();
        private Transform rearSealRoot;
        private GameObject activeRearSeal;
        private bool transitionInProgress;
        private bool previousMapCleanupPending;
        private bool returnInProgress;
        public GameObject ActiveRearSeal => activeRearSeal;

        private void Awake() => EnteredClientIds = new NetworkList<ulong>();

        public override void OnNetworkSpawn()
        {
            CurrentMapId.OnValueChanged += OnMapStateChanged;
            PreviousMapId.OnValueChanged += OnPreviousMapChanged;
            CurrentMapSequence.OnValueChanged += OnSequenceChanged;
            lobbyDoor?.Bind(this, MapId.None);
            SyncLocalMaps();
        }

        public override void OnNetworkDespawn()
        {
            CurrentMapId.OnValueChanged -= OnMapStateChanged;
            PreviousMapId.OnValueChanged -= OnPreviousMapChanged;
            CurrentMapSequence.OnValueChanged -= OnSequenceChanged;
            foreach (var module in spawnedModules.Values) if (module != null) Destroy(module.gameObject);
            spawnedModules.Clear();
            if (activeRearSeal != null) Destroy(activeRearSeal);
            if (rearSealRoot != null) Destroy(rearSealRoot.gameObject);
        }

        private void Update()
        {
            if (!IsServer || !transitionInProgress || DoorState.Value != NetworkDoorState.Open) return;
            if (NetworkManager.ServerTime.Time >= EntryDeadlineServerTime.Value) ForceRemainingPlayersAndComplete();
        }

        public void ServerStartFirstMap()
        {
            if (!IsServer || CurrentMapId.Value != (int)MapId.None || transitionInProgress) return;
            Phase.Value = GamePhase.Playing;
            BeginTransition(registry.GetMapAtSequence(0), MapId.None, 0);
        }

        public bool IsFinalSequence(int sequence) => registry != null && registry.IsFinalSequence(sequence);

        public void RequestNextStage(MapId sourceMapId)
        {
            if (!IsHost) return;
            RequestNextStageRpc((int)sourceMapId);
        }

        [Rpc(SendTo.Server)]
        private void RequestNextStageRpc(int requestedSourceMapId, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != NetworkManager.ServerClientId || transitionInProgress || Phase.Value != GamePhase.Playing) return;
            if (requestedSourceMapId != CurrentMapId.Value || CurrentStageState.Value != StageState.Completed) return;
            if (IsFinalSequence(CurrentMapSequence.Value)) return;
            var next = registry.GetMapAtSequence(CurrentMapSequence.Value + 1);
            if (next == MapId.None) return;
            BeginTransition(next, (MapId)CurrentMapId.Value, CurrentMapSequence.Value + 1);
        }

        public void RequestOpenEndGame(MapId sourceMapId)
        {
            if (IsHost) RequestOpenEndGameRpc((int)sourceMapId);
        }

        [Rpc(SendTo.Server)]
        private void RequestOpenEndGameRpc(int requestedSourceMapId, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != NetworkManager.ServerClientId || Phase.Value != GamePhase.Playing || EndGameExitOpen.Value) return;
            if (requestedSourceMapId != CurrentMapId.Value || CurrentStageState.Value != StageState.Completed || !IsFinalSequence(CurrentMapSequence.Value)) return;
            EndGameExitOpen.Value = true;
            Debug.Log($"[M5] EndGame exit opened map={(MapId)CurrentMapId.Value} sequence={CurrentMapSequence.Value}.");
        }

        public void ServerTryEnterEndGame(MapId sourceMapId, ulong clientId)
        {
            if (!IsServer || clientId != NetworkManager.ServerClientId || Phase.Value != GamePhase.Playing || !EndGameExitOpen.Value) return;
            if ((int)sourceMapId != CurrentMapId.Value || CurrentStageState.Value != StageState.Completed || !IsFinalSequence(CurrentMapSequence.Value)) return;
            Phase.Value = GamePhase.Results;
            EndGameExitOpen.Value = false;
            transitionInProgress = false;
            DoorState.Value = NetworkDoorState.Closed;
            EntryDeadlineServerTime.Value = 0d;
            FindFirstObjectByType<StageQuestionNetworkState>()?.ServerFreezeResults();
            Debug.Log("[M5] Authoritative Results phase entered.");
        }

        public void RequestReturnToMainMenu()
        {
            if (IsHost) RequestReturnToMainMenuRpc();
        }

        [Rpc(SendTo.Server)]
        private void RequestReturnToMainMenuRpc(RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != NetworkManager.ServerClientId || Phase.Value != GamePhase.Results || returnInProgress) return;
            returnInProgress = true;
            ReturnToMainMenuRpc();
        }

        [Rpc(SendTo.Everyone)]
        private void ReturnToMainMenuRpc()
        {
            NetworkSessionManager.Instance?.BeginSynchronizedReturn();
        }

        public void ServerRecordEntry(MapId mapId, ulong clientId, bool evaluateCompletion = true)
        {
            if (!IsServer || CurrentMapId.Value != (int)mapId) return;
            if (!NetworkManager.ConnectedClientsIds.Contains(clientId) ||
                EnteredClientIds.Contains(clientId))
                return;

            EnteredClientIds.Add(clientId);

            Debug.Log(
                $"[M3] Entry map={mapId} client={clientId} " +
                $"count={EnteredClientIds.Count}/{NetworkManager.ConnectedClientsIds.Count}"
            );

            if (evaluateCompletion && AllConnectedPlayersEntered())
                CompleteEntryTransition(false);
        }

        public void ServerHandleClientDisconnected(ulong clientId)
        {
            if (!IsServer) return;
            if (EnteredClientIds.Contains(clientId)) EnteredClientIds.Remove(clientId);
            Debug.Log($"[M3] Disconnect removed entry client={clientId} transition={transitionInProgress}.");
            if (transitionInProgress && AllConnectedPlayersEntered(clientId)) CompleteEntryTransition(false);
        }

        public void ServerHandleClientReconnected(ulong clientId)
        {
            if (!IsServer || CurrentMapId.Value == (int)MapId.None) return;
            if (Phase.Value == GamePhase.Results)
            {
                FindFirstObjectByType<StageQuestionNetworkState>()?.ServerHandleConnectionChanged();
                Debug.Log($"[M5] Results reconnect restored client={clientId} without gameplay progression.");
                return;
            }
            var module = spawnedModules.GetValueOrDefault((MapId)CurrentMapId.Value);
            if (module == null || !NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null) return;
            client.PlayerObject.GetComponent<NetworkLobbyPlayer>()?.ServerForceMove(module.ForceMovePoint.position);
            ServerRecordEntry((MapId)CurrentMapId.Value, clientId);
            Debug.Log($"[RECONNECT] Forced client={clientId} into current map={(MapId)CurrentMapId.Value} sequence={CurrentMapSequence.Value} stage={CurrentStageState.Value}.");
        }

        private void BeginTransition(MapId next, MapId source, int sequence)
        {
            transitionInProgress = true;
            EndGameExitOpen.Value = false;
            EnteredClientIds.Clear();
            PreviousMapId.Value = (int)source;
            CurrentMapSequence.Value = sequence;
            CurrentMapId.Value = (int)next;
            ActiveDoorSourceMapId.Value = (int)source;
            CurrentStageState.Value = StageState.Entering;
            EntryDeadlineServerTime.Value = 0d;
            DoorState.Value = NetworkDoorState.Loading;
            Debug.Log($"[M3] Preparing map={next} sequence={sequence} source={source}; door closed/red.");
            StartCoroutine(ServerFinishPreparation(next));
        }

        private IEnumerator ServerFinishPreparation(MapId expected)
        {
            yield return null;
            yield return null;
            if (!IsServer || CurrentMapId.Value != (int)expected) yield break;
            DoorState.Value = NetworkDoorState.Open;
            EntryDeadlineServerTime.Value = NetworkManager.ServerTime.Time + EntryTimeoutSeconds;
            Debug.Log($"[M3] Map ready={expected}; door open/green deadline={EntryDeadlineServerTime.Value:F3} serverNow={NetworkManager.ServerTime.Time:F3}");
        }

        private void ForceRemainingPlayersAndComplete()
        {
            var module = spawnedModules.GetValueOrDefault((MapId)CurrentMapId.Value);
            if (module == null) return;
            foreach (var clientId in NetworkManager.ConnectedClientsIds.ToArray())
            {
                if (EnteredClientIds.Contains(clientId)) continue;
                if (NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) && client.PlayerObject != null)
                {
                    var player = client.PlayerObject.GetComponent<NetworkLobbyPlayer>();
                    player?.ServerForceMove(module.ForceMovePoint.position);
                    ServerRecordEntry((MapId)CurrentMapId.Value, clientId, false);
                    Debug.Log($"[M3] Timeout force-moved client={clientId} to {module.ForceMovePoint.position}.");
                }
            }
            CompleteEntryTransition(true);
        }

        private void CompleteEntryTransition(bool forced)
        {
            if (!transitionInProgress) return;
            transitionInProgress = false;
            DoorState.Value = NetworkDoorState.Closed;
            EntryDeadlineServerTime.Value = 0d;
            CurrentStageState.Value = StageState.Question;
            FindFirstObjectByType<StageQuestionNetworkState>()?.ServerBeginQuestion(CurrentMapSequence.Value, (MapId)CurrentMapId.Value);
            var previousMapId = (MapId)PreviousMapId.Value;
            if (previousMapId == MapId.None)
            {
                Debug.Log($"[M3] Transition complete map={(MapId)CurrentMapId.Value} forced={forced}; Lobby door closing in place.");
            }
            else
            {
                Debug.Log($"[M3] Entry complete map={(MapId)CurrentMapId.Value} forced={forced}; closing previous door source={previousMapId} before cleanup.");
                StartCoroutine(ServerCleanupPreviousMapAfterDoorCloses(previousMapId));
            }
        }

        private IEnumerator ServerCleanupPreviousMapAfterDoorCloses(MapId previousMapId)
        {
            if (previousMapCleanupPending) yield break;
            previousMapCleanupPending = true;
            var previousDoor = spawnedModules.GetValueOrDefault(previousMapId)?.NextStageDoor;
            while (IsServer && PreviousMapId.Value == (int)previousMapId && previousDoor != null && !previousDoor.IsFullyClosed)
                yield return null;

            if (IsServer && PreviousMapId.Value == (int)previousMapId)
            {
                Debug.Log($"[M3] Previous door fully closed source={previousMapId}; finalizing rear seal and map cleanup.");
                PreviousMapId.Value = (int)MapId.None;
            }
            previousMapCleanupPending = false;
        }

        public void ServerSetStageState(StageState state)
        {
            if (IsServer) CurrentStageState.Value = state;
        }

        private bool AllConnectedPlayersEntered(ulong? excludedClientId = null)
        {
            var connected = NetworkManager.ConnectedClientsIds;
            var requiredCount = connected.Count(id => !excludedClientId.HasValue || id != excludedClientId.Value);
            return requiredCount > 0 && connected.All(id => excludedClientId.HasValue && id == excludedClientId.Value || EnteredClientIds.Contains(id));
        }

        private void OnMapStateChanged(int previous, int current) => SyncLocalMaps();
        private void OnPreviousMapChanged(int previous, int current)
        {
            if (previous != (int)MapId.None && current == (int)MapId.None)
            {
                StartCoroutine(FinalizeLocalPreviousMapCleanupAfterDoorCloses((MapId)previous));
                return;
            }
            SyncLocalMaps();
        }
        private void OnSequenceChanged(int previous, int current) => SyncLocalMaps();

        private void PreserveClosedRearSeal(MapId previousMapId)
        {
            if (!spawnedModules.TryGetValue(previousMapId, out var previousModule) || previousModule == null || previousModule.NextStageDoor == null)
                return;

            if (rearSealRoot == null)
            {
                var root = new GameObject("Runtime Rear Connection Seal Root");
                root.transform.SetParent(transform, false);
                rearSealRoot = root.transform;
            }

            var replacement = previousModule.NextStageDoor.CreateClosedSeal(rearSealRoot);
            var oldSeal = activeRearSeal;
            activeRearSeal = replacement;
            if (oldSeal != null) Destroy(oldSeal);

            var colliderCount = replacement.GetComponentsInChildren<Collider>(true).Count(x => x.enabled && !x.isTrigger);
            var connectorGap = Vector3.Distance(previousModule.ExitPoint.position, replacement.transform.position);
            Debug.Log($"[MAPSEAL] Preserved closed rear seal source={previousMapId} colliders={colliderCount} connectorGap={connectorGap:F5} activeSeals=1.");
        }

        private IEnumerator FinalizeLocalPreviousMapCleanupAfterDoorCloses(MapId previousMapId)
        {
            var previousDoor = spawnedModules.GetValueOrDefault(previousMapId)?.NextStageDoor;
            while (previousDoor != null && !previousDoor.IsFullyClosed)
                yield return null;

            PreserveClosedRearSeal(previousMapId);
            SyncLocalMaps();
            Debug.Log($"[MAPSEAL] Local cleanup finalized after visual closure source={previousMapId}.");
        }

        private void SyncLocalMaps()
        {
            if (!IsSpawned || registry == null) return;
            var current = (MapId)CurrentMapId.Value;
            var previous = (MapId)PreviousMapId.Value;
            var sequence = CurrentMapSequence.Value;
            if (current != MapId.None && sequence >= 0 && current != GetMapIdForSequence(sequence)) return;
            if (previous != MapId.None && sequence > 0 && previous != GetMapIdForSequence(sequence - 1)) return;
            foreach (var pair in spawnedModules.ToArray())
                if (pair.Key != current && pair.Key != previous) { if (pair.Value != null) Destroy(pair.Value.gameObject); spawnedModules.Remove(pair.Key); }
            if (previous != MapId.None) EnsureMap(previous, sequence - 1);
            EnsureMap(current, sequence);
        }

        private MapId GetMapIdForSequence(int sequence) => registry == null ? MapId.None : registry.GetMapAtSequence(sequence);

        private void EnsureMap(MapId id, int sequence)
        {
            if (id == MapId.None || sequence < 0) return;
            if (spawnedModules.TryGetValue(id, out var existing) && existing != null)
            {
                AlignModule(existing, sequence);
                return;
            }
            var prefab = registry.GetPrefab(id);
            if (prefab == null) { Debug.LogError($"[M3] No prefab registered for map {id}."); return; }
            var instance = Instantiate(prefab, Vector3.zero, Quaternion.identity);
            instance.name = $"{prefab.name} [Sequence {sequence}]";
            var module = instance.GetComponent<MapModule>();
            if (module == null || module.EnterPoint == null || module.ExitPoint == null)
            {
                Debug.LogError($"[M3] Map {id} is missing MapModule connection points.");
                Destroy(instance);
                return;
            }
            AlignModule(module, sequence);
            module.Bind(this);
            spawnedModules[id] = module;
            Debug.Log($"[M3] Local map instance created id={id} sequence={sequence} enter={module.EnterPoint.position} exit={module.ExitPoint.position}.");
        }

        private void AlignModule(MapModule module, int sequence)
        {
            if (!TryGetSourceConnectionPose(sequence, out var sourcePose))
            {
                Debug.LogError($"[M3] Cannot align map={module.MapId} sequence={sequence}: source connection is unavailable.");
                return;
            }

            var rotationDelta = sourcePose.rotation * Quaternion.Inverse(module.EnterPoint.rotation);
            module.transform.rotation = rotationDelta * module.transform.rotation;
            module.transform.position += sourcePose.position - module.EnterPoint.position;
        }

        private bool TryGetSourceConnectionPose(int sequence, out Pose sourcePose)
        {
            if (lobbyConnectionPoint == null)
            {
                sourcePose = default;
                return false;
            }

            sourcePose = new Pose(lobbyConnectionPoint.position, lobbyConnectionPoint.rotation);
            for (var index = 0; index < sequence; index++)
            {
                var mapId = GetMapIdForSequence(index);
                var prefab = registry.GetPrefab(mapId);
                var prefabModule = prefab == null ? null : prefab.GetComponent<MapModule>();
                if (prefabModule == null || prefabModule.EnterPoint == null || prefabModule.ExitPoint == null)
                    return false;

                var prefabRoot = prefabModule.transform;
                var enterLocalPosition = prefabRoot.InverseTransformPoint(prefabModule.EnterPoint.position);
                var enterLocalRotation = Quaternion.Inverse(prefabRoot.rotation) * prefabModule.EnterPoint.rotation;
                var exitLocalPosition = prefabRoot.InverseTransformPoint(prefabModule.ExitPoint.position);
                var exitLocalRotation = Quaternion.Inverse(prefabRoot.rotation) * prefabModule.ExitPoint.rotation;
                var rootRotation = sourcePose.rotation * Quaternion.Inverse(enterLocalRotation);
                var rootPosition = sourcePose.position - rootRotation * enterLocalPosition;
                sourcePose = new Pose(rootPosition + rootRotation * exitLocalPosition, rootRotation * exitLocalRotation);
            }
            return true;
        }
    }
}
