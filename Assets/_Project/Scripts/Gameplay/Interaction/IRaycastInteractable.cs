namespace ArenaSurvival.Gameplay.Interaction
{
    public interface IRaycastInteractable
    {
        string InteractionPrompt { get; }

        bool CanInteract { get; }

        void Interact();
    }
}
