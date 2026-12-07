using System.Collections;
using UnityEngine;

public sealed class DrawerInteractable : MonoBehaviour, IGameInteractable
{
    [SerializeField] Transform movingPart;
    [SerializeField] string modelDrawerPath;
    [SerializeField] Vector3 openOffset = new Vector3(0f, 0f, .45f);
    [SerializeField, Min(.1f)] float moveSpeed = 3.5f;
    [SerializeField] bool locked;
    [SerializeField] string requiredKeyId = "RoomKey";
    [SerializeField] GameObject[] revealWhenOpened;
    [SerializeField] ObjectiveRelay objectiveRelay;
    Vector3 closedPosition, openedPosition;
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
        Vector3 travel = string.IsNullOrEmpty(modelDrawerPath) ? openOffset :
            movingPart.parent.InverseTransformVector(transform.TransformVector(openOffset));
        openedPosition = closedPosition + travel;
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
        float target = open ? 1f : 0f;
        while (slideFraction != target)
        {
            SetSlideFraction(Mathf.MoveTowards(slideFraction, target, Time.deltaTime * moveSpeed));
            yield return null;
        }
        motionRoutine = null;
    }
}
