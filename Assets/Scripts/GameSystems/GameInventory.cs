using System.Collections.Generic;
using UnityEngine;

public class GameInventory : MonoBehaviour
{
    readonly HashSet<string> keys = new HashSet<string>();
    public bool HasScrewdriver { get; private set; }
    public int BatteryCharges { get; private set; }
    public IReadOnlyCollection<string> Keys => keys;
    public bool HasKey(string id) => keys.Contains(id);
    public void AddKey(string id) { if (!string.IsNullOrEmpty(id)) keys.Add(id); }
    public void AddScrewdriver() => HasScrewdriver = true;
    public void AddBattery(int amount = 1) => BatteryCharges += Mathf.Max(1, amount);
    public bool ConsumeBattery() { if (BatteryCharges <= 0) return false; BatteryCharges--; return true; }
    public void Restore(string keyList, bool screwdriver, int batteries) { keys.Clear(); if (!string.IsNullOrEmpty(keyList)) foreach (var key in keyList.Split(',')) if (!string.IsNullOrEmpty(key)) keys.Add(key); HasScrewdriver=screwdriver; BatteryCharges=Mathf.Max(0,batteries); }
}
