using System.Collections;
using UnityEngine;

public sealed class MorningPhoneEncounter : MonoBehaviour
{
    [SerializeField] Transform drawerStand, bed, sink;
    [SerializeField] GameObject closedPhone, shotgunPickup, mimicPrefab;
    [SerializeField] AudioClip ring, warning, snap;
    [SerializeField, Min(0f)] float chaseDelay = 1f;

    [Header("Hallway vent ambush")]
    [SerializeField] Transform exitDoor;
    public const string ExitFlag = "MorningRoomExited";
    public static event System.Action RoomExited;
    Transform walker;
    DoorInteractable bedroomExit;
    SimpleFpsMotor pickupCamera;
    Vector3 previousFoot;
    bool trackingExit, ambushArmed, released;

    const string AwakeFlag = "BedroomPhoneAwake", CallFlag = "BedroomWarningFinished";
    const string GunFlag = "BedroomDrawerGunTaken", DeadFlag = "BedroomPhoneDefeated";
    const string WarningText = "This is a trap. You need to get out. It's not safe here. GET OUT!!";
    GameObject phone, gun, enemy;
    DrawerInteractable drawer;
    AudioSource speaker;
    BoxCollider answerBox;
    BedroomInteraction bedAction;

    void Awake()
    {
        if (exitDoor) bedroomExit = exitDoor.GetComponent<DoorInteractable>();
        drawer = drawerStand.GetComponent<DrawerInteractable>();
        drawer.enabled = false;
        drawerStand.GetComponent<BoxCollider>().isTrigger = true;
        foreach (var loot in drawerStand.GetComponentsInChildren<PickupInteractable>(true))
            loot.gameObject.SetActive(false);

        phone = Instantiate(closedPhone, drawerStand.TransformPoint(Vector3.up * .5f), drawerStand.rotation);
        var mimicVisual = mimicPrefab.GetComponentInChildren<Animation>(true);
        phone.transform.localScale = mimicVisual.transform.lossyScale;
        phone.transform.SetParent(transform, true);
        answerBox = phone.AddComponent<BoxCollider>();
        answerBox.center = Vector3.up * .06f;
        answerBox.size = new Vector3(.36f, .18f, .32f);
        answerBox.isTrigger = true;
        phone.AddComponent<BedroomInteraction>().Configure("Answer phone", Answer);
        speaker = phone.AddComponent<AudioSource>();
        speaker.playOnAwake = false;
        speaker.spatialBlend = .75f;
        speaker.minDistance = 1.5f;
        speaker.maxDistance = 15f;
        bedAction = Response(bed, "Sleep", "I can't sleep right now.");
        Response(sink, "Wash face", "I can't wash my face right now.");
    }

    static BedroomInteraction Response(Transform prop, string prompt, string text)
    {
        var action = prop.gameObject.AddComponent<BedroomInteraction>();
        prop.GetComponent<BoxCollider>().isTrigger = true;
        action.Configure(prompt, () => GameObjectiveSystem.Instance?.ShowSubtitle(text, 2.5f));
        return action;
    }

    void OnEnable()
    {
        GameObjectiveSystem.ObjectiveCompleted += OnObjective;
        RunProgress.RunReset += Restore;
    }
    void OnDisable()
    {
        GameObjectiveSystem.ObjectiveCompleted -= OnObjective;
        RunProgress.RunReset -= Restore;
    }
    void Start() => Restore();

    void OnObjective(string id)
    {
        if (id != "Sleep") return;
        RunProgress.MarkStoryFlag(AwakeFlag);
        Restore();
    }

    void Restore()
    {
        StopAllCoroutines();
        if (pickupCamera) pickupCamera.EndPhoneShot();
        speaker.Stop();
        if (gun) { gun.SetActive(false); Destroy(gun); }
        if (enemy) { enemy.SetActive(false); Destroy(enemy); }
        bool awake = RunProgress.HasStoryFlag(AwakeFlag);
        bool defeated = RunProgress.HasStoryFlag(DeadFlag);
        if (bedroomExit) bedroomExit.SetEncounterLocked(!defeated);
        trackingExit = false;
        ambushArmed = awake && defeated && exitDoor;
        released = awake && RunProgress.HasStoryFlag(ExitFlag);
        bool finished = awake && RunProgress.HasStoryFlag(CallFlag);
        bool armed = finished && RunProgress.HasStoryFlag(GunFlag);
        bedAction.enabled = awake;
        answerBox.enabled = awake && !finished;
        phone.SetActive(!armed);
        drawer.SetSlideFraction(finished ? 1f : 0f);
        if (GameObjectiveSystem.Instance) GameObjectiveSystem.Instance.HideObjectiveHud = awake && !finished;
        if (armed)
        {
            if (!defeated) ReleaseMimic();
        }
        else if (finished) PlaceGun();
        else if (awake)
        {
            speaker.clip = ring;
            speaker.loop = true;
            speaker.Play();
        }
    }

