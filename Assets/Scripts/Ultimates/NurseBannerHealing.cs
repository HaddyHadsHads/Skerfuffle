
using Fusion;
using UnityEngine;

public class NurseHealingBanner : NetworkBehaviour
{
    [Header("Banner Settings")]
    [SerializeField] private float duration = 10f;
    [SerializeField] private float healingRadius = 5f;

    [Header("Healing")]
    [SerializeField] private float healingRate = 15f;

    [Networked]
    private TickTimer LifetimeTimer { get; set; }

    public override void Spawned()
    {
        if (HasStateAuthority)
        {
            LifetimeTimer = TickTimer.CreateFromSeconds(
                Runner,
                duration
            );
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority)
            return;

        if (LifetimeTimer.Expired(Runner))
        {
            Runner.Despawn(Object);
            return;
        }

        HealNearbyPlayers();
    }

    private void HealNearbyPlayers()
    {
        float radiusSquared = healingRadius * healingRadius;

        foreach (PlayerRef player in Runner.ActivePlayers)
        {
            if (!Runner.TryGetPlayerObject(
                player,
                out NetworkObject playerObject))
                continue;

            if (playerObject == null || !playerObject.IsValid)
                continue;

            float distanceSquared =
                (playerObject.transform.position - transform.position)
                .sqrMagnitude;

            if (distanceSquared > radiusSquared)
                continue;

            PlayerHealth targetHealth =
                playerObject.GetComponent<PlayerHealth>();

            if (targetHealth == null || targetHealth.IsDowned)
                continue;

            targetHealth.HealFraction(
                healingRate * Runner.DeltaTime
            );
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, healingRadius);
    }
}
