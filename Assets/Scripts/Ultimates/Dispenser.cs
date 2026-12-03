
using Fusion;
using UnityEngine;

public class Dispenser : NetworkBehaviour
{
    [Header("Healing")]
    [SerializeField] private float healingPerSecond = 8f;

    [Header("Healing Detection")]
    [SerializeField] private Collider2D healingCollider;
    [SerializeField] private LayerMask playerLayer;

    [Networked]
    private TickTimer HealingTimer { get; set; }

    private readonly Collider2D[] nearbyColliders =
        new Collider2D[16];

    public override void Spawned()
    {
        if (!HasStateAuthority)
            return;

        HealingTimer = TickTimer.CreateFromSeconds(
            Runner, 0.1f
        );
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority)
            return;

        if (!HealingTimer.Expired(Runner))
            return;

        HealingTimer = TickTimer.CreateFromSeconds(
            Runner, 0.1f
        );

        HealNearbyPlayers();
    }

    private void HealNearbyPlayers()
    {
        if (healingCollider == null)
            return;

        int count = Physics2D.OverlapCollider(
            healingCollider,
            new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = playerLayer,
                useTriggers = true
            },
            nearbyColliders
        );

        float healAmount = healingPerSecond * 0.1f;

        for (int i = 0; i < count; i++)
        {
            Collider2D nearbyCollider = nearbyColliders[i];

            if (nearbyCollider == null)
                continue;

            PlayerHealth playerHealth =
                nearbyCollider.GetComponentInParent<PlayerHealth>();

            if (playerHealth == null)
                continue;

            if (playerHealth.IsDowned)
                continue;

            if (playerHealth.CurrentHealth >= playerHealth.MaxHealth)
                continue;

            playerHealth.HealFraction(healAmount);
        }
    }
}
