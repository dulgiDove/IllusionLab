using Unity.Netcode;
using UnityEngine;
using IllusionGame.Map;

namespace IllusionGame.Networking
{
    public sealed class LobbyNetworkState : NetworkBehaviour
    {
        public readonly NetworkVariable<bool> IsPlaying = new(false);
        [SerializeField] private MapTransitionNetworkState mapTransition;

        public void RequestStartGame()
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost) StartGameRpc();
        }

        [Rpc(SendTo.Server)]
        private void StartGameRpc()
        {
            if (IsPlaying.Value) return;
            IsPlaying.Value = true;
            NetworkSessionManager.Instance?.SetGameStarted();
            mapTransition.ServerStartFirstMap();
        }
    }
}
