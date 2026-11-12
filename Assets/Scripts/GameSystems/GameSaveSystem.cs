using UnityEngine;
using UnityEngine.SceneManagement;

[System.Serializable] public class SaveData { public float x,y,z,rx,ry,rz,flashlightCharge; public int health=100; public int batteries; public string keys=""; public bool screwdriver; public string scene; }

public static class GameSaveSystem
{
    const string Slot = "fps_save_v1";
    public static bool ResumeOnSceneLoaded { get; private set; }
    public static bool ContinueAfterSceneLoad { get; set; }
    public static void ConsumeResumeOnSceneLoaded() => ResumeOnSceneLoaded = false;
    public static bool HasSave => PlayerPrefs.HasKey(Slot);
    public static void Save(Transform player, PlayerHealth health, GameInventory inventory)
    {
        if (!player) return; var d = new SaveData(); var p=player.position; var r=player.eulerAngles; d.x=p.x; d.y=p.y; d.z=p.z; d.rx=r.x; d.ry=r.y; d.rz=r.z; d.scene=SceneManager.GetActiveScene().name;
        if (health) d.health=health.Current; if (inventory) { d.batteries=inventory.BatteryCharges; d.keys=string.Join(",", inventory.Keys); d.screwdriver=inventory.HasScrewdriver; }var flashlight=player.GetComponentInChildren<FlashlightSystem>();if(flashlight)d.flashlightCharge=flashlight.Charge;
        PlayerPrefs.SetString(Slot, JsonUtility.ToJson(d)); PlayerPrefs.Save();
    }
    public static bool Load(Transform player, PlayerHealth health, GameInventory inventory)
    {
        if (!HasSave || !player) return false; var d=JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Slot));
        if(!string.IsNullOrEmpty(d.scene) && d.scene!=SceneManager.GetActiveScene().name && Application.CanStreamedLevelBeLoaded(d.scene)) { ResumeOnSceneLoaded=true; SceneManager.LoadScene(d.scene); return true; }
        player.SetPositionAndRotation(new Vector3(d.x,d.y,d.z), Quaternion.Euler(d.rx,d.ry,d.rz));
        if (health) health.Restore(d.health); if (inventory) { inventory.Restore(d.keys,d.screwdriver,d.batteries); }var flashlight=player.GetComponentInChildren<FlashlightSystem>();if(flashlight)flashlight.SetCharge(d.flashlightCharge);return true;
    }
    public static void Clear() { PlayerPrefs.DeleteKey(Slot); PlayerPrefs.Save(); ResumeOnSceneLoaded=false; ContinueAfterSceneLoad=false; }
}

