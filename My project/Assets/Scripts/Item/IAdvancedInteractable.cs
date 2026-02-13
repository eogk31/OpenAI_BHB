public interface IAdvancedInteractable : IInteractable
{
    InteractionType InteractionType { get; }
    InteractionMode InteractionMode { get; }

    void BeginInteraction();
    void ContinueInteraction(float heldTime);
    void EndInteraction();
}

public enum InteractionType
{
    Generic,
    ItemPickup,
    NotPickableItem
}

public enum InteractionMode
{
    Instant,
    Hold
}