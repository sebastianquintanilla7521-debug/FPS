using System.Collections;
using UnityEngine;

/// <summary>Reusable slide or hinge drawer with optional lock, loot reveal and audio.</summary>
public sealed class DrawerInteractable : MonoBehaviour, IGameInteractable
{
    public enum Motion { Slide, Hinge }
    [SerializeField] Transform movingPart;
    [SerializeField] Motion motion = Motion.Slide;
    [SerializeField] Vector3 openOffset = new Vector3(0f, 0f, .45f);
    [SerializeField] Vector3 openEuler = new Vector3(-75f, 0f, 0f);
    [SerializeField, Min(.1f)] float moveSpeed = 3.5f;
    [SerializeField] bool locked;
    [SerializeField] string requiredKeyId = "RoomKey";
    [SerializeField] GameObject[] revealWhenOpened;
    [SerializeField] ObjectiveRelay objectiveRelay;
    Vector3 closedPosition, openedPosition;
    Quaternion closedRotation, openedRotation;
    bool open, initialized;
    Coroutine motionRoutine;

    void Awake()
    {
        if (!movingPart) movingPart = transform;
        closedPosition = movingPart.localPosition;
        closedRotation = movingPart.localRotation;
        openedPosition = closedPosition + openOffset;
        openedRotation = closedRotation * Quaternion.Euler(openEuler);
        if (revealWhenOpened != null) foreach (var item in revealWhenOpened) if (item) item.SetActive(false);
        initialized = true;
    }

    public string Prompt => locked ? "Unlock drawer" : open ? "Close drawer" : "Open drawer";
    public bool CanInteract(GameInventory inventory) => !locked || (inventory && inventory.HasKey(requiredKeyId));

    public void Interact(GameInventory inventory)
    {
        if (!CanInteract(inventory)) return;
        if (locked)
        {
            locked = false;
            GameAudioDirector.Play(GameAudioCue.KeyUnlock, transform.position);
        }
        open = !open;
        if (motionRoutine != null) StopCoroutine(motionRoutine);
        motionRoutine = StartCoroutine(Animate());
        GameAudioDirector.Play(open ? GameAudioCue.DrawerOpen : GameAudioCue.DrawerClose, transform.position);
        if (open)
        {
            if (revealWhenOpened != null) foreach (var item in revealWhenOpened) if (item) item.SetActive(true);
            if (objectiveRelay) objectiveRelay.Fire();
        }
    }

    IEnumerator Animate()
    {
        if (!initialized || !movingPart) yield break;
        Vector3 targetPosition = open ? openedPosition : closedPosition;
        Quaternion targetRotation = open ? openedRotation : closedRotation;
        while ((movingPart.localPosition - targetPosition).sqrMagnitude > .0001f || Quaternion.Angle(movingPart.localRotation, targetRotation) > .5f)
        {
            float step = Time.deltaTime * moveSpeed;
            movingPart.localPosition = Vector3.Lerp(movingPart.localPosition, targetPosition, step);
            movingPart.localRotation = Quaternion.Slerp(movingPart.localRotation, targetRotation, step);
            yield return null;
        }
        movingPart.localPosition = targetPosition;
        movingPart.localRotation = targetRotation;
        motionRoutine = null;
    }
}
