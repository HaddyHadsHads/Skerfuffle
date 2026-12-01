
using Fusion;
using UnityEngine;

public class NetworkBullet : NetworkBehaviour
{
    private float _speed = 3f;
    private float _lifetime = 3f;
    private float _damage = 1f;
    private int _shotId;

    [Networked]
    public PlayerRef Shooter { get; private set; }

    [Networked]
    private TickTimer LifeTimer { get; set; }

    public void Init(
        float speed,
        float lifetime,
        PlayerRef shooter,
        float damage,
        int shotId)
    {
        _speed = speed;
        _lifetime = lifetime;
        Shooter = shooter;
        _damage = Mathf.Max(0f, damage);
        _shotId = shotId;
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

        DummyEnemy enemy = other.GetComponentInParent<DummyEnemy>();

        if (enemy == null) return;
        if (other.transform != enemy.transform) return;

        // Make sure this enemy has been spawned into Fusion.
        if (enemy.Object == null || !enemy.Object.IsValid)
        {
            return;
        }

        // Only register hits against living enemies.
        if (enemy.CurrentHealth > 0 && _damage > 0)
        {
            enemy.TakeDamage(Shooter, _damage);

            RegisterCowboyHit();
        }

        Runner.Despawn(Object);
    }

    private void RegisterCowboyHit()
    {
        if (!Runner.TryGetPlayerObject(
            Shooter,
            out NetworkObject playerObject))
            return;

        if (playerObject == null || !playerObject.IsValid)
            return;

        ClassAbilityController controller =
            playerObject.GetComponent<ClassAbilityController>();

        if (controller != null)
            controller.RegisterCowboyShotHit(_shotId);
    }
}
