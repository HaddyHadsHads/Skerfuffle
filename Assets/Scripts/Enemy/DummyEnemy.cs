
using Fusion;
using UnityEngine;

public class DummyEnemy : NetworkBehaviour
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 3;
    [Header("Enemy Attributes")]
    [SerializeField] private bool isFlying = false;

    public bool IsFlying => isFlying;

    [Networked]
    public int CurrentHealth { get; private set; }

    [Networked]
    public PlayerRef LastHitBy { get; private set; }
    public int MaxHealth => maxHealth;
    private CampgroundObjective owningObjective;
    private WorldObject linkedWorldObject;

    private enum EnemyRole
    {
        Extermination,
        InitialDominationGuard,
        DominationWave,
        AssassinationBoss,
        AssassinationEnemy
    }

    private EnemyRole enemyRole = EnemyRole.Extermination;
    private int waveNumber;

    public override void Spawned()
    {
        if (HasStateAuthority)
        {
            CurrentHealth = maxHealth;
            LastHitBy = PlayerRef.None;

            RegisterWithCampground();
        }
    }

    public void TakeDamage(PlayerRef shooter, int damage)
    {
        if (!HasStateAuthority || CurrentHealth <= 0)
            return;

        CurrentHealth -= damage;
        LastHitBy = shooter;

        Debug.Log(
            "Enemy role: " + enemyRole +
            " | HP: " + CurrentHealth + "/" + maxHealth
        );

        if (CurrentHealth <= 0)
        {
            Debug.Log(
                "Enemy defeated. Role: " + enemyRole +
                " | Last hit by: " + LastHitBy
            );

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

                    case EnemyRole.AssassinationBoss:
                        owningObjective.AssassinationBossKilled();
                        break;
                }
            }
            else
            {
                Debug.LogWarning(
                    "Enemy was defeated without an owning objective."
                );
            }

            Runner.Despawn(Object);
            return;
        }

        if (enemyRole == EnemyRole.AssassinationBoss &&
            owningObjective != null)
        {
            Debug.Log(
                "Assassination boss health callback triggered."
            );

            owningObjective.AssassinationBossHealthChanged(
                CurrentHealth,
                maxHealth
            );
        }
    }
    private void RegisterWithCampground()
    {
        if (owningObjective == null)
            return;

        linkedWorldObject =
            owningObjective.GetComponent<WorldObject>();

        if (linkedWorldObject != null)
        {
            linkedWorldObject.RegisterLinkedEnemy(Object);
        }
    }

    public override void Despawned(
        NetworkRunner runner,
        bool hasState)
    {
        if (linkedWorldObject != null)
        {
            linkedWorldObject.UnregisterLinkedEnemy(Object);
        }
    }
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

    // Assassination miniboss setup.
    public void SetAssassinationBoss(
        CampgroundObjective objective)
    {
        owningObjective = objective;
        enemyRole = EnemyRole.AssassinationBoss;

        Debug.Log("Assassination boss role assigned.");
    }

    // Assassination regular enemy setup.
    public void SetAssassinationEnemy(
        CampgroundObjective objective)
    {
        owningObjective = objective;
        enemyRole = EnemyRole.AssassinationEnemy;
    }
}
