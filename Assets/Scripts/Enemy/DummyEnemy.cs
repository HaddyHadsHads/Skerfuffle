using Fusion;
using UnityEngine;

public class DummyEnemy : NetworkBehaviour
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 3;

    [Networked]
    public int CurrentHealth { get; private set; }

    [Networked]
    public PlayerRef LastHitBy { get; private set; }

    private CampgroundObjective owningObjective;

    public override void Spawned()
    {
        if (HasStateAuthority)
        {
            CurrentHealth = maxHealth;
            LastHitBy = PlayerRef.None;

        }
    }

    public void TakeDamage(PlayerRef shooter, int damage)
    {
        if (!HasStateAuthority)
            return;

        CurrentHealth -= damage;
        LastHitBy = shooter;

        Debug.Log(
            "Dummy Enemy hit by Player " + shooter +
            " | HP: " + CurrentHealth + "/" + maxHealth
        );

        if (CurrentHealth <= 0)
        {
            Debug.Log("Dummy Enemy defeated. Last hit by Player " + LastHitBy);

            if (owningObjective != null)
            {
                owningObjective.EnemyKilled();
            }

            Runner.Despawn(Object);
        }
    }

    public void SetOwningObjective(CampgroundObjective objective)
    {
        owningObjective = objective;
    }

}
