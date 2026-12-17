using UnityEngine;

// OBSERVER PATTERN - Subject.
// PlayerHealth no longer calls the UI, camera shake, audio or game state directly.
// It only announces what happened; any script that cares subscribes to these events.
public class PlayerHealth : MonoBehaviour
{
    public int health = 100;

    public event System.Action<int, int> OnHealthChanged;   // (current health, max health)
    public event System.Action<int> OnPlayerDamaged;        // (damage taken)
    public event System.Action OnPlayerDied;

    private int maxHealth;
    private bool isDead = false;

    void Awake()
    {
        maxHealth = health;
    }

    void Start()
    {
        // Tell observers the starting health (fills the health bar)
        OnHealthChanged?.Invoke(health, maxHealth);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Damage"))
        {
            DecreaseHealth(10);
        }
    }

    private void DecreaseHealth(int decreaseAmount)
    {
        // Two bullets in the same frame must not make us "die" twice
        if (isDead) return;

        health -= decreaseAmount;

        OnPlayerDamaged?.Invoke(decreaseAmount);
        OnHealthChanged?.Invoke(health, maxHealth);

        if (health <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        isDead = true;
        OnPlayerDied?.Invoke();
    }
}
