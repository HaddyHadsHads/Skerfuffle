
using System.Collections.Generic;
using Fusion;
using UnityEngine;

public class CampgroundObjective : NetworkBehaviour
{
    public enum ObjectiveType
    {
        Extermination,
        Domination,
        Assassination
    }

    public enum DominationPhase
    {
        None,
        InitialGuards,
        WaitingForWave,
        WaveActive,
        Completed,
        Failed
    }

    [Header("Spawner")]
    [SerializeField] private Spawner enemySpawner;

    [Header("Extermination")]
    [SerializeField] private int enemyCount = 6;

    [Header("Domination")]
    [SerializeField] private int initialGuardCount = 2;
    [SerializeField] private int dominationEnemiesPerWave = 3;
    [SerializeField] private int dominationMaxWaves = 5;
    [SerializeField] private float wavePreparationTime = 3f;
    [SerializeField] private int maxCampgroundHealth = 100;

    [Networked]
    public ObjectiveType SelectedObjective { get; private set; }

    [Networked]
    public bool IsActive { get; private set; }

    [Networked]
    public bool IsCompleted { get; private set; }

    [Networked]
    public bool IsFailed { get; private set; }

    [Networked]
    public int EnemiesKilled { get; private set; }

    [Networked]
    public int CampgroundHealth { get; private set; }

    [Networked]
    public DominationPhase CurrentDominationPhase { get; private set; }

    [Networked]
    public int InitialGuardsRemaining { get; private set; }

    [Networked]
    public int CurrentWave { get; private set; }

    [Networked]
    public int DominationEnemiesRemaining { get; private set; }

    [Networked]
    public float NextWaveCountdown { get; private set; }

    [Header("Participants")]
    [SerializeField] private float participantEnterDistance = 12f;
    [SerializeField] private float participantExitDistance = 16f;

    private readonly HashSet<PlayerRef> participants =
        new HashSet<PlayerRef>();

    public int ParticipantCount => participants.Count;
    public bool ObjectiveSelected => HasSelectedObjective;
    public int TotalEnemies => enemyCount;
    public bool HasSpawned => hasSpawned;

    public Collider2D CampgroundArea { get; private set; }

    [Networked]
    private bool HasSelectedObjective { get; set; }

    private bool hasSpawned;
    private WorldObject worldObject;

    public bool IsParticipant(PlayerRef player)
    {
        return participants.Contains(player);
    }

    public override void Spawned()
    {
        hasSpawned = true;

        worldObject = GetComponent<WorldObject>();
        CampgroundArea = GetComponentInChildren<Collider2D>();

        if (HasStateAuthority)
        {
            IsActive = false;
            IsCompleted = false;
            IsFailed = false;

            EnemiesKilled = 0;
            CampgroundHealth = maxCampgroundHealth;

            HasSelectedObjective = false;

            CurrentDominationPhase = DominationPhase.None;
            InitialGuardsRemaining = 0;
            CurrentWave = 0;
            DominationEnemiesRemaining = 0;
            NextWaveCountdown = 0f;
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority)
            return;

        UpdateParticipants();

        if (!HasSelectedObjective)
        {
            if (worldObject == null || !worldObject.IsDiscovered)
                return;

            SelectRandomObjective();
        }

        if (CurrentDominationPhase == DominationPhase.WaitingForWave)
        {
            NextWaveCountdown -= Runner.DeltaTime;

            if (NextWaveCountdown <= 0f)
            {
                NextWaveCountdown = 0f;
                SpawnDominationWave();
            }
        }
    }

    private void SelectRandomObjective()
    {
        SelectedObjective = (ObjectiveType)Random.Range(0, 3);

        HasSelectedObjective = true;

        Debug.Log("Campground objective selected: " + SelectedObjective);

        ActivateObjective();
    }

    private void ActivateObjective()
    {
        if (IsActive || IsCompleted || IsFailed)
            return;

        IsActive = true;

        switch (SelectedObjective)
        {
            case ObjectiveType.Extermination:
                StartExtermination();
                break;

            case ObjectiveType.Domination:
                StartDomination();
                break;

            case ObjectiveType.Assassination:
                Debug.Log("Assassination objective selected.");
                break;
        }
    }

    private void UpdateParticipants()
    {
        Movement[] players =
            FindObjectsByType<Movement>(FindObjectsSortMode.None);

        foreach (Movement player in players)
        {
            if (player == null ||
                player.Object == null ||
                !player.Object.IsValid)
                continue;

            PlayerRef playerRef = player.Object.InputAuthority;

            float distance = GetWrappedDistance(
                transform.position,
                player.transform.position
            );

            if (participants.Contains(playerRef))
            {
                if (distance > participantExitDistance)
                    participants.Remove(playerRef);
            }
            else
            {
                if (distance <= participantEnterDistance)
                    participants.Add(playerRef);
            }
        }
    }

    private float GetWrappedDistance(Vector2 a, Vector2 b)
    {
        MapWrapManager map = MapWrapManager.Instance;

        if (map == null)
            return Vector2.Distance(a, b);

        float width = map.Right - map.Left;
        float height = map.Top - map.Bottom;

        float dx = Mathf.Abs(a.x - b.x) % width;
        float dy = Mathf.Abs(a.y - b.y) % height;

        dx = Mathf.Min(dx, width - dx);
        dy = Mathf.Min(dy, height - dy);

        return new Vector2(dx, dy).magnitude;
    }

