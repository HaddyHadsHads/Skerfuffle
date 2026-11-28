
using Fusion;
using UnityEngine;

public class EnemyProjectile : NetworkBehaviour
{
    [Header("Projectile Settings")]
    [SerializeField] private LayerMask hitLayers;

    private Vector2 direction;
    private float speed;
    private float lifetime;

    [Networked]
    private TickTimer LifeTimer { get; set; }

    public void Init(
        Vector2 shootDirection,
        float projectileSpeed,
        float projectileLifetime)
    {
        direction = shootDirection.normalized;
        speed = projectileSpeed;
        lifetime = projectileLifetime;
    }

    public override void Spawned()
    {
        if (!HasStateAuthority)
            return;

        LifeTimer = TickTimer.CreateFromSeconds(
            Runner,
            lifetime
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

        Runner.Despawn(Object);
    }
}
