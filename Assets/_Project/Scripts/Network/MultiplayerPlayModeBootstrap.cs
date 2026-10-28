using System.Collections;
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using IllusionGame.Map;

namespace IllusionGame.Networking
{
    public sealed class MultiplayerPlayModeBootstrap : MonoBehaviour
    {
        private static string SharedRoomCodePath => Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/Milestone2RoomCode.txt"));

        private IEnumerator Start()
        {
            var tags = Unity.Multiplayer.PlayMode.CurrentPlayer.Tags;
            var args = Environment.GetCommandLineArgs();
            var host = tags != null && tags.Contains("Host") || args.Contains("-m2host");
            var client = tags != null && tags.Contains("Client") || args.Contains("-m2client");
            var validateMilestone3 = args.Contains("-m3validate");
            if (!host && !client) yield break;
            var sessionStartedUtc = DateTime.UtcNow;
            if (host && File.Exists(SharedRoomCodePath)) File.Delete(SharedRoomCodePath);
            yield return new WaitForSeconds(1f);
            if (host)
            {
                NetworkSessionManager.Instance.CreateRoom("HostPlayer");
                Directory.CreateDirectory(Path.GetDirectoryName(SharedRoomCodePath));
                File.WriteAllText(SharedRoomCodePath, NetworkSessionManager.Instance.RoomCode);
                yield return new WaitForSeconds(3f);
                LogLocalControl("Host");
                yield return new WaitForSeconds(9f);
                var lobby = FindFirstObjectByType<LobbyNetworkState>();
                lobby?.RequestStartGame();
                if (validateMilestone3) yield return ValidateMilestone3Host();
            }
            else if (client)
            {
                var roomCodeArgument = args.FirstOrDefault(value => value.StartsWith("-m2room=", StringComparison.OrdinalIgnoreCase));
                var roomCode = roomCodeArgument == null ? string.Empty : roomCodeArgument.Substring("-m2room=".Length);
                if (string.IsNullOrEmpty(roomCode))
                {
                    var timeout = Time.realtimeSinceStartup + 10f;
                    while (string.IsNullOrEmpty(roomCode) && Time.realtimeSinceStartup < timeout)
                    {
                        try
                        {
                            if (File.Exists(SharedRoomCodePath) && File.GetLastWriteTimeUtc(SharedRoomCodePath) >= sessionStartedUtc)
                                roomCode = File.ReadAllText(SharedRoomCodePath).Trim();
                        }
                        catch (IOException) { }
                        if (string.IsNullOrEmpty(roomCode)) yield return null;
                    }
                }
                NetworkSessionManager.Instance.JoinRoom(roomCode, "ClientPlayer");
                yield return new WaitForSeconds(3f);
                LogLocalControl("Client");
                var player = FindObjectsByType<NetworkLobbyPlayer>(FindObjectsSortMode.None).FirstOrDefault(p => p.IsOwner);
                if (player != null)
                {
                    player.RequestNameChange("RenamedClient");
                    Debug.Log("[M2] Validation client requested RenamedClient.");
                }
                if (validateMilestone3) yield return ValidateMilestone3Client();
            }
        }

