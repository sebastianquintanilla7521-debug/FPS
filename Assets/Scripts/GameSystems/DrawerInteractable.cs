using System.Collections;
using UnityEngine;

/// <summary>Reusable slide or hinge drawer with optional lock, loot reveal and audio.</summary>
public sealed class DrawerInteractable : MonoBehaviour, IGameInteractable
{
    public enum Motion { Slide, Hinge }
    [SerializeField] Transform movingPart;
    [SerializeField] string modelDrawerPath;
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
    float slideFraction;
    Coroutine motionRoutine;

    void Awake() => Initialize();

    void Initialize()
    {
        if (initialized) return;
        if (!string.IsNullOrEmpty(modelDrawerPath))
        {
            movingPart = transform.Find(modelDrawerPath);
            if (!movingPart) throw new MissingReferenceException("Missing drawer mesh: " + modelDrawerPath);
            // Let the player aim at the extended drawer even outside the cabinet collider.
            if (movingPart.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh &&
                !movingPart.GetComponent<Collider>())
            {
                var hitbox = movingPart.gameObject.AddComponent<BoxCollider>();
                hitbox.isTrigger = true;
                hitbox.center = filter.sharedMesh.bounds.center;
                hitbox.size = filter.sharedMesh.bounds.size;
            }
            foreach (var item in revealWhenOpened)
                if (item) item.transform.SetParent(movingPart, true);
        }
        if (!movingPart) movingPart = transform;
        closedPosition = movingPart.localPosition;
        closedRotation = movingPart.localRotation;
        Vector3 travel = string.IsNullOrEmpty(modelDrawerPath) ? openOffset :
            movingPart.parent.InverseTransformVector(transform.TransformVector(openOffset));
        openedPosition = motion == Motion.Slide ? closedPosition + travel : closedPosition;
        openedRotation = motion == Motion.Hinge ? closedRotation * Quaternion.Euler(openEuler) : closedRotation;
        if (revealWhenOpened != null) foreach (var item in revealWhenOpened) if (item) item.SetActive(false);
        initialized = true;
    }

    public void SetSlideFraction(float amount)
    {
        if (!initialized) Initialize();
        slideFraction = Mathf.Clamp01(amount);
        movingPart.localPosition = Vector3.Lerp(closedPosition, openedPosition, slideFraction);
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
        if (motion == Motion.Slide)
        {
            float target = open ? 1f : 0f;
            while (slideFraction != target)
            {
                SetSlideFraction(Mathf.MoveTowards(slideFraction, target, Time.deltaTime * moveSpeed));
                yield return null;
            }
        }
        else
        {
            Quaternion target = open ? openedRotation : closedRotation;
            while (Quaternion.Angle(movingPart.localRotation, target) > .5f)
            {
                movingPart.localRotation = Quaternion.Slerp(movingPart.localRotation, target, Time.deltaTime * moveSpeed);
                yield return null;
            }
            movingPart.localRotation = target;
        }
        motionRoutine = null;
    }
}
