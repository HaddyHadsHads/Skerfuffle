
using Fusion;
using UnityEngine;

public class EngineerResourceManager : NetworkBehaviour
{
    public static EngineerResourceManager Instance { get; private set; }

    [Header("Shared Team Resources")]
    [Networked]
    public int TeamMats { get; private set; }

    public override void Spawned()
    {
        Instance = this;

        if (HasStateAuthority)
        {
            TeamMats = 0;
            Debug.Log("Engineer Resource Manager initialized. Team Mats: 0");
        }
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (Instance == this)
            Instance = null;
    }

    // Adds Mats to the shared team supply.
    // Only State Authority can modify the amount.
    public void AddMats(int amount)
    {
        if (!HasStateAuthority)
            return;

        if (amount <= 0)
            return;

        TeamMats += amount;

        Debug.Log(
            "Team collected " + amount +
            " Mats. Total: " + TeamMats
        );
    }

    // Attempts to spend Mats.
    // Returns false if the team cannot afford the purchase.
    public bool TrySpendMats(int amount)
    {
        if (!HasStateAuthority)
            return false;

        if (amount <= 0)
            return false;

        if (TeamMats < amount)
        {
            Debug.Log(
                "Not enough Mats! Required: " +
                amount + " | Available: " + TeamMats
            );

            return false;
        }

        TeamMats -= amount;

        Debug.Log(
            "Team spent " + amount +
            " Mats. Remaining: " + TeamMats
        );

        return true;
    }
}
