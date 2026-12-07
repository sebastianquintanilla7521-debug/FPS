using System;
using UnityEngine;

public sealed class BedroomInteraction : MonoBehaviour, IGameInteractable
{
    public string Prompt { get; private set; }
    Action onUse;
    public void Configure(string prompt, Action action)
    {
        Prompt = prompt;
        onUse = action;
    }
    public bool CanInteract(GameInventory inventory) => isActiveAndEnabled && onUse != null;
    public void Interact(GameInventory inventory)
    {
        if (!CanInteract(inventory)) return;
        onUse();
    }
}
