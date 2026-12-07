using System.Collections.Generic;
using UnityEngine;

public static class EnemyPopulationBudget
{
    static readonly HashSet<Component> Active = new HashSet<Component>();
    public static int ActiveCount => Active.Count;
    public static int GlobalLimit { get; set; } = 12;
    public static bool TryRegister(Component enemy)
    {
        if (!enemy) return false;
        if (Active.Contains(enemy)) return true;
        if (Active.Count >= GlobalLimit) return false;
        return Active.Add(enemy);
    }

    public static void Unregister(Component enemy) => Active.Remove(enemy);
}
