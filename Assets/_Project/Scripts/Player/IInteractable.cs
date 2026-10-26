namespace IllusionGame.Player
{
    public interface IInteractable
    {
        string InteractionPrompt { get; }
        void Interact(GameObjectInteractor interactor);
    }
}
