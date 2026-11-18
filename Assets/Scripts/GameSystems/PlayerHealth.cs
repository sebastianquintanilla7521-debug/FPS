using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField, Min(1)] int maxHealth = 100;
    public int Current { get; private set; }
    public int Maximum => maxHealth;
    public event Action<int, int> Changed;
    public event Action Died;
    void Awake() => Current = maxHealth;
    public void Damage(int amount) { if (amount <= 0 || Current <= 0) return; Current = Mathf.Max(0, Current - amount); Changed?.Invoke(Current, maxHealth); GameAudioDirector.Play(Current == 0 ? GameAudioCue.PlayerDeath : GameAudioCue.PlayerHurt, transform.position); if (Current == 0) Died?.Invoke(); }
    public void Heal(int amount) { if (amount <= 0 || Current <= 0) return; Current = Mathf.Min(maxHealth, Current + amount); Changed?.Invoke(Current, maxHealth); }
    public void Restore(int value) { Current = Mathf.Clamp(value, 1, maxHealth); Changed?.Invoke(Current, maxHealth); }
}
