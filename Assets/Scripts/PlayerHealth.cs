using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public static event Action OnPlayerDemaged;
    public static event Action OnPlayerDeath;
    public float health, maxHealth;
    [Min(0f)] public float invulnerabilityTime = 1f;
    private float nextDamageTime;
    public bool IsDead => health <= 0f;

    private void Awake() { health = maxHealth; }

    // Preserve the original API for other scripts.
    public void TakeDemage(float amount) { TryTakeDamage(amount); }

    public bool TryTakeDamage(float amount)
    {
        if (IsDead || amount <= 0f || Time.time < nextDamageTime) return false;
        nextDamageTime = Time.time + invulnerabilityTime;
        health = Mathf.Max(0f, health - amount);
        OnPlayerDemaged?.Invoke();
        if (IsDead)
        {
            Debug.Log("Player morreu");
            OnPlayerDeath?.Invoke();
        }
        return true;
    }
}