    void Update()
    {
        if (!ambushArmed || released || Time.timeScale == 0f) return;
        if (!walker)
        {
            var actor = GameObject.FindGameObjectWithTag("Player");
            if (!actor) return;
            walker = actor.transform;
            trackingExit = false;
        }
        Vector3 foot = exitDoor.InverseTransformPoint(walker.position);
        if (trackingExit && previousFoot.z >= -.18f && foot.z < -.18f &&
            Vector3.Distance(foot, previousFoot) < 3f)
        {
            Vector3 crossing = Vector3.Lerp(previousFoot, foot,
                Mathf.InverseLerp(previousFoot.z, foot.z, -.18f));
            if (crossing.x >= -.3f && crossing.x <= 1.5f && Mathf.Abs(crossing.y) < 2.5f)
            {
                released = true;
                RunProgress.MarkStoryFlag(ExitFlag);
                RoomExited?.Invoke();
            }
        }
        trackingExit = true;
        previousFoot = foot;
    }

    void Answer()
    {
        if (!answerBox.enabled) return;
        answerBox.enabled = false;
        speaker.Stop();
        speaker.loop = false;
        speaker.clip = warning;
        speaker.Play();
        GameObjectiveSystem.Instance?.ShowSubtitle(WarningText, warning.length);
        StartCoroutine(WarningAndDrawer());
    }

    IEnumerator WarningAndDrawer()
    {
        yield return new WaitForSeconds(warning.length);
        RunProgress.MarkStoryFlag(CallFlag);
        var objectives = GameObjectiveSystem.Instance;
        if (objectives)
        {
            objectives.HideObjectiveHud = false;
            objectives.SetObjective("EscapeBedroomPhone", "RUN", true);
        }
        GameAudioDirector.Play(GameAudioCue.DrawerOpen, drawerStand.position);
        for (float t = 0f; t < 1f; t += Time.deltaTime / .32f)
        {
            drawer.SetSlideFraction(Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        drawer.SetSlideFraction(1f);
        PlaceGun();
    }

    void PlaceGun()
    {
        gun = Instantiate(shotgunPickup, drawerStand.TransformPoint(new Vector3(0f, .18f, .66f)),
            drawerStand.rotation * Quaternion.Euler(0f, 90f, 0f), transform);
        gun.transform.localScale = Vector3.one * .65f;
        foreach (var hitbox in gun.GetComponentsInChildren<Collider>()) hitbox.isTrigger = true;
        gun.GetComponent<PickupInteractable>().Collected += OnGunTaken;
    }

    void OnGunTaken()
    {
        RunProgress.MarkStoryFlag(GunFlag);
        var player = GameObject.FindGameObjectWithTag("Player");
        pickupCamera = player ? player.GetComponentInChildren<SimpleFpsMotor>() : null;
        if (pickupCamera) pickupCamera.BeginPhoneShot(phone.transform, snap.length + chaseDelay + .75f);
        speaker.PlayOneShot(snap);
        StartCoroutine(BreakAway());
    }

    IEnumerator BreakAway()
    {
        yield return new WaitForSeconds(snap.length + chaseDelay);
        ReleaseMimic();
    }

    void ReleaseMimic()
    {
        enemy = Instantiate(mimicPrefab, phone.transform.position, phone.transform.rotation);
        if (!enemy.activeSelf)
        {
            Destroy(enemy);
            phone.SetActive(true);
            StartCoroutine(RetryRelease());
            return;
        }
        phone.SetActive(false);
        var mimic = enemy.GetComponent<RotaryStalker>();
        if (pickupCamera) pickupCamera.FollowPhoneShot(mimic);
        mimic.RevealInBedroom();
        enemy.GetComponent<EnemyHealth>().Died += RecordDefeat;
    }

    IEnumerator RetryRelease()
    {
        while (EnemyPopulationBudget.ActiveCount >= EnemyPopulationBudget.GlobalLimit)
            yield return new WaitForSeconds(.5f);
        ReleaseMimic();
    }

    void RecordDefeat()
    {
        RunProgress.MarkStoryFlag(DeadFlag);
        if (bedroomExit) bedroomExit.SetEncounterLocked(false);
        ambushArmed = exitDoor;
    }
}