    private void StartExtermination()
    {
        EnemiesKilled = 0;

        if (enemySpawner != null)
            enemySpawner.SpawnBatch(enemyCount);

        Debug.Log("Extermination started. Enemies to kill: " + enemyCount);
    }

    private void StartDomination()
    {
        CampgroundHealth = maxCampgroundHealth;

        CurrentWave = 0;
        DominationEnemiesRemaining = 0;
        NextWaveCountdown = 0f;

        CurrentDominationPhase = DominationPhase.InitialGuards;

        if (enemySpawner != null)
        {
            InitialGuardsRemaining =
                enemySpawner.SpawnInitialDominationEnemies(
                    initialGuardCount,
                    this
                );
        }
        else
        {
            InitialGuardsRemaining = 0;
        }

        Debug.Log(
            "Domination started. Initial guards: " +
            InitialGuardsRemaining
        );

        // If no guards could be spawned, begin the preparation countdown.
        if (InitialGuardsRemaining <= 0)
            StartNextWaveCountdown();
    }

    // Called when an initial Domination guard is defeated.
    public void InitialDominationGuardKilled()
    {
        if (!HasStateAuthority ||
            !IsActive ||
            CurrentDominationPhase != DominationPhase.InitialGuards)
            return;

        InitialGuardsRemaining =
            Mathf.Max(0, InitialGuardsRemaining - 1);

        Debug.Log(
            "Initial guards remaining: " + InitialGuardsRemaining
        );

        if (InitialGuardsRemaining <= 0)
            StartNextWaveCountdown();
    }

    private void StartNextWaveCountdown()
    {
        if (CurrentWave >= dominationMaxWaves)
        {
            CompleteObjective();
            return;
        }

        CurrentDominationPhase = DominationPhase.WaitingForWave;
        NextWaveCountdown = wavePreparationTime;

        Debug.Log(
            "Next Domination wave in " + wavePreparationTime + " seconds."
        );
    }

    private void SpawnDominationWave()
    {
        if (!HasStateAuthority ||
            !IsActive ||
            CurrentDominationPhase != DominationPhase.WaitingForWave)
            return;

        CurrentWave++;

        CurrentDominationPhase = DominationPhase.WaveActive;

        if (enemySpawner != null)
        {
            DominationEnemiesRemaining =
                enemySpawner.SpawnDominationBatch(
                    dominationEnemiesPerWave,
                    this,
                    CurrentWave
                );
        }
        else
        {
            DominationEnemiesRemaining = 0;
        }

        Debug.Log(
            "Domination Wave " + CurrentWave +
            " started. Enemies: " + DominationEnemiesRemaining
        );

        // If none spawned, move on rather than getting stuck.
        if (DominationEnemiesRemaining <= 0)
            FinishDominationWave();
    }

    // Called when a Domination wave enemy is defeated.
    public void DominationWaveEnemyKilled(int waveNumber)
    {
        if (!HasStateAuthority ||
            !IsActive ||
            CurrentDominationPhase != DominationPhase.WaveActive)
            return;

        // Ignore enemies belonging to an earlier wave.
        if (waveNumber != CurrentWave)
            return;

        DominationEnemiesRemaining =
            Mathf.Max(0, DominationEnemiesRemaining - 1);

        Debug.Log(
            "Wave " + CurrentWave +
            " enemies remaining: " + DominationEnemiesRemaining
        );

        if (DominationEnemiesRemaining <= 0)
            FinishDominationWave();
    }

    private void FinishDominationWave()
    {
        Debug.Log("Domination Wave " + CurrentWave + " cleared!");

        if (CurrentWave >= dominationMaxWaves)
        {
            CompleteObjective();
        }
        else
        {
            StartNextWaveCountdown();
        }
    }

    public void EnemyKilled()
    {
        if (!HasStateAuthority || !IsActive || IsCompleted || IsFailed)
            return;

        if (SelectedObjective != ObjectiveType.Extermination)
            return;

        EnemiesKilled++;

        Debug.Log("Enemies killed: " + EnemiesKilled);

        if (EnemiesKilled >= enemyCount)
            CompleteObjective();
    }

    public void TakeCampgroundDamage(int damage)
    {
        if (!HasStateAuthority ||
            !IsActive ||
            IsCompleted ||
            IsFailed)
            return;

        if (SelectedObjective != ObjectiveType.Domination ||
            CurrentDominationPhase != DominationPhase.WaveActive)
            return;

        CampgroundHealth = Mathf.Max(0, CampgroundHealth - damage);

        Debug.Log("Campground HP: " + CampgroundHealth);

        if (CampgroundHealth <= 0)
            FailObjective();
    }

    private void CompleteObjective()
    {
        IsCompleted = true;
        IsActive = false;

        CurrentDominationPhase = DominationPhase.Completed;

        Debug.Log("Campground objective completed!");
    }

    private void FailObjective()
    {
        IsFailed = true;
        IsActive = false;

        CurrentDominationPhase = DominationPhase.Failed;

        Debug.Log("Campground objective failed!");
    }
}
