
using Fusion;
using UnityEngine;

public class MatsPickup : NetworkBehaviour
{
    [Header("Pickup Settings")]
    [SerializeField] private float lifetime = 30f;

    [Networked]
    public int Amount { get; private set; }

    [Networked]
    private TickTimer LifetimeTimer { get; set; }

    [Networked]
    private NetworkBool HasBeenCollected { get; set; }

    public override void Spawned()
    {
        if (HasStateAuthority)
        {
            LifetimeTimer = TickTimer.CreateFromSeconds(
                Runner, lifetime
            );
        }
    }

    // Called by the enemy before the pickup spawns.
    public void Initialize(int amount)
    {
        if (!HasStateAuthority)
            return;

        Amount = Mathf.Max(1, amount);
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority)
            return;

        if (LifetimeTimer.Expired(Runner))
        {
            Runner.Despawn(Object);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!HasStateAuthority || HasBeenCollected)
            return;

        // Find the player that touched the pickup.
        NetworkObject playerObject =
            other.GetComponentInParent<NetworkObject>();

        if (playerObject == null || !playerObject.IsValid)
            return;

        // Make sure this is an actual player.
        Movement playerMovement =
            playerObject.GetComponent<Movement>();

        if (playerMovement == null)
            return;

        EngineerResourceManager resourceManager =
            EngineerResourceManager.Instance;

        if (resourceManager == null ||
            !resourceManager.HasStateAuthority)
        {
            Debug.LogWarning("Cannot collect Mats: Resource Manager missing!");
            return;
        }

        HasBeenCollected = true;

        resourceManager.AddMats(Amount);

        Debug.Log(
            playerObject.InputAuthority +
            " collected " + Amount + " Mats!"
        );

        Runner.Despawn(Object);
    }
}
