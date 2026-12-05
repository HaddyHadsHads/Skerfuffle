
using Fusion;
using UnityEngine;

public class BossSpawner : NetworkBehaviour
{
    [Header("Boss Settings")]
    [SerializeField] private NetworkObject minibossPrefab;
    [SerializeField] private float spawnDelay = 180f;
    [SerializeField] private Vector3 spawnPosition = Vector3.zero;

    [Header("References")]
    [SerializeField] private LobbyManager lobbyManager;

    [Networked]
    private TickTimer BossSpawnTimer { get; set; }

    [Networked]
    private NetworkBool BossHasSpawned { get; set; }

    [Networked]
    private NetworkBool BossSpawnFailed { get; set; }

    [Networked]
    private NetworkBool BossDefeated { get; set; }

    [Networked]
    private float CurrentBossHealth { get; set; }

    [Networked]
    private float MaximumBossHealth { get; set; }

    public bool HasSpawnedBoss => BossHasSpawned;
    public bool IsBossSpawnFailed => BossSpawnFailed;
    public bool IsBossDefeated => BossDefeated;

    public float BossHealth => CurrentBossHealth;
    public float BossMaxHealth => MaximumBossHealth;

    public bool IsBossTimerActive =>
        BossSpawnTimer.IsRunning && !BossHasSpawned;

    public float BossTimeRemaining =>
        BossSpawnTimer.RemainingTime(Runner) ?? 0f;

    public override void Spawned()
    {
        if (!HasStateAuthority)
            return;

        BossSpawnTimer = TickTimer.None;
        BossHasSpawned = false;
        BossSpawnFailed = false;
        BossDefeated = false;

        CurrentBossHealth = 0f;
        MaximumBossHealth = 0f;

        Debug.Log("Boss Spawner initialized.");
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority)
            return;

        if (lobbyManager == null)
            lobbyManager = FindFirstObjectByType<LobbyManager>();

        if (lobbyManager == null || !lobbyManager.IsSpawned)
            return;

        // Start countdown when gameplay begins.
        if (lobbyManager.CurrentState == LobbyGameState.Playing &&
            !BossSpawnTimer.IsRunning &&
            !BossHasSpawned &&
            !BossSpawnFailed)
        {
            BossSpawnTimer =
                TickTimer.CreateFromSeconds(Runner, spawnDelay);

            Debug.Log("Boss countdown started: " + spawnDelay + " seconds.");
        }

        if (!BossSpawnTimer.Expired(Runner))
            return;

        if (BossHasSpawned || BossSpawnFailed)
            return;

        if (minibossPrefab == null)
        {
            BossSpawnFailed = true;
            BossSpawnTimer = TickTimer.None;

            Debug.LogError("Boss prefab is not assigned!");
            return;
        }

        // Spawn the main boss.
        NetworkObject spawnedBoss = Runner.Spawn(
            minibossPrefab,
            spawnPosition,
            Quaternion.identity
        );

        if (spawnedBoss == null)
            return;

        DummyEnemy bossEnemy =
            spawnedBoss.GetComponent<DummyEnemy>();

        if (bossEnemy == null)
        {
            Debug.LogError(
                "Main boss prefab is missing DummyEnemy!"
            );

            Runner.Despawn(spawnedBoss);

            BossSpawnFailed = true;
            BossSpawnTimer = TickTimer.None;
            return;
        }

        // Identify this enemy as the main boss.
        bossEnemy.SetAsMainBoss();

        // Initialize the boss HUD health values.
        RegisterMainBoss(
            bossEnemy.CurrentHealth,
            bossEnemy.MaxHealth
        );

        BossHasSpawned = true;
        BossSpawnTimer = TickTimer.None;

        Debug.Log("Main boss spawned!");
    }

    public void RegisterMainBoss(float currentHealth, float maxHealth)
    {
        if (!HasStateAuthority)
            return;

        CurrentBossHealth = currentHealth;
        MaximumBossHealth = maxHealth;
    }

    public void UpdateMainBossHealth(float currentHealth, float maxHealth)
    {
        if (!HasStateAuthority || BossDefeated)
            return;

        CurrentBossHealth = Mathf.Max(0f, currentHealth);
        MaximumBossHealth = maxHealth;
    }

    public void NotifyMainBossDefeated()
    {
        if (!HasStateAuthority)
            return;

        CurrentBossHealth = 0f;
        BossDefeated = true;

        Debug.Log("MAIN BOSS DEFEATED!");
    }
}
