
using System;
using UnityEngine;

public class ZombieHealth : MonoBehaviour
{
    public int maxHealth = 3;

    private int currentHealth;

    public bool IsDead { get; private set; }

    /// <summary>Raised by every hit that doesn't kill.</summary>
    public event Action Hit;

    /// <summary>Raised once, when the last hit lands.</summary>
    public event Action Died;

    void Awake()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(int damage)
    {
        if (IsDead)
            return;

        currentHealth -= damage;

        Debug.Log("Zombie Health: " + currentHealth);

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            Hit?.Invoke();
        }
    }

    void Die()
    {
        IsDead = true;

        Debug.Log("Zombie defeated!");

        // ZombieBrain plays the fall and then removes the zombie
        Died?.Invoke();
    }
}
