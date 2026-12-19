using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class PlanetHazard2D : MonoBehaviour
{
    [Header("Damage")]
    [Tooltip("Damage dealt to players and enemies on contact.")]
    [SerializeField] private int collisionDamage = 999999;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerHealth playerHealth =
            other.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(collisionDamage);
            return;
        }

        BaseEnemy enemy =
            other.GetComponentInParent<BaseEnemy>();

        if (enemy != null)
        {
            enemy.TakeDamage(collisionDamage);
        }
    }
}