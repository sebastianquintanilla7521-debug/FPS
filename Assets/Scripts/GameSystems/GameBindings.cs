using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Central keyboard bindings. All gameplay prompts read their labels from this class.</summary>
public static class GameBindings
{
    public static Key Interact { get => Read("Interact", Key.E); set => Write("Interact", value); }
    public static Key Flashlight { get => Read("Flashlight", Key.F); set => Write("Flashlight", value); }
    public static Key Inventory { get => Read("Inventory", Key.Tab); set => Write("Inventory", value); }
    public static Key Pause { get => Read("Pause", Key.Escape); set => Write("Pause", value); }
    public static Key HudToggle { get => Read("HudToggle", Key.P); set => Write("HudToggle", value); }
    public static Key Reload { get => Read("Reload", Key.R); set => Write("Reload", value); }
    public static Key Sprint { get => Read("Sprint", Key.LeftShift); set => Write("Sprint", value); }
    public static Key Jump { get => Read("Jump", Key.Space); set => Write("Jump", value); }
    public static Key Forward { get => Read("Forward", Key.W); set => Write("Forward", value); }
    public static Key Backward { get => Read("Backward", Key.S); set => Write("Backward", value); }
    public static Key Left { get => Read("Left", Key.A); set => Write("Left", value); }
    public static Key Right { get => Read("Right", Key.D); set => Write("Right", value); }
    public static Key Crouch { get => Read("Crouch", Key.LeftCtrl); set => Write("Crouch", value); }
    public static Key Weapon1 { get => Read("Weapon1", Key.Digit1); set => Write("Weapon1", value); }
    public static Key Weapon2 { get => Read("Weapon2", Key.Digit2); set => Write("Weapon2", value); }
    public static string Label(Key key) => key.ToString();
    public static string InteractLabel => Label(Interact);
    public static bool Pressed(Key key) => Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
    public static bool Held(Key key) => Keyboard.current != null && Keyboard.current[key].isPressed;
    static Key Read(string name, Key fallback) => (Key)PlayerPrefs.GetInt("bind_" + name, (int)fallback);
    static void Write(string name, Key key) { PlayerPrefs.SetInt("bind_" + name, (int)key); PlayerPrefs.Save(); }
}
