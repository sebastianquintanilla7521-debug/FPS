using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Two-slot hitscan loadout: sidearm and shell-fed shotgun.</summary>
public class WeaponSystem : MonoBehaviour
{
    enum WeaponSlot { Pistol, Shotgun }
    [Header("Shared References")][SerializeField] Camera playerCamera;
    [SerializeField] Transform pistolVisual, pistolMuzzle;
    [SerializeField] Light muzzleFlash;
    [SerializeField] Text ammoText;
    [Header("Starting Loadout")][SerializeField, Min(0)] int startingSpareMagazines = 10;
    [Header("Pistol Damage")][SerializeField, Min(1)] int pistolBodyDamagePerShot = 80;
    [SerializeField, Min(1)] int pistolHeadshotDamagePerShot = 120;
    [SerializeField] float pistolRange = 80f, pistolFireDelay = .33f;
    [SerializeField, Min(1)] int pistolMagazineSize = 8;
    [SerializeField, Min(0)] int pistolReserve = 32;
    [Header("Shotgun")][SerializeField] ShotgunWeaponView shotgunView;
    [SerializeField, Min(.05f)] float shotgunFireDelay = .55f;
    [SerializeField] float shotgunMaxRange = 18f;
    [SerializeField, Range(1, 16)] int shotgunPellets = 6;
    [Header("Shotgun Damage")][SerializeField, Min(1)] int shotgunBodyDamagePerShell = 80;
    [SerializeField, Min(1)] int shotgunHeadshotDamagePerShell = 120;
    [SerializeField, Range(0, 30)] float shotgunSpreadDegrees = 4f;
    [SerializeField, Min(1)] int shotgunMagazineSize = 8;
    int shotgunReserve;
    float shotgunHitUntil;
    ParticleSystem impactParticles;
    [SerializeField, Min(.05f)] float shellInsertSeconds = .32f;
    [Header("Scope")][SerializeField] float scopedFov = 25f, scopeTransitionSpeed = 8f;

    int pistolAmmo, shotgunAmmo;
    bool ownsPistol, ownsShotgun;
    float nextShot, baseFov = 60f, scopeBlend;
    bool scoped, reloading;
    WeaponSlot selected;
    Coroutine reloadRoutine;
    Vector3 pistolHipPosition;
    Transform shotgunVisual;
    SimpleFpsMotor motor;

    public int ShotgunLoaded => shotgunAmmo;
    public int ShotgunReserve => shotgunReserve;
    public int PistolLoaded => pistolAmmo;
    public int PistolReserve => pistolReserve;
    public bool HasPistol => ownsPistol;
    public bool HasShotgun => ownsShotgun;

