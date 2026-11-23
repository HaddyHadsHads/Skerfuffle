using Fusion;
using UnityEngine;

// Put this on the bullet prefab together with NetworkObject and NetworkTransform.
// The bullet's Rigidbody2D (if any) should be set to Kinematic, because this
// script moves it through the transform.
public class NetworkBullet : NetworkBehaviour
{
    private float _speed = 3f;
    private float _lifetime = 3f;

    [Networked] private TickTimer LifeTimer { get; set; }

    // Called by Shooting before the bullet is spawned.
    public void Init(float speed, float lifetime)
    {
        _speed = speed;
        _lifetime = lifetime;
    }

    public override void Spawned()
    {
        if (HasStateAuthority)
        {
            LifeTimer = TickTimer.CreateFromSeconds(Runner, _lifetime);
        }
    }

    public override void FixedUpdateNetwork()
    {
        // Only the authority moves and despawns the bullet; NetworkTransform syncs it to everyone else.
        if (!HasStateAuthority) return;

        if (LifeTimer.Expired(Runner))
        {
            Runner.Despawn(Object);
            return;
        }

        transform.position += transform.up * (_speed * Runner.DeltaTime);
    }
}