using UnityEngine;

/// <summary>Small editable light switch for guest rooms and motel set dressing.</summary>
public sealed class LightSwitchInteractable : MonoBehaviour, IGameInteractable
{
    [SerializeField] Light[] lights = System.Array.Empty<Light>();
    [SerializeField] GameObject[] objectsToggledWithLights = System.Array.Empty<GameObject>();
    [SerializeField] bool startsOn;
    bool isOn;
    public string Prompt => isOn ? "Turn lights off" : "Turn lights on";
    void Awake() { isOn = startsOn; Apply(); }
    public bool CanInteract(GameInventory inventory) => true;
    public void Interact(GameInventory inventory)
    {
        isOn = !isOn;
        Apply();
        GameAudioDirector.Play(GameAudioCue.SwitchToggle, transform.position);
    }
    void Apply()
    {
        foreach (var target in lights) if (target) target.enabled = isOn;
        foreach (var target in objectsToggledWithLights) if (target) target.SetActive(isOn);
    }
}
