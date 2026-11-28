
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

    [Header("Spawner")]
    [SerializeField] private Spawner enemySpawner;

    [Header("Extermination")]
    [SerializeField] private int enemyCount = 6;

    [Networked]
    public ObjectiveType SelectedObjective { get; private set; }

    [Networked]
    public bool IsActive { get; private set; }

    [Networked]
    public bool IsCompleted { get; private set; }

    [Networked]
    public int EnemiesKilled { get; private set; }

    public bool ObjectiveSelected => HasSelectedObjective;
    public int TotalEnemies => enemyCount;
    private bool hasSpawned;

    [Networked]
    private bool HasSelectedObjective { get; set; }
    public bool HasSpawned => hasSpawned;
    private WorldObject worldObject;

    public override void Spawned()
    {
        hasSpawned = true;

        worldObject = GetComponent<WorldObject>();

        if (HasStateAuthority)
        {
            IsActive = false;
            IsCompleted = false;
            EnemiesKilled = 0;
            HasSelectedObjective = false;
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority || HasSelectedObjective)
            return;

        if (worldObject == null || !worldObject.IsDiscovered)
            return;

        SelectRandomObjective();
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
        if (IsActive || IsCompleted)
            return;

        IsActive = true;

        switch (SelectedObjective)
        {
            case ObjectiveType.Extermination:
                StartExtermination();
                break;

            case ObjectiveType.Domination:
                Debug.Log("Domination objective selected.");
                break;

            case ObjectiveType.Assassination:
                Debug.Log("Assassination objective selected.");
                break;
        }
    }

    private void StartExtermination()
    {
        EnemiesKilled = 0;

        enemySpawner.SpawnBatch(enemyCount);

        Debug.Log("Extermination started. Enemies to kill: " + enemyCount);
    }

    public void EnemyKilled()
    {
        if (!HasStateAuthority || !IsActive || IsCompleted)
            return;

        EnemiesKilled++;

        Debug.Log("Enemies killed: " + EnemiesKilled);

        if (EnemiesKilled >= enemyCount)
        {
            CompleteObjective();
        }
    }

    private void CompleteObjective()
    {
        IsCompleted = true;
        IsActive = false;

        Debug.Log("Campground objective completed!");
    }
}
