using System.Collections;
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;
using IllusionGame.Map;
using IllusionGame.UI;
using IllusionGame.Player;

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
            var validateMilestone4 = args.Contains("-m4validate");
            var validateMilestone4Ui = args.Contains("-m4uivalidate");
            var validateMilestone5 = args.Contains("-m5validate");
            var scenarioArgument = args.FirstOrDefault(value => value.StartsWith("-m3scenario=", StringComparison.OrdinalIgnoreCase));
            var scenario = scenarioArgument == null ? string.Empty : scenarioArgument.Substring("-m3scenario=".Length).ToLowerInvariant();
            if (!host && !client) yield break;
            var sessionStartedUtc = DateTime.UtcNow;
            if (host && File.Exists(SharedRoomCodePath)) File.Delete(SharedRoomCodePath);
            yield return new WaitForSeconds(1f);
            if (host)
            {
                NetworkSessionManager.Instance.CreateRoom("HostPlayer");
                var roomCodeTimeout = Time.realtimeSinceStartup + 15f;
                while (string.IsNullOrEmpty(NetworkSessionManager.Instance.RoomCode) && Time.realtimeSinceStartup < roomCodeTimeout)
                    yield return null;
                Directory.CreateDirectory(Path.GetDirectoryName(SharedRoomCodePath));
                File.WriteAllText(SharedRoomCodePath, NetworkSessionManager.Instance.RoomCode);
                yield return new WaitForSeconds(3f);
                LogLocalControl("Host");
                yield return new WaitForSeconds(9f);
                var lobby = FindFirstObjectByType<LobbyNetworkState>();
                lobby?.RequestStartGame();
                if (validateMilestone5) yield return ValidateMilestone5Host();
                else if (validateMilestone4Ui) yield return ValidateMilestone4UiHost();
                else if (validateMilestone4) yield return ValidateMilestone4Host();
                else if (!string.IsNullOrEmpty(scenario)) yield return ValidateReconnectScenarioHost(scenario);
                else if (validateMilestone3) yield return ValidateMilestone3Host();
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
                if (validateMilestone5) yield return ValidateMilestone5Client(roomCode);
                else if (validateMilestone4Ui) yield return ValidateMilestone4UiClient();
                else if (validateMilestone4) yield return ValidateMilestone4Client();
                else if (!string.IsNullOrEmpty(scenario)) yield return ValidateReconnectScenarioClient(scenario, roomCode);
                else if (validateMilestone3) yield return ValidateMilestone3Client();
            }
        }

        private static IEnumerator ValidateMilestone5Host()
        {
            MapTransitionNetworkState maps;
            do { yield return null; maps = FindFirstObjectByType<MapTransitionNetworkState>(); } while (maps == null || maps.DoorState.Value != NetworkDoorState.Open);
            var questions = FindFirstObjectByType<StageQuestionNetworkState>();
            var stageCount = maps.AuthoritativeMapOrder.Count;
            Debug.Log($"[MAPORDERTEST] HOST order={FormatMapOrder(maps)} count={stageCount} unique={Enumerable.Range(0, stageCount).Select(maps.GetMapIdForSequence).Distinct().Count()}");
            for (var sequence = 0; sequence < stageCount; sequence++)
            {
                yield return WalkLocalPlayerToZ(FindCurrentModule(maps).ForceMovePoint.position.z);
                while (maps.CurrentStageState.Value != StageState.Question) yield return null;
                SubmitValidationAnswer(questions, maps, sequence == 0 ? -1.2f : .8f, sequence == 0 ? 0 : 1);
                while (maps.CurrentStageState.Value != StageState.Completed) yield return null;
                Debug.Log($"[M5TEST] HOST_STAGE_COMPLETED sequence={sequence} map={(MapId)maps.CurrentMapId.Value} final={maps.IsFinalSequence(sequence)} score={FormatScores(questions)}");
                LogRearSealValidation(maps, sequence);
                yield return new WaitForSeconds(1.5f);
                if (sequence < stageCount - 1)
                {
                    maps.RequestOpenEndGame((MapId)maps.CurrentMapId.Value);
                    maps.RequestNextStage((MapId)maps.CurrentMapId.Value);
                    while (maps.CurrentMapSequence.Value != sequence + 1 || maps.DoorState.Value != NetworkDoorState.Open) yield return null;
                }
            }
            var finalMap = (MapId)maps.CurrentMapId.Value;
            var finalModule = FindCurrentModule(maps);
            Debug.Log($"[MAPSEALTEST] FINAL_DOOR exists={finalModule?.NextStageDoor != null} active={finalModule?.NextStageDoor?.gameObject.activeInHierarchy} closed={finalModule?.NextStageDoor?.IsVisuallyClosed}");
            maps.RequestNextStage(finalMap); yield return new WaitForSeconds(.5f);
            Debug.Log($"[M5TEST] FINAL_NO_WRAP sequence={maps.CurrentMapSequence.Value} map={(MapId)maps.CurrentMapId.Value}");
            maps.RequestOpenEndGame(finalMap); maps.RequestOpenEndGame(finalMap); yield return new WaitForSeconds(.5f);
            Debug.Log($"[M5TEST] EXIT_OPEN open={maps.EndGameExitOpen.Value} phase={maps.Phase.Value} presentation={finalModule.FinalExitPresentation}");
            var trigger = FindObjectsByType<EndGamePortalTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
            Debug.Log($"[M5TEST] FINAL_TRIGGER found={trigger != null} active={trigger?.gameObject.activeInHierarchy}");
            if (trigger == null)
            {
                Debug.LogError("[M5TEST] Final exit portal trigger was not found.");
                yield break;
            }
            yield return CrossPortalTrigger(trigger.transform);
            while (maps.Phase.Value != GamePhase.Results) yield return null;
            yield return null;
            var results = FindFirstObjectByType<ResultsUI>();
            Debug.Log($"[M5TEST] HOST_RESULTS visible={results?.IsVisible} blocked={GameplayInputBlocker.IsBlocked} cursor={Cursor.lockState}/{Cursor.visible} ranking={FormatScores(questions)} stageResults={questions.StageResults.Count}");
            yield return new WaitForSecondsRealtime(7f);
            maps.RequestReturnToMainMenu();
            yield return new WaitForSecondsRealtime(2f);
            Debug.Log($"[M5TEST] HOST_RETURN scene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} listening={NetworkManager.Singleton.IsListening} room='{NetworkSessionManager.Instance.RoomCode}' players={NetworkSessionManager.Instance.SessionPlayers.Count}");
        }

        private static IEnumerator ValidateMilestone5Client(string roomCode)
        {
            MapTransitionNetworkState maps;
            do { yield return null; maps = FindFirstObjectByType<MapTransitionNetworkState>(); } while (maps == null || maps.DoorState.Value != NetworkDoorState.Open);
            var questions = FindFirstObjectByType<StageQuestionNetworkState>();
            var stageCount = maps.AuthoritativeMapOrder.Count;
            Debug.Log($"[MAPORDERTEST] CLIENT order={FormatMapOrder(maps)} count={stageCount} unique={Enumerable.Range(0, stageCount).Select(maps.GetMapIdForSequence).Distinct().Count()}");
            for (var sequence = 0; sequence < stageCount; sequence++)
            {
                yield return WalkLocalPlayerToZ(FindCurrentModule(maps).ForceMovePoint.position.z);
                while (maps.CurrentStageState.Value != StageState.Question) yield return null;
                SubmitValidationAnswer(questions, maps, sequence == 1 ? 2.8f : 0f, sequence == 0 ? 3 : sequence == 2 ? 0 : 1);
                if (sequence == 1)
                {
                    var orderBeforeReconnect = FormatMapOrder(maps);
                    var sequenceBeforeReconnect = maps.CurrentMapSequence.Value;
                    yield return ReconnectClient(roomCode, "m5-active-order", 1f);
                    maps = FindFirstObjectByType<MapTransitionNetworkState>();
                    questions = FindFirstObjectByType<StageQuestionNetworkState>();
                    while (maps == null || maps.AuthoritativeMapOrder.Count != stageCount) yield return null;
                    Debug.Log($"[MAPORDERTEST] CLIENT_RECONNECTED orderUnchanged={orderBeforeReconnect == FormatMapOrder(maps)} sequenceUnchanged={sequenceBeforeReconnect == maps.CurrentMapSequence.Value} order={FormatMapOrder(maps)}");
                }
                while (maps.CurrentStageState.Value != StageState.Completed) yield return null;
                maps.RequestNextStage((MapId)maps.CurrentMapId.Value);
                maps.RequestOpenEndGame((MapId)maps.CurrentMapId.Value);
                if (sequence < stageCount - 1) while (maps.CurrentMapSequence.Value != sequence + 1 || maps.DoorState.Value != NetworkDoorState.Open) yield return null;
            }
            while (maps.Phase.Value != GamePhase.Results) yield return null;
            var scoreBefore = FormatScores(questions);
            yield return ReconnectClient(roomCode, "m5-results", 1f);
            maps = FindFirstObjectByType<MapTransitionNetworkState>(); questions = FindFirstObjectByType<StageQuestionNetworkState>();
            while (maps == null || maps.Phase.Value != GamePhase.Results) yield return null;
            yield return null;
            var results = FindFirstObjectByType<ResultsUI>();
            Debug.Log($"[M5TEST] CLIENT_RESULTS_RECONNECTED visible={results?.IsVisible} blocked={GameplayInputBlocker.IsBlocked} phase={maps.Phase.Value} unchanged={scoreBefore == FormatScores(questions)} stageResults={questions.StageResults.Count}");
            maps.RequestReturnToMainMenu();
            while (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "MainMenu") yield return null;
            Debug.Log($"[M5TEST] CLIENT_RETURN scene=MainMenu listening={NetworkManager.Singleton.IsListening} room='{NetworkSessionManager.Instance.RoomCode}'");
        }

        private static IEnumerator ValidateMilestone4UiHost()
        {
            var ui = FindFirstObjectByType<StageGameplayUI>();
            Debug.Log($"[M4UITEST] HOST_LOBBY ranking={ui?.IsRankingVisible} blocked={GameplayInputBlocker.IsBlocked}");
            var maps = FindFirstObjectByType<MapTransitionNetworkState>();
            while (maps == null || maps.DoorState.Value != NetworkDoorState.Open) { yield return null; maps = FindFirstObjectByType<MapTransitionNetworkState>(); }
            yield return null;
            ui = FindFirstObjectByType<StageGameplayUI>();
            Debug.Log($"[M4UITEST] HOST_ENTERING compact={ui.IsCompactVisible} ranking={ui.IsRankingVisible} expanded={ui.IsExpanded} blocked={GameplayInputBlocker.IsBlocked}");
            yield return WalkLocalPlayerToZ(FindCurrentModule(maps).ForceMovePoint.position.z);
            while (maps.CurrentStageState.Value != StageState.Question) yield return null;
            yield return null;
            var questions = FindFirstObjectByType<StageQuestionNetworkState>();
            Debug.Log($"[M4UITEST] HOST_QUESTION_DEFAULT compact={ui.IsCompactVisible} expanded={ui.IsExpanded} blocked={GameplayInputBlocker.IsBlocked} cursor={Cursor.lockState}/{Cursor.visible}");
            ui.TryToggleQuestionPanel(); yield return null;
            Debug.Log($"[M4UITEST] HOST_Q_OPEN expanded={ui.IsExpanded} blocked={GameplayInputBlocker.IsBlocked} cursor={Cursor.lockState}/{Cursor.visible}");
            ui.TryToggleQuestionPanel(); yield return null;
            Debug.Log($"[M4UITEST] HOST_Q_CLOSE expanded={ui.IsExpanded} blocked={GameplayInputBlocker.IsBlocked} cursor={Cursor.lockState}/{Cursor.visible}");
            yield return new WaitForSeconds(2f);
            ui.TryToggleQuestionPanel();
            questions.SubmitAnswer(AnswerType.Equal);
            while (maps.CurrentStageState.Value != StageState.Reveal) yield return null;
            yield return null;
            Debug.Log($"[M4UITEST] HOST_REVEAL expanded={ui.IsExpanded} compact={ui.IsCompactVisible} blocked={GameplayInputBlocker.IsBlocked} cursor={Cursor.lockState}/{Cursor.visible} revealRemaining={questions.RevealDeadlineServerTime.Value-NetworkManager.Singleton.ServerTime.Time:F2}");
        }

        private static void SubmitValidationAnswer(StageQuestionNetworkState questions, MapTransitionNetworkState maps, float angle, int discrete)
        {
            var module = FindCurrentModule(maps);
            switch (module.QuestionData.interactionType)
            {
                case StageInteractionType.Palette: questions.SubmitPalette(discrete); break;
                case StageInteractionType.AngleAdjustment: questions.SubmitAngle(angle); break;
                case StageInteractionType.SizeAdjustment: questions.SubmitSize(Mathf.RoundToInt(module.QuestionData.minimumNumericAnswer)); break;
                default: questions.SubmitAnswer((AnswerType)discrete); break;
            }
        }

        private static string FormatMapOrder(MapTransitionNetworkState maps) =>
            string.Join(" -> ", Enumerable.Range(0, maps.AuthoritativeMapOrder.Count).Select(maps.GetMapIdForSequence));

        private static IEnumerator ValidateMilestone4UiClient()
        {
            var ui = FindFirstObjectByType<StageGameplayUI>();
            Debug.Log($"[M4UITEST] CLIENT_LOBBY ranking={ui?.IsRankingVisible} blocked={GameplayInputBlocker.IsBlocked}");
            MapTransitionNetworkState maps;
            do { yield return null; maps = FindFirstObjectByType<MapTransitionNetworkState>(); } while (maps == null || maps.DoorState.Value != NetworkDoorState.Open);
            yield return null;
            ui = FindFirstObjectByType<StageGameplayUI>();
            Debug.Log($"[M4UITEST] CLIENT_ENTERING compact={ui.IsCompactVisible} ranking={ui.IsRankingVisible} expanded={ui.IsExpanded} blocked={GameplayInputBlocker.IsBlocked}");
            yield return WalkLocalPlayerToZ(FindCurrentModule(maps).ForceMovePoint.position.z);
            while (maps.CurrentStageState.Value != StageState.Question) yield return null;
            yield return null;
            ui.TryToggleQuestionPanel(); yield return null;
            Debug.Log($"[M4UITEST] CLIENT_Q_OPEN expanded={ui.IsExpanded} blocked={GameplayInputBlocker.IsBlocked} cursor={Cursor.lockState}/{Cursor.visible}");
            FindFirstObjectByType<StageQuestionNetworkState>().SubmitAnswer(AnswerType.First);
            var timeout = Time.realtimeSinceStartup + 3f;
            while (ui.IsExpanded && Time.realtimeSinceStartup < timeout) yield return null;
            Debug.Log($"[M4UITEST] CLIENT_SUBMITTED_COLLAPSE expanded={ui.IsExpanded} compact={ui.IsCompactVisible} blocked={GameplayInputBlocker.IsBlocked} cursor={Cursor.lockState}/{Cursor.visible}");
        }

        private static IEnumerator ValidateMilestone4Host()
        {
            var maps = FindFirstObjectByType<MapTransitionNetworkState>();
            while (maps == null || maps.DoorState.Value != NetworkDoorState.Open) { yield return null; maps = FindFirstObjectByType<MapTransitionNetworkState>(); }
            yield return WalkLocalPlayerToZ(FindCurrentModule(maps).ForceMovePoint.position.z);
            while (maps.CurrentStageState.Value != StageState.Question) yield return null;
            var questions = FindFirstObjectByType<StageQuestionNetworkState>();
            var firstDeadline = questions.QuestionDeadlineServerTime.Value;
            yield return new WaitForSeconds(2f);
            questions.SubmitAnswer(AnswerType.Equal);
            while (maps.CurrentStageState.Value != StageState.Reveal) yield return null;
            Debug.Log($"[M4TEST] STAGE1_EARLY revealRemaining={questions.RevealDeadlineServerTime.Value-NetworkManager.Singleton.ServerTime.Time:F2} deadlineUnchanged={firstDeadline:F3} ranking={FormatScores(questions)}");
            while (maps.CurrentStageState.Value != StageState.Completed) yield return null;
            Debug.Log($"[M4TEST] STAGE1_COMPLETED ranking={FormatScores(questions)}");
            maps.RequestNextStage((MapId)maps.CurrentMapId.Value);
            while (maps.CurrentMapSequence.Value != 1 || maps.DoorState.Value != NetworkDoorState.Open) yield return null;
            yield return WalkLocalPlayerToZ(FindCurrentModule(maps).ForceMovePoint.position.z);
            while (maps.CurrentStageState.Value != StageState.Question) yield return null;
            questions.SubmitAnswer(AnswerType.Equal);
            var secondDeadline = questions.QuestionDeadlineServerTime.Value;
            while (maps.CurrentStageState.Value != StageState.Reveal) yield return null;
            Debug.Log($"[M4TEST] STAGE2_TIMEOUT elapsed={(NetworkManager.Singleton.ServerTime.Time-(secondDeadline-20d)):F2} ranking={FormatScores(questions)}");
            while (maps.CurrentStageState.Value != StageState.Completed) yield return null;
            maps.RequestNextStage((MapId)maps.CurrentMapId.Value);
            while (maps.CurrentMapSequence.Value != 2 || maps.DoorState.Value != NetworkDoorState.Open) yield return null;
            yield return WalkLocalPlayerToZ(FindCurrentModule(maps).ForceMovePoint.position.z);
            while (maps.CurrentStageState.Value != StageState.Question) yield return null;
            questions.SubmitAnswer(AnswerType.Equal);
            while (maps.CurrentStageState.Value != StageState.Reveal) yield return null;
            Debug.Log($"[M4TEST] STAGE3_REVEAL map={(MapId)maps.CurrentMapId.Value} correct={(AnswerType)questions.CorrectAnswer.Value} ranking={FormatScores(questions)}");
            while (maps.CurrentStageState.Value != StageState.Completed) yield return null;
            Debug.Log($"[M4TEST] COMPLETE allStages=3 ranking={FormatScores(questions)}");
        }

        private static IEnumerator ValidateMilestone4Client()
        {
            MapTransitionNetworkState maps;
            do { yield return null; maps = FindFirstObjectByType<MapTransitionNetworkState>(); } while (maps == null || maps.DoorState.Value != NetworkDoorState.Open);
            yield return WalkLocalPlayerToZ(FindCurrentModule(maps).ForceMovePoint.position.z);
            while (maps.CurrentStageState.Value != StageState.Question) yield return null;
            var questions = FindFirstObjectByType<StageQuestionNetworkState>();
            questions.SubmitAnswer(AnswerType.First);
            while (maps.CurrentStageState.Value != StageState.Reveal) yield return null;
            questions.SubmitAnswer(AnswerType.Second);
            Debug.Log("[M4TEST] CLIENT_DUPLICATE_ATTEMPT_AFTER_REVEAL");
            while (maps.CurrentMapSequence.Value != 1 || maps.DoorState.Value != NetworkDoorState.Open) yield return null;
            yield return WalkLocalPlayerToZ(FindCurrentModule(maps).ForceMovePoint.position.z);
            while (maps.CurrentStageState.Value == StageState.Entering) yield return null;
            maps.RequestNextStage((MapId)maps.CurrentMapId.Value);
            Debug.Log("[M4TEST] CLIENT_NEXT_REJECT_PATH");
            while (maps.CurrentMapSequence.Value != 2 || maps.DoorState.Value != NetworkDoorState.Open) yield return null;
            yield return WalkLocalPlayerToZ(FindCurrentModule(maps).ForceMovePoint.position.z);
            while (maps.CurrentStageState.Value != StageState.Question) yield return null;
            questions.SubmitAnswer(AnswerType.Equal);
            while (maps.CurrentStageState.Value != StageState.Completed) yield return null;
            Debug.Log($"[M4TEST] CLIENT_COMPLETE ranking={FormatScores(questions)}");
        }

        private static string FormatScores(StageQuestionNetworkState state)
        {
            var values = new string[state.Players.Count];
            for (var i = 0; i < state.Players.Count; i++) values[i] = $"{state.Players[i].Name}:{state.Players[i].Score}(+{state.Players[i].StageGain})";
            return string.Join(",", values);
        }

        private static void LogRearSealValidation(MapTransitionNetworkState maps, int sequence)
        {
            if (sequence == 0)
            {
                Debug.Log($"[MAPSEALTEST] LOBBY_FIRST seal={(maps.ActiveRearSeal != null)}");
                return;
            }
            var seal = maps.ActiveRearSeal;
            var module = FindCurrentModule(maps);
            var seals = GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(x => x.name == "Closed Rear Connection Seal");
            var colliders = seal == null ? System.Array.Empty<Collider>() : seal.GetComponentsInChildren<Collider>(true).Where(x => x.enabled && !x.isTrigger).ToArray();
            var gap = seal == null || module == null ? -1f : Vector3.Distance(seal.transform.position, module.EnterPoint.position);
            var origin = module == null ? Vector3.zero : module.ForceMovePoint.position + Vector3.up;
            var hitSeal = Physics.RaycastAll(origin, -module.EnterPoint.forward, 20f).Any(hit => seal != null && hit.transform.IsChildOf(seal.transform));
            Debug.Log($"[MAPSEALTEST] sequence={sequence} seals={seals} colliders={colliders.Length} connectorGap={gap:F5} blocksBackward={hitSeal}");
        }

        private static IEnumerator ValidateReconnectScenarioHost(string scenario)
        {
            var state = FindFirstObjectByType<MapTransitionNetworkState>();
            while (state == null || state.DoorState.Value != NetworkDoorState.Open) { yield return null; state = FindFirstObjectByType<MapTransitionNetworkState>(); }
            if (scenario == "reconnect-entering")
            {
                Debug.Log("[RECONNECTTEST] HOST_HOLD_ENTERING");
                yield break;
            }
            if (scenario == "expired")
            {
                SessionPlayerData disconnected;
                do
                {
                    yield return null;
                    disconnected = NetworkSessionManager.Instance.SessionPlayers.Values.FirstOrDefault(value => !value.connected && value.clientId != NetworkManager.ServerClientId);
                }
                while (disconnected == null);
                disconnected.disconnectedServerTime = NetworkManager.Singleton.ServerTime.Time - NetworkSessionManager.ReconnectWindowSeconds - 1d;
                Debug.Log($"[RECONNECTTEST] BACKDATED_EXPIRED session={disconnected.reconnectId} serverNow={NetworkManager.Singleton.ServerTime.Time:F3}");
                yield break;
            }

            var module = FindCurrentModule(state);
            yield return WalkLocalPlayerToZ(module.ForceMovePoint.position.z);
            while (state.CurrentStageState.Value == StageState.Entering) yield return null;

            if (scenario == "reconnect-map2")
            {
                state.RequestNextStage((MapId)state.CurrentMapId.Value);
                while (state.CurrentMapSequence.Value < 1 || state.DoorState.Value != NetworkDoorState.Open) yield return null;
                module = FindCurrentModule(state);
                yield return WalkLocalPlayerToZ(module.ForceMovePoint.position.z);
                Debug.Log($"[RECONNECTTEST] HOST_MAP2_READY sequence={state.CurrentMapSequence.Value} stage={state.CurrentStageState.Value}");
                yield break;
            }

            if (scenario == "reconnect-reveal") state.CurrentStageState.Value = StageState.Reveal;
            else if (scenario == "reconnect-completed") state.CurrentStageState.Value = StageState.Completed;
            Debug.Log($"[RECONNECTTEST] HOST_STAGE_READY scenario={scenario} stage={state.CurrentStageState.Value} sequence={state.CurrentMapSequence.Value}");
        }

        private static IEnumerator ValidateReconnectScenarioClient(string scenario, string roomCode)
        {
            MapTransitionNetworkState state;
            do { yield return null; state = FindFirstObjectByType<MapTransitionNetworkState>(); }
            while (state == null || state.DoorState.Value != NetworkDoorState.Open);

            if (scenario != "reconnect-entering" && scenario != "expired")
            {
                var module = FindCurrentModule(state);
                yield return WalkLocalPlayerToZ(module.ForceMovePoint.position.z);
                while (state.CurrentStageState.Value == StageState.Entering) yield return null;
            }

            if (scenario == "reconnect-reveal") while (state.CurrentStageState.Value != StageState.Reveal) yield return null;
            if (scenario == "reconnect-completed") while (state.CurrentStageState.Value != StageState.Completed) yield return null;

            var questionState = FindFirstObjectByType<StageQuestionNetworkState>();
            var originalQuestionDeadline = questionState == null ? 0d : questionState.QuestionDeadlineServerTime.Value;
            if (scenario == "reconnect-question-submitted")
            {
                questionState.SubmitAnswer(AnswerType.Equal);
                yield return new WaitForSeconds(.5f);
            }

            var reconnectDelay = scenario == "expired" || scenario == "reconnect-map2" ? 8f : 1f;
            yield return ReconnectClient(roomCode, scenario, reconnectDelay);
            if (scenario == "reconnect-question-submitted")
            {
                questionState = FindFirstObjectByType<StageQuestionNetworkState>();
                questionState.SubmitAnswer(AnswerType.First);
                yield return new WaitForSeconds(.5f);
                var localId = NetworkManager.Singleton.LocalClientId;
                var snapshot = default(StagePlayerSnapshot);
                for (var i = 0; i < questionState.Players.Count; i++) if (questionState.Players[i].ClientId == localId) snapshot = questionState.Players[i];
                Debug.Log($"[M4RECONNECT] deadlineBefore={originalQuestionDeadline:F3} deadlineAfter={questionState.QuestionDeadlineServerTime.Value:F3} submitted={snapshot.Submitted} answer={(AnswerType)snapshot.Answer} stage={state.CurrentStageState.Value}");
            }
        }

        private static IEnumerator ReconnectClient(string roomCode, string scenario, float reconnectDelay)
        {
            var manager = NetworkManager.Singleton;
            var oldClientId = manager.LocalClientId;
            Debug.Log($"[RECONNECTTEST] CLIENT_DISCONNECT scenario={scenario} oldClient={oldClientId}");
            manager.Shutdown();
            while (manager.ShutdownInProgress || manager.IsListening) yield return null;
            yield return new WaitForSecondsRealtime(reconnectDelay);
            NetworkSessionManager.Instance.JoinRoom(roomCode, "UntrustedReconnectName");
            var timeout = Time.realtimeSinceStartup + 12f;
            while (!manager.IsConnectedClient && Time.realtimeSinceStartup < timeout) yield return null;
            if (!manager.IsConnectedClient)
            {
                Debug.Log($"[RECONNECTTEST] CLIENT_REJECTED scenario={scenario} reason='{manager.DisconnectReason}'");
                yield break;
            }

            while (manager.LocalClient == null || manager.LocalClient.PlayerObject == null) yield return null;
            yield return new WaitForSeconds(1f);
            var player = manager.LocalClient.PlayerObject.GetComponent<NetworkLobbyPlayer>();
            var state = FindFirstObjectByType<MapTransitionNetworkState>();
            Debug.Log($"[RECONNECTTEST] CLIENT_REJOINED scenario={scenario} oldClient={oldClientId} newClient={manager.LocalClientId} name='{player.PlayerName.Value}' position={player.transform.position} stage={state?.CurrentStageState.Value} sequence={state?.CurrentMapSequence.Value}");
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

        private static IEnumerator WalkLocalPlayerTo(Vector3 target)
        {
            var player = FindObjectsByType<NetworkLobbyPlayer>(FindObjectsSortMode.None).FirstOrDefault(p => p.IsOwner);
            var controller = player == null ? null : player.GetComponent<CharacterController>();
            var movement = player == null ? null : player.GetComponent<IllusionGame.Player.FirstPersonController>();
            if (movement != null) movement.enabled = false;
            target.y = player == null ? target.y : player.transform.position.y;
            var lateral = player == null ? target : new Vector3(target.x, target.y, player.transform.position.z);
            foreach (var destination in new[] { lateral, target })
            {
                var timeout = Time.realtimeSinceStartup + 8f;
                while (player != null && Vector3.Distance(player.transform.position, destination) > .1f && Time.realtimeSinceStartup < timeout)
                {
                    var delta = Vector3.MoveTowards(player.transform.position, destination, 5f * Time.deltaTime) - player.transform.position;
                    if (controller != null && controller.enabled) controller.Move(delta); else player.transform.position += delta;
                    yield return null;
                }
            }
            if (movement != null) movement.enabled = true;
            Debug.Log($"[M5TEST] Local player crossed portal target={target} actual={player?.transform.position}");
        }

        private static IEnumerator CrossPortalTrigger(Transform portal)
        {
            var player = FindObjectsByType<NetworkLobbyPlayer>(FindObjectsSortMode.None).FirstOrDefault(p => p.IsOwner);
            var controller = player == null ? null : player.GetComponent<CharacterController>();
            var movement = player == null ? null : player.GetComponent<IllusionGame.Player.FirstPersonController>();
            if (player == null || portal == null) yield break;

            if (movement != null) movement.enabled = false;
            if (controller != null) controller.enabled = false;
            var direction = portal.forward;
            direction.y = 0f;
            direction.Normalize();
            player.transform.position = portal.position - direction * 1.25f + Vector3.up * .08f;
            if (controller != null) controller.enabled = true;
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();

            var target = portal.position + direction * 1.25f + Vector3.up * .08f;
            var timeout = Time.realtimeSinceStartup + 4f;
            while (Vector3.Dot(target - player.transform.position, direction) > .05f && Time.realtimeSinceStartup < timeout)
            {
                var delta = direction * Mathf.Min(3f * Time.deltaTime, Vector3.Distance(player.transform.position, target));
                if (controller != null && controller.enabled) controller.Move(delta);
                else player.transform.position += delta;
                yield return null;
            }

            if (movement != null) movement.enabled = true;
            Debug.Log($"[M5TEST] Local player crossed portal target={target} actual={player.transform.position}");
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
