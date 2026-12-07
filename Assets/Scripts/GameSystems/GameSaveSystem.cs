using UnityEngine;
using UnityEngine.SceneManagement;

[System.Serializable] public class SaveData { public float x,y,z,rx,ry,rz,flashlightCharge; public float giantShellDamage; public int health=100; public int batteries; public int pistolLoaded,pistolReserve,shotgunLoaded,shotgunReserve; public bool screwdriver,hasPistol,hasShotgun,hasFlashlight,usedFlashlight; public string keys="",storyFlags="",objectivesJson=""; public string scene; }

public static class GameSaveSystem
{
    public static float GiantShellDamage { get; set; }
    const string Slot = "fps_save_v1";
    const string StoryFlagsKey = "fps_story_flags_v1";
    public static bool ResumeOnSceneLoaded { get; private set; }
    public static bool ContinueAfterSceneLoad { get; set; }
    public static event System.Action SaveStateRestored;
    public static void ConsumeResumeOnSceneLoaded() => ResumeOnSceneLoaded = false;
    public static bool HasSave => PlayerPrefs.HasKey(Slot);
    public static void Save(Transform player, PlayerHealth health, GameInventory inventory)
    {
        if (!player) return; var d = new SaveData(); var p=player.position; var r=player.eulerAngles; d.x=p.x; d.y=p.y; d.z=p.z; d.rx=r.x; d.ry=r.y; d.rz=r.z; d.scene=SceneManager.GetActiveScene().name;
        if (health) d.health=health.Current; if (inventory) { d.batteries=inventory.BatteryCharges; d.keys=string.Join(",", inventory.Keys); d.screwdriver=inventory.HasScrewdriver; }var flashlight=player.GetComponentInChildren<FlashlightSystem>();if(flashlight){d.flashlightCharge=flashlight.Charge;d.hasFlashlight=flashlight.IsOwned;d.usedFlashlight=flashlight.HasBeenUsed;}
        var weapons=player.GetComponent<WeaponSystem>();if(weapons){d.hasPistol=weapons.HasPistol;d.hasShotgun=weapons.HasShotgun;d.pistolLoaded=weapons.PistolLoaded;d.pistolReserve=weapons.PistolReserve;d.shotgunLoaded=weapons.ShotgunLoaded;d.shotgunReserve=weapons.ShotgunReserve;}
        d.giantShellDamage=GiantShellDamage;
        d.storyFlags=PlayerPrefs.GetString(StoryFlagsKey, "");if(GameObjectiveSystem.Instance)d.objectivesJson=GameObjectiveSystem.Instance.CaptureSaveState();
        PlayerPrefs.SetString(Slot, JsonUtility.ToJson(d)); PlayerPrefs.Save();
    }
    public static bool Load(Transform player, PlayerHealth health, GameInventory inventory)
    {
        if (!HasSave || !player) return false; var d=JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Slot));
        if(!string.IsNullOrEmpty(d.scene) && d.scene!=SceneManager.GetActiveScene().name && Application.CanStreamedLevelBeLoaded(d.scene)) { ResumeOnSceneLoaded=true; SceneManager.LoadScene(d.scene); return true; }
        player.SetPositionAndRotation(new Vector3(d.x,d.y,d.z), Quaternion.Euler(d.rx,d.ry,d.rz));
        if (health) health.Restore(d.health); if (inventory) { inventory.Restore(d.keys,d.screwdriver,d.batteries); }var flashlight=player.GetComponentInChildren<FlashlightSystem>();if(flashlight){flashlight.SetCharge(d.flashlightCharge);flashlight.SetOwned(d.hasFlashlight);flashlight.RestoreUsage(d.usedFlashlight || (d.hasFlashlight && d.flashlightCharge < flashlight.MaxCharge));}var weapons=player.GetComponent<WeaponSystem>();if(weapons)weapons.RestoreLoadout(d.hasPistol,d.pistolLoaded,d.pistolReserve,d.hasShotgun,d.shotgunLoaded,d.shotgunReserve);
        GiantShellDamage = Mathf.Clamp(d.giantShellDamage, 0f, 8f);
        PlayerPrefs.SetString(StoryFlagsKey, d.storyFlags ?? ""); PlayerPrefs.Save();
        if(GameObjectiveSystem.Instance)GameObjectiveSystem.Instance.RestoreSaveState(d.objectivesJson);
        SaveStateRestored?.Invoke();return true;
    }
    public static bool HasStoryFlag(string id) { if(string.IsNullOrEmpty(id))return false;var flags=PlayerPrefs.GetString(StoryFlagsKey,"").Split('|');foreach(var flag in flags)if(flag==id)return true;return false; }
    public static void MarkStoryFlag(string id) { if(string.IsNullOrEmpty(id)||HasStoryFlag(id))return;var flags=PlayerPrefs.GetString(StoryFlagsKey,"");PlayerPrefs.SetString(StoryFlagsKey,string.IsNullOrEmpty(flags)?id:flags+"|"+id);PlayerPrefs.Save(); }
    public static void ResetRunProgress()
    {
        GiantShellDamage = 0f;
        PlayerPrefs.DeleteKey(StoryFlagsKey);
        PlayerPrefs.Save();
        ResumeOnSceneLoaded = false;
        ContinueAfterSceneLoad = false;
        SaveStateRestored?.Invoke();
    }

    public static void Clear()
    {
        PlayerPrefs.DeleteKey(Slot);
        ResetRunProgress();
    }
}

