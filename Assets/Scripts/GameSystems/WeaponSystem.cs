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
    [Header("Starting Loadout")][SerializeField] bool startWithPistol = true, startWithShotgun = true;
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
    [SerializeField, Range(0, 30)] float shotgunSpreadDegrees = 8f;
    [SerializeField, Min(1)] int shotgunMagazineSize = 8;
    [SerializeField, Min(0)] int shotgunReserve = 24;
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

    public int ShotgunLoaded => shotgunAmmo;
    public int ShotgunReserve => shotgunReserve;
    public int PistolLoaded => pistolAmmo;
    public int PistolReserve => pistolReserve;
    public bool HasPistol => ownsPistol;
    public bool HasShotgun => ownsShotgun;

    void Awake()
    {
        ownsPistol = startWithPistol; ownsShotgun = startWithShotgun;
        pistolAmmo = ownsPistol ? pistolMagazineSize : 0; shotgunAmmo = ownsShotgun ? shotgunMagazineSize : 0;
        if (!ownsPistol) pistolReserve = 0;
        if (!ownsShotgun) shotgunReserve = 0;
        if (!playerCamera) playerCamera = GetComponentInChildren<Camera>();
        if (playerCamera) baseFov = playerCamera.fieldOfView;
        if (!muzzleFlash && playerCamera) muzzleFlash = playerCamera.GetComponentInChildren<Light>();
        if (!pistolVisual && playerCamera) { var p = playerCamera.transform.Find("Placeholder_Pistol"); if (p) pistolVisual = p; }
        if (!pistolMuzzle && playerCamera) pistolMuzzle = playerCamera.transform.Find("MuzzlePoint");
        if (!shotgunView && playerCamera) shotgunView = playerCamera.GetComponentInChildren<ShotgunWeaponView>(true);
        if (shotgunView) { shotgunVisual = shotgunView.transform; shotgunView.UpdateAmmo(shotgunAmmo, shotgunReserve); }
        if (pistolVisual) pistolHipPosition = pistolVisual.localPosition;
        if (ownsPistol) Select(WeaponSlot.Pistol);
        else if (ownsShotgun) Select(WeaponSlot.Shotgun);
        else { if (pistolVisual) pistolVisual.gameObject.SetActive(false); if (shotgunVisual) shotgunVisual.gameObject.SetActive(false); }
        RefreshAmmoText();
    }

    void Update()
    {
        if (Time.timeScale <= 0) return;
        if (!playerCamera) playerCamera = Camera.main;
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
            GameAudioDirector.Play(GameAudioCue.PlayerShot, playerCamera.transform.position);
            if (shotgunView) shotgunView.PlayFireRecoil();
            Vector3 origin = shotgunView && shotgunView.MuzzlePoint ? shotgunView.MuzzlePoint.position : playerCamera.transform.position + playerCamera.transform.forward * .5f;
            var hitTargets = new Dictionary<EnemyHealth, bool>();
            var hitDestructibles = new HashSet<GeneratedDestructible>();
            for (int i = 0; i < shotgunPellets; i++)
            {
                Vector2 spread = Random.insideUnitCircle * Mathf.Tan(shotgunSpreadDegrees * Mathf.Deg2Rad);
                Vector3 direction = (playerCamera.transform.forward + playerCamera.transform.right * spread.x + playerCamera.transform.up * spread.y).normalized;
                Vector3 end = origin + direction * shotgunMaxRange;
                if (Physics.Raycast(playerCamera.transform.position, direction, out var hit, shotgunMaxRange, ~0, QueryTriggerInteraction.Ignore))
                {
                    end = hit.point;
                    var enemy = hit.collider.GetComponentInParent<EnemyHealth>();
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
                DrawTracer(origin, end, new Color(1f, .75f, .42f, .65f), .009f);
            }
            // Resolve one damage event per enemy per shell so pellet overlap cannot one-shot targets.
            foreach (var target in hitTargets)
                if (target.Key) target.Key.Damage(target.Value ? shotgunHeadshotDamagePerShell : shotgunBodyDamagePerShell, playerCamera.transform.position);
            foreach (var target in hitDestructibles) if (target) target.Damage(shotgunBodyDamagePerShell, target.transform.position);
            if (shotgunView) shotgunView.EjectShell();
            if (shotgunView) shotgunView.UpdateAmmo(shotgunAmmo, shotgunReserve);
        }
        if (muzzleFlash) StartCoroutine(FlashMuzzle());
        RefreshAmmoText();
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
        GameAudioDirector.Play(GameAudioCue.PlayerReload, transform.position);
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
    public void AddShotgunAmmo(int amount) { shotgunReserve = Mathf.Clamp(shotgunReserve + Mathf.Max(0, amount), 0, 72); if (shotgunView) shotgunView.UpdateAmmo(shotgunAmmo, shotgunReserve); RefreshAmmoText(); }
    public void AcquireShotgun() { ownsShotgun = true; if (shotgunAmmo <= 0) shotgunAmmo = shotgunMagazineSize; if (shotgunView) shotgunView.UpdateAmmo(shotgunAmmo, shotgunReserve); Select(WeaponSlot.Shotgun); }
    public void AcquirePistol() { ownsPistol = true; if (pistolAmmo <= 0) pistolAmmo = pistolMagazineSize; Select(WeaponSlot.Pistol); }
    public void ResetForNewGame()
    {
        ownsPistol = false; ownsShotgun = false;
        pistolAmmo = pistolReserve = shotgunAmmo = shotgunReserve = 0;
        reloading = false; scoped = false; selected = WeaponSlot.Pistol;
        if (pistolVisual) pistolVisual.gameObject.SetActive(false);
        if (shotgunVisual) shotgunVisual.gameObject.SetActive(false);
        if (shotgunView) shotgunView.UpdateAmmo(0, 0);
        if (playerCamera) playerCamera.fieldOfView = baseFov;
        RefreshAmmoText();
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
    void OnGUI()
    {
        if (Time.timeScale <= 0) return;
        var style = new GUIStyle(GUI.skin.label) { fontSize = scoped ? 30 : 22, alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(Screen.width / 2 - 24, Screen.height / 2 - 24, 48, 48), scoped ? "⊕" : "+", style);
        if (selected == WeaponSlot.Pistol && ownsPistol)
        {
            string ammo = $"DRIVER  {pistolAmmo:00} / {pistolReserve:00}";
            GUI.Label(new Rect(Screen.width - 230, Screen.height - 55, 210, 35), ammo, style);
        }
        if (scoped) GUI.Label(new Rect(Screen.width / 2 - 120, 25, 240, 32), "SCOPED VIEW", style);
    }
}
