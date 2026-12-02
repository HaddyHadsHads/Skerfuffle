
using Fusion;
using UnityEngine;

public class Dispenser : NetworkBehaviour
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 33;

    [Networked]
    public int CurrentHealth { get; private set; }

    [Header("Healing")]
    [SerializeField] private float healingRadius = 2f;
    [SerializeField] private float healingPerSecond = 8f;

    [Networked]
    private TickTimer HealingTimer { get; set; }

    [Header("Healing Detection")]
    [SerializeField] private LayerMask playerLayer;

    private readonly Collider2D[] nearbyColliders =
        new Collider2D[16];

    private float healingRemainder;

    public override void Spawned()
    {
        if (!HasStateAuthority)
            return;

        CurrentHealth = maxHealth;
        HealingTimer = TickTimer.CreateFromSeconds(Runner, 0.1f);
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority)
            return;

        if (!HealingTimer.Expired(Runner))
            return;

        HealingTimer = TickTimer.CreateFromSeconds(Runner, 0.1f);

        HealNearbyPlayers();
    }


    private void HealNearbyPlayers()
    {
        int count = Physics2D.OverlapCircleNonAlloc(
            transform.position,
            healingRadius,
            nearbyColliders,
            playerLayer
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


    public void TakeDamage(int damage)
    {
        if (!HasStateAuthority || damage <= 0)
            return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);

        if (CurrentHealth <= 0)
        {
            Debug.Log("Dispenser destroyed!");

            Runner.Despawn(Object);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;

        Gizmos.DrawWireSphere(
            transform.position,
            healingRadius
        );
    }
}
