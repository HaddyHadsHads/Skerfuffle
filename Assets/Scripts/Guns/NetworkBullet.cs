
using Fusion;
using UnityEngine;

public class NetworkBullet : NetworkBehaviour
{
    private float _speed = 3f;
    private float _lifetime = 3f;
    private int _damage = 1;

    [Networked]
    public PlayerRef Shooter { get; private set; }

    [Networked]
    private TickTimer LifeTimer { get; set; }

    // Called by Shooting before the bullet finishes spawning.
    public void Init(
        float speed,
        float lifetime,
        PlayerRef shooter,
        int damage)
    {
        _speed = speed;
        _lifetime = lifetime;
        Shooter = shooter;
        _damage = Mathf.Max(0, damage);
    }

    public override void Spawned()
    {
        if (HasStateAuthority)
        {
            LifeTimer = TickTimer.CreateFromSeconds(
                Runner,
                _lifetime
            );
        }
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
            transform.up * (_speed * Runner.DeltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!HasStateAuthority)
            return;

        // Find the enemy's root DummyEnemy.
        DummyEnemy enemy =
            other.GetComponentInParent<DummyEnemy>();

        if (enemy == null)
            return;

        // Only accept colliders attached directly to the enemy root.
        if (other.transform != enemy.transform)
            return;

        enemy.TakeDamage(Shooter, _damage);

        Runner.Despawn(Object);
    }
}
