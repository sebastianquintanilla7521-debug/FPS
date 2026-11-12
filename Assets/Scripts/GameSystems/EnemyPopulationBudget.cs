using System.Collections.Generic;
using UnityEngine;

/// <summary>Global active-enemy safety limit. Spawned enemies are rejected cleanly when the cap is full.</summary>
public static class EnemyPopulationBudget
{
    static readonly HashSet<Component> Active = new HashSet<Component>();
    static readonly Dictionary<Component, Transform> EncounterOwners = new Dictionary<Component, Transform>();
    public static int ActiveCount => Active.Count;
    public static int EncounterCount(Transform root) { if (!root) return 0; int count = 0; foreach (var owner in EncounterOwners.Values) if (owner == root) count++; return count; }
    public static int GlobalLimit { get; set; } = 12;
    public static bool TryRegister(Component enemy, int localLimit = int.MaxValue, Transform localRoot = null)
    {
        if (!enemy) return false;
        int localCount = 0;
        if (localRoot) foreach (var owner in EncounterOwners.Values) if (owner == localRoot) localCount++;
        if (!Active.Contains(enemy) && (Active.Count >= GlobalLimit || localCount >= localLimit)) return false;
        Active.Add(enemy); EncounterOwners[enemy] = localRoot; return true;
    }
    public static void Unregister(Component enemy) { if (enemy) { Active.Remove(enemy); EncounterOwners.Remove(enemy); } }
}