    void Awake()
    {
        motor = GetComponentInParent<SimpleFpsMotor>();
        if (!playerCamera) playerCamera = GetComponentInChildren<Camera>();
        if (playerCamera) baseFov = playerCamera.fieldOfView;
        if (!muzzleFlash && playerCamera) muzzleFlash = playerCamera.GetComponentInChildren<Light>();
        if (!pistolVisual && playerCamera) { var p = playerCamera.transform.Find("Placeholder_Pistol"); if (p) pistolVisual = p; }
        if (!pistolMuzzle && playerCamera) pistolMuzzle = playerCamera.transform.Find("MuzzlePoint");
        if (!shotgunView && playerCamera) shotgunView = playerCamera.GetComponentInChildren<ShotgunWeaponView>(true);
        if (shotgunView) { shotgunVisual = shotgunView.transform; shotgunView.UpdateAmmo(shotgunAmmo, shotgunReserve); }
        if (pistolVisual) pistolHipPosition = pistolVisual.localPosition;
        ResetForNewGame();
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
        if (GameBindings.Pressed(GameBindings.Weapon1) && ownsPistol) Select(WeaponSlot.Pistol);
        if (GameBindings.Pressed(GameBindings.Weapon2)) Select(WeaponSlot.Shotgun);
        if (Mouse.current != null && Mouse.current.scroll.ReadValue().y != 0) Select(selected == WeaponSlot.Pistol ? WeaponSlot.Shotgun : WeaponSlot.Pistol);
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && (ownsPistol || ownsShotgun)) Fire();
        if (GameBindings.Pressed(GameBindings.Reload) && (ownsPistol || ownsShotgun)) Reload();
        // The default selected slot is Pistol even on a fresh run with no weapons.
        // Require ownership before accepting the scope input.
        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame && selected == WeaponSlot.Pistol && ownsPistol) SetScope(!scoped);
        if (!ownsPistol && scoped) SetScope(false);

        scopeBlend = Mathf.MoveTowards(scopeBlend, scoped ? 1 : 0, Time.deltaTime * scopeTransitionSpeed);
        if (playerCamera) playerCamera.fieldOfView = Mathf.Lerp(baseFov, scopedFov, Mathf.SmoothStep(0, 1, scopeBlend));
        if (pistolVisual) pistolVisual.localPosition = pistolHipPosition + new Vector3(0, Mathf.Lerp(0, .08f, scopeBlend), Mathf.Lerp(0, -.16f, scopeBlend));
    }

    void Select(WeaponSlot slot)
    {
        if (slot == WeaponSlot.Pistol && !ownsPistol) return;
        if (slot == WeaponSlot.Shotgun && !ownsShotgun) return;
        if (slot == WeaponSlot.Shotgun && !shotgunVisual) return;
        if (slot != selected && reloading) { if (reloadRoutine != null) StopCoroutine(reloadRoutine); reloadRoutine = null; reloading = false; if (shotgunView) shotgunView.EndReload(); }
        selected = slot;
        if (pistolVisual) pistolVisual.gameObject.SetActive(slot == WeaponSlot.Pistol);
        if (shotgunVisual) shotgunVisual.gameObject.SetActive(slot == WeaponSlot.Shotgun);
        if (slot == WeaponSlot.Shotgun) SetScope(false);
        RefreshAmmoText();
    }

    void Fire()
    {
        if (Time.time < nextShot || reloading || !playerCamera) return;
        if (selected == WeaponSlot.Pistol)
        {
            if (pistolAmmo <= 0) return;
            nextShot = Time.time + pistolFireDelay; pistolAmmo--;
            GameAudioDirector.Play(GameAudioCue.PlayerShot, playerCamera.transform.position);
            Vector3 origin = pistolMuzzle ? pistolMuzzle.position : playerCamera.transform.position + playerCamera.transform.forward * .45f;
            Vector3 end = origin + playerCamera.transform.forward * pistolRange;
            if (Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward, out var hit, pistolRange, ~0, QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
                var enemy = hit.collider.GetComponentInParent<EnemyHealth>();
                if (enemy)
                {
                    bool headshot = IsHeadshot(hit.collider, enemy, hit.point);
                    enemy.Damage(headshot ? pistolHeadshotDamagePerShot : pistolBodyDamagePerShot, playerCamera.transform.position);
                }
                else
                {
                    var destructible = hit.collider.GetComponentInParent<GeneratedDestructible>();
                    if (destructible) destructible.Damage(pistolBodyDamagePerShot, hit.point);
                }
            }
            DrawTracer(origin, end, new Color(1f, .72f, .34f, .9f));
        }
        else
        {
            if (shotgunAmmo <= 0) return;
            nextShot = Time.time + shotgunFireDelay; shotgunAmmo--;
            GameAudioDirector.Play(GameAudioCue.ShotgunFire, playerCamera.transform.position);
            if (shotgunView) shotgunView.PlayFireRecoil();
            if (shotgunView) shotgunView.PlayMuzzleFlash();
            var hitTargets = new Dictionary<EnemyHealth, bool>();
            var hitDestructibles = new HashSet<GeneratedDestructible>();
            var giant = RooftopGiant.Current;
            bool bossInFight = giant && giant.CanTakeShot;
            int bossPellets = 0;
            float traceRange = bossInFight ? Mathf.Max(shotgunMaxRange, 100f) : shotgunMaxRange;
            float patternAngle = Random.Range(0f, Mathf.PI * 2f);
            float coneRadius = Mathf.Tan(shotgunSpreadDegrees * Mathf.Deg2Rad);
            for (int i = 0; i < shotgunPellets; i++)
            {
                // Keep the center pellet on the sight and distribute the rest around it.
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
                        bool headshot = IsHeadshot(hit.collider, enemy, hit.point);
                        if (hitTargets.TryGetValue(enemy, out bool alreadyHeadshot))
                            hitTargets[enemy] = alreadyHeadshot || headshot;
                        else
                            hitTargets.Add(enemy, headshot);
                    }
                    else
                    {
                        var destructible = hit.collider.GetComponentInParent<GeneratedDestructible>();
                        if (destructible) hitDestructibles.Add(destructible);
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
            // Resolve one damage event per enemy per shell so pellet overlap cannot one-shot targets.
            foreach (var target in hitTargets)
            {
                EnemyHealth enemy = target.Key;
                if (!enemy || enemy.Current <= 0) continue;
                shotgunHitUntil = Time.time + .19f;
                Vector3 away = Vector3.ProjectOnPlane(enemy.transform.position - playerCamera.transform.position, Vector3.up).normalized;
                if (enemy.TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var agent) && agent.isActiveAndEnabled && agent.isOnNavMesh)
                    agent.Move(away * .12f);
                else if (enemy.TryGetComponent<CharacterController>(out var body) && body.enabled)
                    body.Move(away * .12f);
                enemy.Damage(target.Value ? shotgunHeadshotDamagePerShell : shotgunBodyDamagePerShell, playerCamera.transform.position);
                if (enemy.Current <= 0 && shotgunView && shotgunView.AmmoScreen)
                    shotgunView.AmmoScreen.ShowKillReaction();
            }
            foreach (var target in hitDestructibles) if (target) target.Damage(shotgunBodyDamagePerShell, target.transform.position);
            if (shotgunView) shotgunView.EjectShell();
            if (shotgunView) shotgunView.UpdateAmmo(shotgunAmmo, shotgunReserve);
        }
        if (selected == WeaponSlot.Pistol && muzzleFlash) StartCoroutine(FlashMuzzle());
        RefreshAmmoText();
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

    static bool IsHeadshot(Collider collider, EnemyHealth enemy, Vector3 hitPoint)
    {
        var hitbox = collider.GetComponentInParent<EnemyHitbox>();
        if (hitbox && hitbox.IsHeadshot) return true;
        var tvHead = enemy.GetComponent<TVHeadHitboxSetup>();
        if (tvHead) return tvHead.IsHeadshotPoint(hitPoint);
        return hitbox && hitbox.IsHeadshot;
    }

    void DrawTracer(Vector3 from, Vector3 to, Color color, float width = .018f)
    {
        var go = new GameObject("ShotTracer"); var line = go.AddComponent<LineRenderer>();
        line.positionCount = 2; line.SetPosition(0, from); line.SetPosition(1, to); line.startWidth = width; line.endWidth = .002f; line.useWorldSpace = true;
        var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default")); line.material = mat; line.startColor = color; line.endColor = new Color(color.r, color.g * .4f, .1f, .02f);
        Destroy(mat, .12f); Destroy(go, .09f);
    }

    IEnumerator FlashMuzzle() { muzzleFlash.enabled = true; yield return new WaitForSeconds(.045f); if (muzzleFlash) muzzleFlash.enabled = false; }

    void Reload()
    {
        if (reloading) return;
        if (selected == WeaponSlot.Shotgun)
        {
            if (shotgunAmmo >= shotgunMagazineSize || shotgunReserve <= 0) return;
            reloadRoutine = StartCoroutine(ReloadShotgun());
        }
        else
        {
            int amount = Mathf.Min(pistolMagazineSize - pistolAmmo, pistolReserve); pistolAmmo += amount; pistolReserve -= amount; RefreshAmmoText();
        }
        GameAudioDirector.Play(selected == WeaponSlot.Shotgun ? GameAudioCue.ShotgunRack : GameAudioCue.PlayerReload, transform.position);
    }

    IEnumerator ReloadShotgun()
    {
        reloading = true;
        if (shotgunView) shotgunView.BeginReload();
        while (shotgunAmmo < shotgunMagazineSize && shotgunReserve > 0)
        {
            yield return new WaitForSeconds(shellInsertSeconds);
            if (selected != WeaponSlot.Shotgun) break;
            shotgunAmmo++; shotgunReserve--; if (shotgunView) shotgunView.UpdateAmmo(shotgunAmmo, shotgunReserve); RefreshAmmoText();
        }
        if (shotgunView) shotgunView.EndReload();
        reloading = false; reloadRoutine = null;
    }

    void SetScope(bool value) { scoped = value; if (playerCamera && value) playerCamera.fieldOfView = scopedFov; }
    public void AddShotgunAmmo(int amount)
    {
        int capacity = Mathf.Max(72, startingSpareMagazines * shotgunMagazineSize);
        int freeSpace = Mathf.Max(0, capacity - shotgunReserve);
        shotgunReserve += Mathf.Clamp(amount, 0, freeSpace);
        if (shotgunView) shotgunView.UpdateAmmo(shotgunAmmo, shotgunReserve);
        RefreshAmmoText();
    }
    public void AcquireShotgun() { if (!ownsShotgun) shotgunReserve += shotgunMagazineSize * startingSpareMagazines; ownsShotgun = true; if (shotgunAmmo <= 0) shotgunAmmo = shotgunMagazineSize; if (shotgunView) shotgunView.UpdateAmmo(shotgunAmmo, shotgunReserve); Select(WeaponSlot.Shotgun); }
    public void AcquirePistol() { ownsPistol = true; if (pistolAmmo <= 0) pistolAmmo = pistolMagazineSize; Select(WeaponSlot.Pistol); }
    public void ResetForNewGame()
    {
        if (reloadRoutine != null) StopCoroutine(reloadRoutine);
        reloadRoutine = null;
        reloading = false;
        scoped = false;
        scopeBlend = 0f;
        nextShot = 0f;
        shotgunHitUntil = 0f;
        if (playerCamera) playerCamera.fieldOfView = baseFov;
        RestoreLoadout(false, 0, 0, false, 0, 0);
    }
    public void RestoreLoadout(bool pistol, int pistolLoaded, int pistolAmmoReserve, bool shotgun, int shotgunLoaded, int shotgunAmmoReserve)
    {
        ownsPistol = pistol; ownsShotgun = shotgun;
        this.pistolAmmo = Mathf.Clamp(pistolLoaded, 0, pistolMagazineSize);
        pistolReserve = Mathf.Max(0, pistolAmmoReserve);
        shotgunAmmo = Mathf.Clamp(shotgunLoaded, 0, shotgunMagazineSize);
        shotgunReserve = Mathf.Max(0, shotgunAmmoReserve);
        selected = ownsPistol ? WeaponSlot.Pistol : WeaponSlot.Shotgun;
        if (pistolVisual) pistolVisual.gameObject.SetActive(ownsPistol);
        if (shotgunVisual) shotgunVisual.gameObject.SetActive(ownsShotgun && selected == WeaponSlot.Shotgun);
        if (shotgunView) shotgunView.UpdateAmmo(shotgunAmmo, shotgunReserve);
        RefreshAmmoText();
    }
    void RefreshAmmoText() { if (ammoText) ammoText.text = selected == WeaponSlot.Shotgun || !ownsPistol ? string.Empty : $"DRIVER  {pistolAmmo:00} / {pistolReserve:00}"; }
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
        var style = new GUIStyle(GUI.skin.label) { fontSize = scoped ? 30 : 22, alignment = TextAnchor.MiddleCenter };
        if (selected == WeaponSlot.Shotgun && ownsShotgun && playerCamera)
            DrawShotgunSight();
        else GUI.Label(new Rect(Screen.width / 2 - 24, Screen.height / 2 - 24, 48, 48), scoped ? "⊕" : "+", style);
        if (selected == WeaponSlot.Pistol && ownsPistol)
        {
            string ammo = $"DRIVER  {pistolAmmo:00} / {pistolReserve:00}";
            GUI.Label(new Rect(Screen.width - 230, Screen.height - 55, 210, 35), ammo, style);
        }
        if (scoped) GUI.Label(new Rect(Screen.width / 2 - 120, 25, 240, 32), "SCOPED VIEW", style);
    }
}
