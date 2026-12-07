public interface IGameInteractable { string Prompt { get; } bool CanInteract(GameInventory inventory); void Interact(GameInventory inventory); }

public interface IBlockedGameInteractable
{
    string BlockedPrompt { get; }
    void OnBlockedInteract(GameInventory inventory);
}
