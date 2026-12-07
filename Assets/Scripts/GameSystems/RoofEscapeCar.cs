using UnityEngine;

public sealed class RoofEscapeCar : MonoBehaviour, IGameInteractable
{
    public const string ReturnFlag = "ReturnedFromPoolSink";
    public RooftopGiant giant;
    public string Prompt => "Get in the car";
    public bool CanInteract(GameInventory inventory) => inventory && (giant ? giant.CanEscape : GameSaveSystem.HasStoryFlag(ReturnFlag));
    public void Interact(GameInventory inventory)
    {
        if (!CanInteract(inventory)) return;
        var motor = inventory.GetComponentInParent<SimpleFpsMotor>();
        if (motor)
        {
            motor.Teleport(transform.TransformPoint(new Vector3(0f, .45f, -.18f)), transform.rotation);
            motor.enabled = false;
        }
        if (giant) giant.Escape();
        else
        {
            GameObjectiveSystem.Instance?.CompleteObjective("ReachTheCar");
            FindAnyObjectByType<GameSessionManager>()?.ShowEnding();
        }
    }
}