        private static IEnumerator ValidateMilestone3Host()
        {
            var state = FindFirstObjectByType<MapTransitionNetworkState>();
            while (state == null || state.DoorState.Value != NetworkDoorState.Open) { yield return null; state = FindFirstObjectByType<MapTransitionNetworkState>(); }
            var module = FindCurrentModule(state);
            Debug.Log($"[M3TEST] HOST_FIRST_READY map={(MapId)state.CurrentMapId.Value} enter={module?.EnterPoint.position} exit={module?.ExitPoint.position} deadline={state.EntryDeadlineServerTime.Value:F3}");
            yield return WalkLocalPlayerToZ(module.ForceMovePoint.position.z);
            while (state.CurrentStageState.Value == StageState.Entering) yield return null;
            Debug.Log($"[M3TEST] EARLY_COMPLETE entries={state.EnteredClientIds.Count} stage={state.CurrentStageState.Value}");
            yield return new WaitForSeconds(2f);
            state.RequestNextStage((MapId)state.CurrentMapId.Value);
            state.RequestNextStage((MapId)state.CurrentMapId.Value);
            while (state.DoorState.Value != NetworkDoorState.Open || state.CurrentMapSequence.Value != 1) yield return null;
            module = FindCurrentModule(state);
            var previous = FindObjectsByType<MapModule>(FindObjectsSortMode.None).FirstOrDefault(value => value.MapId == MapId.EbbinghausStub);
            Debug.Log($"[M3TEST] SECOND_READY map={(MapId)state.CurrentMapId.Value} sequence={state.CurrentMapSequence.Value} connectorGap={Vector3.Distance(previous.ExitPoint.position, module.EnterPoint.position):F5} enter={module.EnterPoint.position} exit={module.ExitPoint.position}");
            yield return WalkLocalPlayerToZ(module.ForceMovePoint.position.z);
            while (state.CurrentStageState.Value == StageState.Entering) yield return null;
            yield return new WaitForSeconds(2f);
            state.RequestNextStage((MapId)state.CurrentMapId.Value);
            while (state.DoorState.Value != NetworkDoorState.Open || state.CurrentMapSequence.Value != 2) yield return null;
            module = FindCurrentModule(state);
            previous = FindObjectsByType<MapModule>(FindObjectsSortMode.None).FirstOrDefault(value => value.MapId == MapId.JastrowStub);
            Debug.Log($"[M3TEST] THIRD_READY map={(MapId)state.CurrentMapId.Value} sequence={state.CurrentMapSequence.Value} connectorGap={Vector3.Distance(previous.ExitPoint.position, module.EnterPoint.position):F5} enter={module.EnterPoint.position} exit={module.ExitPoint.position}");
            yield return WalkLocalPlayerToZ(module.ForceMovePoint.position.z);
            while (state.CurrentStageState.Value == StageState.Entering) yield return null;
            var players = FindObjectsByType<NetworkLobbyPlayer>(FindObjectsSortMode.None).OrderBy(p => p.OwnerClientId).ToArray();
            Debug.Log($"[M3TEST] THIRD_COMPLETE entries={state.EnteredClientIds.Count} stage={state.CurrentStageState.Value} maps={FindObjectsByType<MapModule>(FindObjectsSortMode.None).Length} positions={string.Join(";", players.Select(p => $"{p.OwnerClientId}:{p.transform.position}"))}");
        }

        private static IEnumerator ValidateMilestone3Client()
        {
            MapTransitionNetworkState state;
            do { yield return null; state = FindFirstObjectByType<MapTransitionNetworkState>(); }
            while (state == null || state.DoorState.Value != NetworkDoorState.Open);
            Debug.Log($"[M3TEST] CLIENT_FIRST_READY map={(MapId)state.CurrentMapId.Value} deadline={state.EntryDeadlineServerTime.Value:F3}");
            yield return WalkLocalPlayerToZ(17f);
            while (state.CurrentStageState.Value == StageState.Entering) yield return null;
            state.RequestNextStage((MapId)state.CurrentMapId.Value);
            Debug.Log("[M3TEST] CLIENT_NEXT_REJECT_PATH invoked; state API must ignore non-host callers.");
            while (state.CurrentMapSequence.Value < 1) yield return null;
            Debug.Log("[M3TEST] CLIENT_HOLDING_FOR_TIMEOUT");
            while (state.CurrentStageState.Value == StageState.Entering) yield return null;
            var local = FindObjectsByType<NetworkLobbyPlayer>(FindObjectsSortMode.None).FirstOrDefault(p => p.IsOwner);
            Debug.Log($"[M3TEST] CLIENT_AFTER_FORCE position={local?.transform.position.ToString() ?? "<none>"} stage={state.CurrentStageState.Value} maps={FindObjectsByType<MapModule>(FindObjectsSortMode.None).Length}");
            while (state.CurrentMapSequence.Value < 2 || state.DoorState.Value != NetworkDoorState.Open) yield return null;
            var module = FindCurrentModule(state);
            yield return WalkLocalPlayerToZ(module.ForceMovePoint.position.z);
            while (state.CurrentStageState.Value == StageState.Entering) yield return null;
            Debug.Log($"[M3TEST] CLIENT_THIRD_COMPLETE position={local?.transform.position.ToString() ?? "<none>"} maps={FindObjectsByType<MapModule>(FindObjectsSortMode.None).Length}");
        }

