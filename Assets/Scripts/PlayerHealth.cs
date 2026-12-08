using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerHealth : MonoBehaviour
{
    public static event Action OnPlayerDemaged;
    public static event Action OnPlayerDeath;
    public float health, maxHealth;
    [SerializeField] private bool reiniciarCenaAoMorrer;
    [Min(0f)] public float invulnerabilityTime = 1f;
    private float nextDamageTime;
    public bool IsDead => health <= 0f;
    private Collider alvo;
    public Collider ColisorAlvo => alvo;
    public Vector3 CentroAlvo => alvo != null ? alvo.bounds.center : transform.position + Vector3.up * 0.8f;

    private void Awake()
    {
        health = maxHealth;
        foreach (Collider colisor in GetComponentsInChildren<Collider>())
        {
            if (!colisor.enabled || colisor.isTrigger) continue;
            alvo = colisor;
            break;
        }
    }
        
    public void TakeDemage(float amount) {
        TryTakeDamage(amount);
    }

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
            if (reiniciarCenaAoMorrer)
                SceneManager.LoadScene(gameObject.scene.name);
        }
        return true;
    }
}