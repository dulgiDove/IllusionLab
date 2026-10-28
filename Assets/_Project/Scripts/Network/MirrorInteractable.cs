using IllusionGame.Player;
using IllusionGame.UI;
using UnityEngine;

namespace IllusionGame.Networking
{
    public sealed class MirrorInteractable : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => "Change player name";
        public void Interact(GameObjectInteractor interactor) => LobbyUIController.Instance?.OpenNamePanel();
    }
}