        private static MapModule FindCurrentModule(MapTransitionNetworkState state) =>
            FindObjectsByType<MapModule>(FindObjectsSortMode.None).FirstOrDefault(value => (int)value.MapId == state.CurrentMapId.Value);

        private static void MoveLocalPlayer(Vector3 position)
        {
            var player = FindObjectsByType<NetworkLobbyPlayer>(FindObjectsSortMode.None).FirstOrDefault(p => p.IsOwner);
            if (player == null) return;
            var controller = player.GetComponent<CharacterController>();
            if (controller != null && controller.enabled) controller.Move(position - player.transform.position);
            else player.transform.position = position;
            Debug.Log($"[M3TEST] Local owner={player.OwnerClientId} moved to {position}.");
        }

        private static IEnumerator WalkLocalPlayerToZ(float targetZ)
        {
            yield return new WaitForSeconds(1f);
            var player = FindObjectsByType<NetworkLobbyPlayer>(FindObjectsSortMode.None).FirstOrDefault(p => p.IsOwner);
            var controller = player == null ? null : player.GetComponent<CharacterController>();
            var movement = player == null ? null : player.GetComponent<IllusionGame.Player.FirstPersonController>();
            if (movement != null) movement.enabled = false;
            if (player != null && Mathf.Abs(player.transform.position.x) < .5f)
            {
                if (controller != null) controller.enabled = false;
                var separated = player.transform.position;
                separated.x = player.OwnerClientId == 0 ? -1f : 1f;
                player.transform.position = separated;
                if (controller != null) controller.enabled = true;
            }
            if (player != null && player.transform.position.z < targetZ - 3f)
            {
                if (controller != null) controller.enabled = false;
                var approach = player.transform.position;
                approach.z = targetZ - 3f;
                player.transform.position = approach;
                if (controller != null) controller.enabled = true;
                Physics.SyncTransforms();
                yield return new WaitForFixedUpdate();
            }
            var timeout = Time.realtimeSinceStartup + 12f;
            while (player != null && player.transform.position.z < targetZ && Time.realtimeSinceStartup < timeout)
            {
                var distance = Mathf.Min(4f * Time.deltaTime, targetZ - player.transform.position.z);
                if (controller != null && controller.enabled) controller.Move(Vector3.forward * distance);
                else player.transform.position += Vector3.forward * distance;
                yield return null;
            }
            Debug.Log($"[M3TEST] Local owner={player?.OwnerClientId.ToString() ?? "<none>"} walked to {player?.transform.position.ToString() ?? "<none>"} targetZ={targetZ}.");
            if (movement != null) movement.enabled = true;
        }

        private static void LogLocalControl(string role)
        {
            var player = FindObjectsByType<NetworkLobbyPlayer>(FindObjectsSortMode.None).FirstOrDefault(p => p.IsOwner);
            var input = player == null ? null : player.GetComponent<PlayerInput>();
            var movement = player == null ? null : player.GetComponent<IllusionGame.Player.FirstPersonController>();
            Debug.Log($"[M2] {role} local control owner={player?.OwnerClientId.ToString() ?? "<none>"} PlayerInput={input?.enabled} map={input?.currentActionMap?.name ?? "<none>"} mapEnabled={input?.currentActionMap?.enabled} devices={input?.devices.Count ?? 0} movement={movement?.enabled} position={player?.transform.position.ToString() ?? "<none>"}");
        }
    }
}
