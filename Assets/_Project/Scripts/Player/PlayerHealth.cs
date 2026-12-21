/* Stores all health logic for the player */

using UnityEngine;

[RequireComponent(typeof(PlayerStats))]
public class PlayerHealth : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerHealthUI healthUI;

    private PlayerStats stats;
    private int currentHealth;
    private bool isDead;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => stats.MaxHealth;
    public bool IsDead => isDead;

    private void Awake()
    {
        stats = GetComponent<PlayerStats>();
        currentHealth = stats.MaxHealth;
    }

    private void Start()
    {
        UpdateHealthUI();
    }

    public void TakeDamage(int amount)
    {
        if (isDead || amount <= 0)
            return;

        currentHealth -= amount;

        // Never let health fall below zero.
        currentHealth = Mathf.Max(currentHealth, 0);
        AudioManager.Instance?.PlayPlayerDamage();

        UpdateHealthUI();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public void Heal(int amount)
    {
        if (isDead || amount <= 0)
            return;

        currentHealth += amount;

        // Never let health exceed maximum health.
        currentHealth = Mathf.Min(
            currentHealth,
            stats.MaxHealth
        );

        UpdateHealthUI();
    }

    private void UpdateHealthUI()
    {
        if (healthUI != null)
        {
            healthUI.SetHealth(
                currentHealth,
                stats.MaxHealth
            );
        }
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        AudioManager.Instance?.PlayPlayerExplosion();
        if (SectorRunManager.Instance != null)
        {
            SectorRunManager.Instance.PlayerDied();
        }

        Destroy(gameObject);
    }
}