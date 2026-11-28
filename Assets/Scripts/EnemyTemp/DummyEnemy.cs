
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

    private enum EnemyRole
    {
        Extermination,
        InitialDominationGuard,
        DominationWave
    }

    private EnemyRole enemyRole = EnemyRole.Extermination;
    private int waveNumber;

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
        if (!HasStateAuthority || CurrentHealth <= 0)
            return;

        CurrentHealth -= damage;
        LastHitBy = shooter;

        Debug.Log(
            "Dummy Enemy hit by Player " + shooter +
            " | HP: " + CurrentHealth + "/" + maxHealth
        );

        if (CurrentHealth <= 0)
        {
            Debug.Log("Dummy Enemy defeated. Last hit by " + LastHitBy);

            if (owningObjective != null)
            {
                switch (enemyRole)
                {
                    case EnemyRole.Extermination:
                        owningObjective.EnemyKilled();
                        break;

                    case EnemyRole.InitialDominationGuard:
                        owningObjective.InitialDominationGuardKilled();
                        break;

                    case EnemyRole.DominationWave:
                        owningObjective.DominationWaveEnemyKilled(waveNumber);
                        break;
                }
            }

            Runner.Despawn(Object);
        }
    }

    // Existing Extermination setup.
    public void SetOwningObjective(CampgroundObjective objective)
    {
        owningObjective = objective;
        enemyRole = EnemyRole.Extermination;
    }

    // Domination setup.
    public void SetDominationRole(
        CampgroundObjective objective,
        bool isWaveEnemy,
        int assignedWaveNumber)
    {
        owningObjective = objective;

        if (isWaveEnemy)
        {
            enemyRole = EnemyRole.DominationWave;
            waveNumber = assignedWaveNumber;
        }
        else
        {
            enemyRole = EnemyRole.InitialDominationGuard;
            waveNumber = 0;
        }
    }
}
