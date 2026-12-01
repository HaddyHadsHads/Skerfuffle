using System.Collections.Generic;
using UnityEngine;

public class MinibossDamageHitbox : MonoBehaviour
{
    [SerializeField] private MinibossAttack minibossAttack;
    [SerializeField] private int damage = 20;

    private readonly HashSet<PlayerHealth> damagedPlayers =
        new HashSet<PlayerHealth>();

    public void ResetHitPlayers()
    {
        damagedPlayers.Clear();
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!minibossAttack.HasStateAuthority ||
            !minibossAttack.IsDamageActive)
            return;

        PlayerHealth playerHealth =
            other.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null ||
            playerHealth.IsDowned ||
            damagedPlayers.Contains(playerHealth))
            return;

        damagedPlayers.Add(playerHealth);
        playerHealth.TakeDamage(damage);
    }
}
