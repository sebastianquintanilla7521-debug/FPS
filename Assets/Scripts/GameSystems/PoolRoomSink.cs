using UnityEngine;

[RequireComponent(typeof(SinkWashSequence))]
public sealed class PoolRoomSink : MonoBehaviour, IGameInteractable
{
    [Tooltip("The first motel room sink in this scene.")]
    [SerializeField] GameObject originalRoomSink;
    [SerializeField] Transform redDoor;
    public const string WashObjective = "PoolRoomWash";
    Renderer doorPanel;
    bool sawDoor;
    SinkWashSequence destination;
    SinkWashSequence wash;
    void Awake()
    {
        if (!redDoor)
        {
            var namedDoor = GameObject.Find("POOLROOMDREDDOOR");
            if (namedDoor) redDoor = namedDoor.transform;
        }
        if (redDoor)
        {
            foreach (var panel in redDoor.GetComponentsInChildren<MeshRenderer>())
            {
                if (!panel.enabled) continue;
                if (!doorPanel || panel.bounds.size.sqrMagnitude > doorPanel.bounds.size.sqrMagnitude)
                    doorPanel = panel;
            }
        }
        wash = GetComponent<SinkWashSequence>();
        if (originalRoomSink) destination = originalRoomSink.GetComponent<SinkWashSequence>();
    }

    void OnEnable()
    {
        Restore();
        GameSaveSystem.SaveStateRestored += Restore;
    }
    void OnDisable() => GameSaveSystem.SaveStateRestored -= Restore;
    void Restore() => sawDoor = GameSaveSystem.HasStoryFlag("SawPoolDoor") || GameSaveSystem.HasStoryFlag("MotelGiantRevealed");

    void Update()
    {
        if (sawDoor || !doorPanel || !doorPanel.enabled || Time.timeScale == 0f) return;
        var cam = Camera.main;
        if (!cam || !GameObjectiveSystem.Instance) return;
        var bounds = doorPanel.bounds;
        for (int i = -1; i <= 1; i++)
        {
            Vector3 point = bounds.center + Vector3.up * (bounds.extents.y * .7f * i);
            Vector3 viewport = cam.WorldToViewportPoint(point);
            if (viewport.z <= cam.nearClipPlane || viewport.z > 32f || viewport.x <= 0 || viewport.x >= 1 || viewport.y <= 0 || viewport.y >= 1) continue;
            if (!Physics.Linecast(cam.transform.position, point, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                hit.transform.IsChildOf(redDoor))
            {
                sawDoor = true;
                GameSaveSystem.MarkStoryFlag("SawPoolDoor");
                GameObjectiveSystem.Instance.HideObjectiveHud = false;
                GameObjectiveSystem.Instance.SetObjective(WashObjective, "Wash your face.", true);
                return;
            }
        }
    }

    SinkWashSequence Destination => destination ? destination : SinkWashSequence.OriginalSink;

    public string Prompt => "Wash face";
    public bool CanInteract(GameInventory inventory) => inventory && (!redDoor || sawDoor) && !wash.IsPlaying && Destination;
    public void Interact(GameInventory inventory)
    {
        if (CanInteract(inventory)) wash.Play(inventory, null, Destination);
    }
}
