public interface IGameInteractable { string Prompt { get; } bool CanInteract(GameInventory inventory); void Interact(GameInventory inventory); }

/// <summary>Optional feedback for nearby objects that can be examined but are currently unavailable.</summary>
public interface IBlockedGameInteractable
{
    string BlockedPrompt { get; }
    void OnBlockedInteract(GameInventory inventory);
}
