public interface IGameInteractable { string Prompt { get; } bool CanInteract(GameInventory inventory); void Interact(GameInventory inventory); }
