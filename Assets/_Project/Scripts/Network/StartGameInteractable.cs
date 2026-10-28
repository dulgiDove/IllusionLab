using IllusionGame.Player;
using Unity.Netcode;
using UnityEngine;

namespace IllusionGame.Networking
{
    public sealed class StartGameInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private LobbyNetworkState lobbyState;
        public string InteractionPrompt => NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost ? "Start game" : "Host only";
        public void Interact(GameObjectInteractor interactor)
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost) lobbyState.RequestStartGame();
        }
    }
}
