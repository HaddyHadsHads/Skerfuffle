
using System.Collections.Generic;
using Fusion;
using UnityEngine;

public class CowboyUltHitbox : NetworkBehaviour
{
    [Header("Damage Settings")]
    [SerializeField] private int damagePerTick = 2;
    [SerializeField] private float damageInterval = 0.2f;
    [SerializeField] private LayerMask enemyLayers = ~0;

    [SerializeField] private float forwardOffset = 1f;

    [Header("Hitbox")]
    [SerializeField] private PolygonCollider2D hitboxCollider;

    [Networked]
    private PlayerRef Owner { get; set; }

    [Networked]
    private float LifetimeSeconds { get; set; }

    [Networked]
    private TickTimer LifetimeTimer { get; set; }

    [Networked]
    private TickTimer DamageTimer { get; set; }

    private ContactFilter2D contactFilter;
    private Transform weaponConnection;

    private readonly List<Collider2D> overlappingColliders =
        new List<Collider2D>();

    private readonly HashSet<DummyEnemy> damagedEnemies =
        new HashSet<DummyEnemy>();

    // Called by ClassAbilityController before the prefab spawns.
    public void Initialize(PlayerRef owner, float duration)
    {
        Owner = owner;
        LifetimeSeconds = duration;
    }

    public override void Spawned()
    {
        if (!HasStateAuthority)
            return;

        if (hitboxCollider == null)
            hitboxCollider = GetComponentInChildren<PolygonCollider2D>();

        if (hitboxCollider == null)
        {
            Debug.LogError("CowboyUltHitbox: PolygonCollider2D missing!");
            Runner.Despawn(Object);
            return;
        }

        weaponConnection = transform.Find("WeaponConnection");

        if (weaponConnection == null)
        {
            Debug.LogError(
                "CowboyUltHitbox: WeaponConnection not found!"
            );

            Runner.Despawn(Object);
            return;
        }

        contactFilter = new ContactFilter2D();
        contactFilter.SetLayerMask(enemyLayers);
        contactFilter.useTriggers = true;

        LifetimeTimer = TickTimer.CreateFromSeconds(
            Runner,
            LifetimeSeconds
        );

        DamageTimer = TickTimer.None;

        UpdateFollowOwner();

        // Deal damage immediately when the hitbox appears.
        DamageOverlappingEnemies();

        DamageTimer = TickTimer.CreateFromSeconds(
            Runner,
            damageInterval
        );
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority)
            return;

        // Despawn after the ultimate duration.
        if (LifetimeTimer.Expired(Runner))
        {
            Runner.Despawn(Object);
            return;
        }

        // Follow the Cowboy's position and aim.
        if (!UpdateFollowOwner())
        {
            Runner.Despawn(Object);
            return;
        }

        // Deal periodic damage to enemies inside the collider.
        if (DamageTimer.Expired(Runner))
        {
            DamageOverlappingEnemies();

            DamageTimer = TickTimer.CreateFromSeconds(
                Runner,
                damageInterval
            );
        }
    }

    private bool UpdateFollowOwner()
    {
        if (!Runner.TryGetPlayerObject(
            Owner,
            out NetworkObject ownerObject))
            return false;

        if (ownerObject == null || !ownerObject.IsValid)
            return false;

        // Find the Cowboy's aim direction.
        Movement movement =
            ownerObject.GetComponent<Movement>();

        if (movement == null)
            return false;

        // Find the equipped gun's muzzle.
        Shooting shooting =
            ownerObject.GetComponentInChildren<Shooting>(true);

        if (shooting == null || shooting.MuzzleConnection == null)
            return false;

        if (weaponConnection == null)
            return false;

        Vector2 aimDirection = movement.NetworkAimDirection;

        if (aimDirection.sqrMagnitude < 0.001f)
            return false;

        // Calculate rotation.
        // The cone's point is on its local right (+X),
        // while its wide end faces local left (-X).
        float angle =
            Mathf.Atan2(aimDirection.y, aimDirection.x)
            * Mathf.Rad2Deg;

        transform.rotation = Quaternion.Euler(
            0f,
            0f,
            angle + 90f
        );

        // Calculate the offset from the prefab origin
        // to the WeaponConnection point.
        Vector3 connectionOffset =
            transform.TransformVector(
                weaponConnection.localPosition
            );

        // Keep the cone's point attached to the gun muzzle.
        Vector3 forwardDirection = new Vector3(
            aimDirection.x,
            aimDirection.y,
            0f
        ).normalized;

        transform.position =
            shooting.MuzzleConnection.position
            - connectionOffset
            + forwardDirection * forwardOffset;

        return true;
        }

    private void DamageOverlappingEnemies()
    {
        if (hitboxCollider == null)
            return;

        // Make sure the physics query uses the updated hitbox transform.
        Physics2D.SyncTransforms();

        overlappingColliders.Clear();
        damagedEnemies.Clear();

        hitboxCollider.Overlap(
            contactFilter,
            overlappingColliders
        );

        foreach (Collider2D hit in overlappingColliders)
        {
            if (hit == null)
                continue;

            DummyEnemy enemy =
                hit.GetComponentInParent<DummyEnemy>();

            if (enemy == null || damagedEnemies.Contains(enemy))
                continue;

            if (enemy.Object == null || !enemy.Object.IsValid)
                continue;

            damagedEnemies.Add(enemy);

            enemy.TakeDamage(
                Owner,
                damagePerTick
            );
        }
    }
}
