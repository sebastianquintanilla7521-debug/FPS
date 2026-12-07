using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField, Min(1)] int maxHealth = 100;
    public int Current { get; private set; }
    public int Maximum => maxHealth;
    public event Action<int, int> Changed;
    public event Action Died;
    const double RegenDelay = 5.0;
    double regenAfter;
    double partialHealth;
    PlayerInjuryFeedback feedback;

    void Awake()
    {
        Current = maxHealth;
        feedback = gameObject.AddComponent<PlayerInjuryFeedback>();
    }

    void Update()
    {
        if (Current <= 0 || Current >= maxHealth || Time.deltaTime <= 0f) return;
        double eligibleSeconds = Math.Min(Time.deltaTime, Time.timeAsDouble - regenAfter);
        if (eligibleSeconds <= 0) return;
        partialHealth += maxHealth * .03 * eligibleSeconds;
        int points = (int)partialHealth;
        if (points == 0) return;
        partialHealth -= points;
        Heal(points);
    }

    void DelayRecovery()
    {
        regenAfter = Time.timeAsDouble + RegenDelay;
        partialHealth = 0;
    }
    public void TakeDamage(int amount)
    {
        if (amount <= 0 || Current <= 0) return;
        DelayRecovery();
        Current = Mathf.Max(0, Current - amount);
        feedback.ShowDamageImpact();
        Changed?.Invoke(Current, maxHealth);
        GameAudioDirector.Play(Current == 0 ? GameAudioCue.PlayerDeath : GameAudioCue.PlayerHurt, transform.position);
        if (Current == 0) Died?.Invoke();
    }
    public void Heal(int amount) { if (amount <= 0 || Current <= 0) return; Current = Mathf.Min(maxHealth, Current + amount); Changed?.Invoke(Current, maxHealth); }
    public void Restore(int value) { DelayRecovery(); Current = Mathf.Clamp(value, 1, maxHealth); Changed?.Invoke(Current, maxHealth); }
}
