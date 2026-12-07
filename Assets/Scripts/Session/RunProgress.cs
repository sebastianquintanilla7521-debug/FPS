using System;
using System.Collections.Generic;

public static class RunProgress
{
    static readonly HashSet<string> storyFlags = new HashSet<string>();
    public static float GiantShellDamage { get; set; }
    public static event Action RunReset;

    public static bool HasStoryFlag(string id) => storyFlags.Contains(id);
    public static void MarkStoryFlag(string id)
    {
        if (!string.IsNullOrEmpty(id)) storyFlags.Add(id);
    }

    public static void ResetRunProgress()
    {
        storyFlags.Clear();
        GiantShellDamage = 0f;
        RunReset?.Invoke();
    }
}
