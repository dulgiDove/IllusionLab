using System;
using System.Collections;
using IllusionGame.Player;
using IllusionGame.Map;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace IllusionGame.Networking
{
    public sealed class NetworkLobbyPlayer : NetworkBehaviour
    {
        public static event Action PlayersChanged;
        public readonly NetworkVariable<FixedString64Bytes> PlayerName = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<Vector3> forcedPosition = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> forceMoveSequence = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        [SerializeField] private FirstPersonController movement;
        [SerializeField] private GameObjectInteractor interactor;
        [SerializeField] private PlayerInput playerInput;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private AudioListener audioListener;
        [SerializeField] private Canvas playerHud;
        [SerializeField] private Transform visualRoot;

        public override void OnNetworkSpawn()
        {
            var local = IsOwner;
            movement.enabled = false;
            interactor.enabled = false;
            playerInput.enabled = local;
            if (local) playerInput.ActivateInput();
            playerCamera.enabled = local;
            audioListener.enabled = local;
            playerHud.enabled = local;
            if (visualRoot != null)
                foreach (var renderer in visualRoot.GetComponentsInChildren<Renderer>(true)) renderer.enabled = !local;
            PlayerName.OnValueChanged += OnNameChanged;
            forceMoveSequence.OnValueChanged += OnForceMoveSequenceChanged;

            if (local && forceMoveSequence.Value > 0)
            {
                ApplyForcedPosition(forcedPosition.Value);
            }

            if (IsServer)
            {
                var data = NetworkSessionManager.Instance?.GetSessionPlayer(OwnerClientId);
                PlayerName.Value = data?.playerName ?? $"Player{OwnerClientId + 1:00}";
            }
            PlayersChanged?.Invoke();
            Debug.Log($"[M2] Player spawned owner={OwnerClientId} local={local} name='{PlayerName.Value}' visualVisible={!local}");
            Debug.Log($"[M2] Input owner={OwnerClientId} PlayerInput={playerInput.enabled} map={playerInput.currentActionMap?.name ?? "<none>"} devices={playerInput.devices.Count}");
            if (local) StartCoroutine(EnableLocalControlInLobby());
        }

        public override void OnNetworkDespawn()
        {
            PlayerName.OnValueChanged -= OnNameChanged;
            forceMoveSequence.OnValueChanged -= OnForceMoveSequenceChanged;
            PlayersChanged?.Invoke();
        }

        public void RequestNameChange(string requestedName)
        {
            if (!IsOwner) return;
            ChangeNameRpc(requestedName ?? string.Empty);
        }

        [Rpc(SendTo.Server)]
        private void ChangeNameRpc(string requestedName)
        {
            var clean = requestedName.Trim();
            if (clean.Length == 0) return;
            clean = clean.Substring(0, Mathf.Min(clean.Length, 16));
            PlayerName.Value = clean;
            NetworkSessionManager.Instance?.UpdateSessionName(OwnerClientId, clean);
            Debug.Log($"[M2] Name synchronized owner={OwnerClientId} name='{clean}'");
        }

        private void OnNameChanged(FixedString64Bytes previous, FixedString64Bytes current)
        {
            PlayersChanged?.Invoke();
        }

        public void ServerForceMove(Vector3 position)
        {
            if (!IsServer) return;
            forcedPosition.Value = position;
            forceMoveSequence.Value++;
            ApplyForcedPosition(position);
        }

        public void ServerDeliverReconnectId(string reconnectId)
        {
            if (!IsServer || string.IsNullOrWhiteSpace(reconnectId)) return;
            ReceiveReconnectIdRpc(reconnectId, RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void ReceiveReconnectIdRpc(string reconnectId, RpcParams rpcParams = default)
        {
            if (IsOwner) NetworkSessionManager.Instance?.StoreLocalReconnectId(reconnectId);
        }

        private void OnForceMoveSequenceChanged(int previous, int current)
        {
            if (IsOwner) ApplyForcedPosition(forcedPosition.Value);
        }

        private void ApplyForcedPosition(Vector3 position)
        {
            var wasEnabled = movement.enabled;
            movement.enabled = false;
            var controller = GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            transform.position = position;
            if (controller != null) controller.enabled = true;
            movement.enabled = wasEnabled;
        }

        private IEnumerator EnableLocalControlInLobby()
        {
            while (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Lobby") yield return null;
            yield return null;
            var mapState = FindFirstObjectByType<MapTransitionNetworkState>();
            if (mapState == null || mapState.CurrentMapId.Value == (int)MapId.None)
                transform.position = new Vector3(((int)OwnerClientId % 2) * 2f - 1f, 0.05f, -3f + ((int)OwnerClientId / 2) * 2f);
            movement.enabled = true;
            interactor.enabled = true;
        }
    }
}
