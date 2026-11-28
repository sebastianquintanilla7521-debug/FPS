/// <summary>Shared visibility state for gameplay HUD and interaction overlays.</summary>
public static class GameHUDVisibility
{
    public static bool Visible { get; private set; } = true;

    public static void Toggle() => Visible = !Visible;
}
