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
        public NetworkList<ulong> EnteredClientIds { get; private set; }

        private readonly Dictionary<MapId, MapModule> spawnedModules = new();
        private bool transitionInProgress;

        private void Awake() => EnteredClientIds = new NetworkList<ulong>();

        public override void OnNetworkSpawn()
        {
            CurrentMapId.OnValueChanged += OnMapStateChanged;
            PreviousMapId.OnValueChanged += OnMapStateChanged;
            CurrentMapSequence.OnValueChanged += OnSequenceChanged;
            lobbyDoor?.Bind(this, MapId.None);
            SyncLocalMaps();
        }

        public override void OnNetworkDespawn()
        {
            CurrentMapId.OnValueChanged -= OnMapStateChanged;
            PreviousMapId.OnValueChanged -= OnMapStateChanged;
            CurrentMapSequence.OnValueChanged -= OnSequenceChanged;
            foreach (var module in spawnedModules.Values) if (module != null) Destroy(module.gameObject);
            spawnedModules.Clear();
        }

        private void Update()
        {
            if (!IsServer || !transitionInProgress || DoorState.Value != NetworkDoorState.Open) return;
            RecordPlayersAtEntryLine();
            RemoveDisconnectedEntries();
            if (AllConnectedPlayersEntered()) CompleteEntryTransition(false);
            else if (NetworkManager.ServerTime.Time >= EntryDeadlineServerTime.Value) ForceRemainingPlayersAndComplete();
        }

        private void RecordPlayersAtEntryLine()
        {
            if (!spawnedModules.TryGetValue((MapId)CurrentMapId.Value, out var module) || module == null) return;
            foreach (var clientId in NetworkManager.ConnectedClientsIds)
            {
                if (EnteredClientIds.Contains(clientId)) continue;
                if (NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) && client.PlayerObject != null && module.HasReachedEntryLine(client.PlayerObject.transform.position))
                    ServerRecordEntry((MapId)CurrentMapId.Value, clientId);
            }
        }

        public void ServerStartFirstMap()
        {
            if (!IsServer || CurrentMapId.Value != (int)MapId.None || transitionInProgress) return;
            BeginTransition(MapId.EbbinghausStub, MapId.None, 0);
        }

        public void RequestNextStage(MapId sourceMapId)
        {
            if (!IsHost) return;
            RequestNextStageRpc((int)sourceMapId);
        }

        [Rpc(SendTo.Server)]
        private void RequestNextStageRpc(int requestedSourceMapId, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != NetworkManager.ServerClientId || transitionInProgress) return;
            if (requestedSourceMapId != CurrentMapId.Value || CurrentStageState.Value == StageState.Entering) return;
            var next = CurrentMapId.Value >= (int)MapId.MullerLyerStub ? MapId.EbbinghausStub : (MapId)(CurrentMapId.Value + 1);
            BeginTransition(next, (MapId)CurrentMapId.Value, CurrentMapSequence.Value + 1);
        }

        public void ServerRecordEntry(MapId mapId, ulong clientId)
        {
            if (!IsServer || !transitionInProgress || CurrentMapId.Value != (int)mapId) return;
            if (!NetworkManager.ConnectedClientsIds.Contains(clientId) || EnteredClientIds.Contains(clientId)) return;
            EnteredClientIds.Add(clientId);
            Debug.Log($"[M3] Entry map={mapId} client={clientId} count={EnteredClientIds.Count}/{NetworkManager.ConnectedClientsIds.Count}");
            if (AllConnectedPlayersEntered()) CompleteEntryTransition(false);
        }

        private void BeginTransition(MapId next, MapId source, int sequence)
        {
            transitionInProgress = true;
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
                    EnteredClientIds.Add(clientId);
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
            PreviousMapId.Value = (int)MapId.None;
            Debug.Log($"[M3] Transition complete map={(MapId)CurrentMapId.Value} forced={forced}; previous door closed and previous map released.");
        }

        private bool AllConnectedPlayersEntered()
        {
            var connected = NetworkManager.ConnectedClientsIds;
            return connected.Count > 0 && connected.All(id => EnteredClientIds.Contains(id));
        }

        private void RemoveDisconnectedEntries()
        {
            for (var i = EnteredClientIds.Count - 1; i >= 0; i--)
                if (!NetworkManager.ConnectedClientsIds.Contains(EnteredClientIds[i])) EnteredClientIds.RemoveAt(i);
        }

        private void OnMapStateChanged(int previous, int current) => SyncLocalMaps();
        private void OnSequenceChanged(int previous, int current) => SyncLocalMaps();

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

        private static MapId GetMapIdForSequence(int sequence) =>
            (MapId)((sequence % 3) + (int)MapId.EbbinghausStub);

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
