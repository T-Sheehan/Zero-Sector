using UnityEngine;

public class PlanetEnemyImpact : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        KillEnemy(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        KillEnemy(other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        KillEnemy(collision.collider);
    }

    private void KillEnemy(Collider2D other)
    {
        BaseEnemy enemy =
            other.GetComponentInParent<BaseEnemy>();

        if (enemy == null)
            return;

        int remainingHealth = enemy.GetCurrentHealth();

        if (remainingHealth <= 0)
            return;

        enemy.TakeDamage(remainingHealth);
    }
}