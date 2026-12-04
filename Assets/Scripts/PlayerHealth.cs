using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public static event Action OnPlayerDemaged;
    public static event Action OnPlayerDeath;

    public float health, maxHealth;

    private void Start()
    {
        health = maxHealth;
    }

    public void TakeDemage(float amount)
    {
        health -= amount;
        OnPlayerDemaged?.Invoke();

        if (health <= 0)
        {
            health = 0;
            Debug.Log("Player morreu");
            OnPlayerDeath?.Invoke();
        }
    }
}
