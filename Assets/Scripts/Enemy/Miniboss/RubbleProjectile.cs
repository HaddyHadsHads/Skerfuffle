
using Fusion;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class RubbleProjectile : NetworkBehaviour
{
    [Header("Projectile Settings")]
    [SerializeField] private LayerMask hitLayers;
    [SerializeField] private int damage = 5;

    private Rigidbody2D rb;

    private Vector2 direction;
    private float speed;
    private float lifetime;

    [Networked]
    private TickTimer LifeTimer { get; set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
    }

    public void Launch(
        Vector2 launchDirection,
        float projectileSpeed,
        float projectileLifetime)
    {
        direction = launchDirection.normalized;
        speed = projectileSpeed;
        lifetime = projectileLifetime;
    }

    public override void Spawned()
    {
        if (!HasStateAuthority)
            return;

        rb.linearVelocity = Vector2.zero;
        LifeTimer = TickTimer.CreateFromSeconds(
            Runner, lifetime
        );
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority)
            return;

        if (LifeTimer.Expired(Runner))
        {
            Runner.Despawn(Object);
            return;
        }

        transform.position +=
            (Vector3)(direction * speed * Runner.DeltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!HasStateAuthority)
            return;

        int otherLayer = other.gameObject.layer;

        if ((hitLayers.value & (1 << otherLayer)) == 0)
            return;

        // Player damage.
        PlayerHealth playerHealth =
            other.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null && !playerHealth.IsDowned)
        {
            playerHealth.TakeDamage(damage);
        }
        else
        {
            // Building damage.
            BuildingHealth buildingHealth =
                other.GetComponentInParent<BuildingHealth>();

            if (buildingHealth != null &&
                !buildingHealth.IsDestroyed)
            {
                buildingHealth.TakeDamage(damage);
            }
        }

        Runner.Despawn(Object);
    }
}
