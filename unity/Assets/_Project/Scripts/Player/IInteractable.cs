namespace WhisperingWilds.Player
{
    public enum InteractionType
    {
        None = 0,
        Talk = 1,
        Inspect,
        Open,
        Pickup,
        Read,
        Collect,
        Photograph,
        Sit,
        Investigate
    }

    /// <summary>
    /// Core interaction contract implemented by NPCs, clues, doors, and props.
    /// </summary>
    public interface IInteractable
    {
        string InteractionPrompt { get; }
        InteractionType Type { get; }
        bool CanInteract(PlayerInteractor interactor);
        void Interact(PlayerInteractor interactor);
        void OnFocusEnter();
        void OnFocusExit();
    }
}
