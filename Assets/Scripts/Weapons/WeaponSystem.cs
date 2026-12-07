using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponSystem : MonoBehaviour
{
    [Header("Shared References")][SerializeField] Camera playerCamera;
    [Header("Starting Loadout")][SerializeField, Min(0)] int startingSpareMagazines = 10;
    [Header("Shotgun")][SerializeField] ShotgunWeaponView shotgunView;
    [SerializeField, Min(.05f)] float shotgunFireDelay = .55f;
    [SerializeField] float shotgunMaxRange = 18f;
    [SerializeField, Range(1, 16)] int shotgunPellets = 6;
    [Header("Shotgun Damage")][SerializeField, Min(1)] int shotgunBodyDamagePerShell = 80;
    [SerializeField, Range(0, 30)] float shotgunSpreadDegrees = 4f;
    [SerializeField, Min(1)] int shotgunMagazineSize = 8;
    int shotgunReserve;
    float shotgunHitUntil;
    ParticleSystem impactParticles;
    [SerializeField, Min(.05f)] float shellInsertSeconds = .32f;

    int shotgunAmmo;
    bool ownsShotgun;
    float nextShot, baseFov = 60f;
    bool reloading;
    Coroutine reloadRoutine;
    SimpleFpsMotor motor;
    InputAction zoomAction;
    public bool IsAiming { get; private set; }


    void Awake()
    {
        zoomAction = new InputAction("Zoom", InputActionType.Button);
        zoomAction.AddBinding("<Mouse>/rightButton");
        zoomAction.AddBinding("<Gamepad>/leftTrigger");
        motor = GetComponentInParent<SimpleFpsMotor>();
        if (!playerCamera) playerCamera = GetComponentInChildren<Camera>();
        if (playerCamera) baseFov = playerCamera.fieldOfView;
        if (!shotgunView && playerCamera) shotgunView = playerCamera.GetComponentInChildren<ShotgunWeaponView>(true);
        ResetForNewGame();
    }

    void OnEnable() => zoomAction.Enable();
    void OnDisable()
    {
        zoomAction.Disable();
        SetZoom(false);
    }
    void OnDestroy() => zoomAction.Dispose();

    void SetZoom(bool zoomedIn)
    {
        IsAiming = zoomedIn;
        if (playerCamera) playerCamera.fieldOfView = zoomedIn ? baseFov * .75f : baseFov;
    }

    void Update()
    {
        if (Time.timeScale <= 0 || GameHUDVisibility.RoofShotActive) return;
        if (!playerCamera) playerCamera = Camera.main;
        if (GameHUDVisibility.PhoneShotActive && motor && playerCamera)
        {
            playerCamera.fieldOfView = baseFov * (1f - .16f * motor.PhoneZoom);
            return;
        }
        SetZoom(ownsShotgun && zoomAction.WasPressedThisFrame() ? !IsAiming : IsAiming);
        if (!ownsShotgun) return;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) FireShotgun();
        if (GameBindings.Pressed(GameBindings.Reload)) Reload();
    }

    void FireShotgun()
    {
        if (shotgunAmmo <= 0 || reloading || Time.time < nextShot || !playerCamera) return;
        nextShot = Time.time + shotgunFireDelay; shotgunAmmo--;
        GameAudioDirector.Play(GameAudioCue.ShotgunFire, playerCamera.transform.position);
        if (shotgunView)
        {
            shotgunView.PlayFireRecoil();
            shotgunView.PlayMuzzleFlash();
        }
        var hitTargets = new HashSet<EnemyHealth>();
        var giant = RooftopGiant.Current;
        bool bossInFight = giant && giant.CanTakeShot;
        int bossPellets = 0;
        float traceRange = bossInFight ? Mathf.Max(shotgunMaxRange, 100f) : shotgunMaxRange;
        float patternAngle = Random.Range(0f, Mathf.PI * 2f);
        float coneRadius = Mathf.Tan(shotgunSpreadDegrees * Mathf.Deg2Rad);
        for (int i = 0; i < shotgunPellets; i++)
        {
            float angle = patternAngle + (i - 1) * Mathf.PI * 2f / Mathf.Max(1, shotgunPellets - 1);
            float radius = i == 0 ? 0f : coneRadius * Random.Range(.65f, 1f);
            Vector2 spread = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            Vector3 direction = (playerCamera.transform.forward + playerCamera.transform.right * spread.x + playerCamera.transform.up * spread.y).normalized;
            Vector3 visualEnd = playerCamera.transform.position + direction * shotgunMaxRange;
            var ray = new Ray(playerCamera.transform.position, direction);
            bool obstruction = Physics.Raycast(ray, out var hit, traceRange, ~0, QueryTriggerInteraction.Ignore);
            if (bossInFight && giant.TraceShot(ray, obstruction ? hit.distance : traceRange, out var bossHit))
            {
                visualEnd = bossHit.point;
                ShowImpact(bossHit, true);
                bossPellets++;
            }
            else if (obstruction && hit.distance <= shotgunMaxRange)
            {
                visualEnd = hit.point;
                var enemy = hit.collider.GetComponentInParent<EnemyHealth>();
                ShowImpact(hit, enemy);
                if (enemy)
                {
                    hitTargets.Add(enemy);
                }
            }
            if (shotgunView) shotgunView.ShowPelletVisual(visualEnd);
        }
        if (bossPellets > 0)
        {
            shotgunHitUntil = Time.time + .19f;
            giant.TakeShell((float)bossPellets / shotgunPellets);
            if (!giant.CanTakeShot && shotgunView && shotgunView.AmmoScreen) shotgunView.AmmoScreen.ShowKillReaction();
        }
        foreach (var enemy in hitTargets)
        {
            if (!enemy || enemy.Current <= 0) continue;
            shotgunHitUntil = Time.time + .19f;
            Vector3 away = Vector3.ProjectOnPlane(enemy.transform.position - playerCamera.transform.position, Vector3.up).normalized;
            if (enemy.TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var agent) && agent.isActiveAndEnabled && agent.isOnNavMesh)
                agent.Move(away * .12f);
            else if (enemy.TryGetComponent<CharacterController>(out var body) && body.enabled)
                body.Move(away * .12f);
            enemy.TakeDamage(shotgunBodyDamagePerShell, playerCamera.transform.position);
            if (enemy.Current <= 0 && shotgunView && shotgunView.AmmoScreen)
                shotgunView.AmmoScreen.ShowKillReaction();
        }
        if (shotgunView) shotgunView.EjectShell();
        if (shotgunView) shotgunView.UpdateAmmo(shotgunAmmo, shotgunReserve);
    }

    void ShowImpact(RaycastHit hit, bool enemy)
    {
        if (!impactParticles)
        {
            var effect = new GameObject("Shotgun impacts");
            effect.transform.SetParent(transform, false);
            impactParticles = effect.AddComponent<ParticleSystem>();
            impactParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = impactParticles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = .65f;
            main.maxParticles = 120;
            var emission = impactParticles.emission;
            emission.enabled = false;
            var shape = impactParticles.shape;
            shape.enabled = false;
            var renderer = effect.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1.6f;
            renderer.velocityScale = .025f;
            renderer.sharedMaterial = Resources.Load<Material>("ShotgunImpact");
            impactParticles.Play();
        }
        var particle = new ParticleSystem.EmitParams();
        particle.position = hit.point + hit.normal * .018f;
        particle.startColor = enemy ? new Color(1f, .55f, .18f) : new Color(.78f, .76f, .67f);
        for (int i = 0; i < (enemy ? 5 : 3); i++)
        {
            particle.velocity = (hit.normal + Random.insideUnitSphere * .85f) * Random.Range(.75f, 2.4f);
            particle.startSize = Random.Range(.012f, .032f);
            particle.startLifetime = Random.Range(.12f, .23f);
            impactParticles.Emit(particle, 1);
        }
    }

    void Reload()
    {
        if (reloading || shotgunAmmo >= shotgunMagazineSize || shotgunReserve <= 0) return;
        reloadRoutine = StartCoroutine(ReloadShotgun());
        GameAudioDirector.Play(GameAudioCue.ShotgunRack, transform.position);
    }

    IEnumerator ReloadShotgun()
    {
        reloading = true;
        if (shotgunView) shotgunView.BeginReload();
        while (shotgunAmmo < shotgunMagazineSize && shotgunReserve > 0)
        {
            yield return new WaitForSeconds(shellInsertSeconds);
            shotgunAmmo++; shotgunReserve--; if (shotgunView) shotgunView.UpdateAmmo(shotgunAmmo, shotgunReserve);
        }
        if (shotgunView) shotgunView.EndReload();
        reloading = false; reloadRoutine = null;
    }

    public void AddShotgunAmmo(int amount)
    {
        int capacity = Mathf.Max(72, startingSpareMagazines * shotgunMagazineSize);
        int freeSpace = Mathf.Max(0, capacity - shotgunReserve);
        shotgunReserve += Mathf.Clamp(amount, 0, freeSpace);
        if (shotgunView) shotgunView.UpdateAmmo(shotgunAmmo, shotgunReserve);
    }
    public void AcquireShotgun()
    {
        if (!ownsShotgun) shotgunReserve += shotgunMagazineSize * startingSpareMagazines;
        SetLoadout(true, shotgunAmmo > 0 ? shotgunAmmo : shotgunMagazineSize, shotgunReserve);
    }

    public void ResetForNewGame()
    {
        if (reloadRoutine != null) StopCoroutine(reloadRoutine);
        reloadRoutine = null;
        reloading = false;
        nextShot = 0f;
        shotgunHitUntil = 0f;
        if (playerCamera) playerCamera.fieldOfView = baseFov;
        SetLoadout(false, 0, 0);
    }
    void SetLoadout(bool owned, int loaded, int reserve)
    {
        if (reloadRoutine != null) StopCoroutine(reloadRoutine);
        if (reloading && shotgunView) shotgunView.EndReload();
        reloadRoutine = null;
        reloading = false;
        ownsShotgun = owned;
        SetZoom(false);
        shotgunAmmo = Mathf.Clamp(loaded, 0, shotgunMagazineSize);
        shotgunReserve = Mathf.Max(0, reserve);
        if (shotgunView)
        {
            shotgunView.gameObject.SetActive(owned);
            shotgunView.UpdateAmmo(shotgunAmmo, shotgunReserve);
        }
    }

    void DrawShotgunSight()
    {
        float x = Screen.width * .5f, y = Screen.height * .5f;
        float radius = Screen.height * .5f * Mathf.Tan(shotgunSpreadDegrees * Mathf.Deg2Rad)
            / Mathf.Tan(playerCamera.fieldOfView * .5f * Mathf.Deg2Rad);
        Color previousColor = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, .75f);
        var pixel = Texture2D.whiteTexture;
        GUI.DrawTexture(new Rect(x - 1, y - 1, 2, 2), pixel);
        GUI.DrawTexture(new Rect(x - radius - 5, y - 1, 5, 2), pixel);
        GUI.DrawTexture(new Rect(x + radius, y - 1, 5, 2), pixel);
        GUI.DrawTexture(new Rect(x - 1, y - radius - 5, 2, 5), pixel);
        GUI.DrawTexture(new Rect(x - 1, y + radius, 2, 5), pixel);
        if (Time.time < shotgunHitUntil)
        {
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(45f, new Vector2(x, y));
            GUI.color = new Color(1f, .73f, .4f, Mathf.Clamp01((shotgunHitUntil - Time.time) * 10f));
            GUI.DrawTexture(new Rect(x - 12, y - 1, 7, 2), pixel);
            GUI.DrawTexture(new Rect(x + 5, y - 1, 7, 2), pixel);
            GUI.DrawTexture(new Rect(x - 1, y - 12, 2, 7), pixel);
            GUI.DrawTexture(new Rect(x - 1, y + 5, 2, 7), pixel);
            GUI.matrix = matrix;
        }
        GUI.color = previousColor;
    }

    void OnGUI()
    {
        if (Time.timeScale <= 0 || !GameHUDVisibility.Visible) return;
        if (ownsShotgun && playerCamera) DrawShotgunSight();
        else GUI.Label(new Rect(Screen.width / 2 - 24, Screen.height / 2 - 24, 48, 48), "+",
            new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter });
    }
}
