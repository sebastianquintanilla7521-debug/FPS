using System.Collections.Generic;
using UnityEngine;

public class GameInventory : MonoBehaviour
{
    readonly HashSet<string> keys = new HashSet<string>();
    public bool HasScrewdriver { get; private set; }
    public int BatteryCharges { get; private set; }
    public bool HasKey(string id) => keys.Contains(id);
    public void AddKey(string id) { if (!string.IsNullOrEmpty(id)) keys.Add(id); }
    public void AddScrewdriver() => HasScrewdriver = true;
    public void AddBattery(int amount = 1) => BatteryCharges += Mathf.Max(1, amount);
    public void ResetForNewGame()
    {
        keys.Clear();
        HasScrewdriver = false;
        BatteryCharges = 0;
    }
}
