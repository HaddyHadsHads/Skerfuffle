
using Fusion;
using UnityEngine;

public class DummyEnemy : NetworkBehaviour
{
    [Header("Health")]
    [SerializeField] private float maxHealth = 3f;

    [Header("Enemy Attributes")]
    [SerializeField] private bool isFlying = false;

    public bool IsFlying => isFlying;

    [Networked]
    public float CurrentHealth { get; private set; }

    [Networked]
    public PlayerRef LastHitBy { get; private set; }
    public float MaxHealth => maxHealth;
    private CampgroundObjective owningObjective;
    private WorldObject linkedWorldObject;

    [Header("Mats Drop")]
    [SerializeField] private NetworkObject matsPickupPrefab;

    [SerializeField, Range(0f, 100f)]
    private float matsDropChance = 30f;

    [SerializeField] private int minMatsPerDrop = 1;
    [SerializeField] private int maxMatsPerDrop = 1;

    [Header("Point Reward")]
    [SerializeField] private int minKillPoints = 10;
    [SerializeField] private int maxKillPoints = 20;

    [Header("Ultimate Charge")]
    [SerializeField] private float killChargeRadius = 10f;

    [Header("Damage Numbers")]
    [SerializeField] private FloatingDamageNumber damageNumberPrefab;

    [Header("Damage Number Spawn Area")]
    [SerializeField] private float damageNumberRadius = 0.8f;
    [SerializeField] private float damageNumberHeight = 0.5f;


    [Networked]
    public NetworkBool IsMainBoss { get; private set; }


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

    public void SetAsMainBoss()
    {
        if (!HasStateAuthority)
            return;

        IsMainBoss = true;
    }

    public void TakeDamage(PlayerRef shooter, float damage)
    {
        if (!HasStateAuthority || CurrentHealth <= 0)
            return;

        float actualDamage = Mathf.Min(damage, CurrentHealth);

        CurrentHealth -= actualDamage;

        RPC_ShowDamageNumber(actualDamage);

        // Update the main boss health HUD.
        if (IsMainBoss)
        {
            BossSpawner bossSpawner =
                FindFirstObjectByType<BossSpawner>();

            if (bossSpawner != null)
            {
                bossSpawner.UpdateMainBossHealth(
                    CurrentHealth,
                    maxHealth
                );
            }
        }

        // Minion damage uses PlayerRef.None.
        // Preserve the last player who damaged this enemy.
        if (shooter != PlayerRef.None)
        {
            LastHitBy = shooter;
        }

        if (CurrentHealth <= 0)
        {
            // Notify the main boss spawner before despawning.
            if (IsMainBoss)
            {
                BossSpawner bossSpawner =
                    FindFirstObjectByType<BossSpawner>();

                if (bossSpawner != null)
                    bossSpawner.NotifyMainBossDefeated();
            }

            AwardKillPoints();

            ClassAbilityController.AwardNearbyKillCharge(
                Runner,
                transform.position,
                killChargeRadius
            );

            TryDropMats();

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
            else if (!IsMainBoss)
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

            owningObjective.AssassinationBossHealthChanged(
                CurrentHealth,
                maxHealth
            );
        }
    }


    private void AwardKillPoints()
    {
        if (!HasStateAuthority)
            return;

        // No player attribution means no kill reward.
        if (LastHitBy == PlayerRef.None)
            return;

        int reward = Random.Range(
            minKillPoints,
            maxKillPoints + 1
        );

        foreach (PlayerRef player in Runner.ActivePlayers)
        {
            NetworkObject playerObject;

            if (!Runner.TryGetPlayerObject(
                player,
                out playerObject))
            {
                continue;
            }

            if (playerObject == null ||
                !playerObject.IsValid)
            {
                continue;
            }

            PlayerPoints playerPoints =
                playerObject.GetComponent<PlayerPoints>();

            if (playerPoints == null)
            {
                Debug.LogWarning(
                    "Player prefab is missing PlayerPoints!"
                );
                continue;
            }

            int pointsToAward;

            if (player == LastHitBy)
            {
                pointsToAward = reward;
            }
            else
            {
                pointsToAward = reward / 2;
            }

            playerPoints.AwardPoints(pointsToAward);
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


    private bool IsAnEngineerPresent()
    {
        foreach (PlayerRef player in Runner.ActivePlayers)
        {
            if (!Runner.TryGetPlayerObject(
                player, out NetworkObject playerObject))
                continue;

            if (playerObject == null || !playerObject.IsValid)
                continue;

            Movement movement = playerObject.GetComponent<Movement>();

            if (movement != null &&
                movement.SelectedClass == PlayerClass.Engineer)
            {
                return true;
            }
        }

        return false;
    }

    private void TryDropMats()
    {
        if (!HasStateAuthority)
            return;

        // No Mats drops without an Engineer in the session.
        if (!IsAnEngineerPresent())
            return;

        if (matsPickupPrefab == null)
        {
            Debug.LogWarning(
                "DummyEnemy is missing its Mats Pickup Prefab!"
            );
            return;
        }

        // Roll the drop chance.
        if (Random.Range(0f, 100f) >= matsDropChance)
            return;

        int minimum = Mathf.Max(1, minMatsPerDrop);
        int maximum = Mathf.Max(minimum, maxMatsPerDrop);

        int amount = Random.Range(minimum, maximum + 1);

        NetworkObject pickupObject = Runner.Spawn(
            matsPickupPrefab,
            transform.position,
            Quaternion.identity,
            onBeforeSpawned: (runner, spawnedObject) =>
            {
                MatsPickup pickup =
                    spawnedObject.GetComponent<MatsPickup>();

                if (pickup != null)
                    pickup.Initialize(amount);
            }
        );

        if (pickupObject != null)
        {
            Debug.Log(
                "Enemy dropped " + amount + " Mats!"
            );
        }
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_ShowDamageNumber(float damage)
    {
        if (damageNumberPrefab == null)
            return;

        // Pick a random position inside a circle.
        Vector2 randomOffset = Random.insideUnitCircle * damageNumberRadius;

        Vector3 spawnPosition = transform.position + new Vector3(
            randomOffset.x,
            randomOffset.y + damageNumberHeight,
            0f
        );

        FloatingDamageNumber number = Instantiate(
            damageNumberPrefab,
            spawnPosition,
            Quaternion.identity
        );

        number.Initialize(damage);
    }

}
