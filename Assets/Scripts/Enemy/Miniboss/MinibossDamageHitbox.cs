
using System.Collections.Generic;
using UnityEngine;

public class MinibossDamageHitbox : MonoBehaviour
{
    [SerializeField] private MinibossAttack minibossAttack;
    [SerializeField] private int damage = 20;

    private readonly HashSet<PlayerHealth> damagedPlayers =
        new HashSet<PlayerHealth>();

    private readonly HashSet<BuildingHealth> damagedBuildings =
        new HashSet<BuildingHealth>();

    public void ResetHitPlayers()
    {
        damagedPlayers.Clear();
        damagedBuildings.Clear();
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!minibossAttack.HasStateAuthority ||
            !minibossAttack.IsDamageActive)
            return;

        // Check for a player first.
        PlayerHealth playerHealth =
            other.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null)
        {
            if (playerHealth.IsDowned ||
                damagedPlayers.Contains(playerHealth))
                return;

            damagedPlayers.Add(playerHealth);
            playerHealth.TakeDamage(damage);
            return;
        }

        // Otherwise, check for a building.
        BuildingHealth buildingHealth =
            other.GetComponentInParent<BuildingHealth>();

        if (buildingHealth == null ||
            buildingHealth.IsDestroyed ||
            damagedBuildings.Contains(buildingHealth))
            return;

        damagedBuildings.Add(buildingHealth);
        buildingHealth.TakeDamage(damage);
    }
}
