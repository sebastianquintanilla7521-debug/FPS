/// <summary>Shared visibility state for gameplay HUD and interaction overlays.</summary>
public static class GameHUDVisibility
{
    static bool playerVisible = true;
    public static bool PhoneShotActive { get; set; }
    public static bool RoofShotActive { get; set; }
    public static bool Visible => playerVisible && !PhoneShotActive && !RoofShotActive;

    public static void Toggle() => playerVisible = !playerVisible;
}
