
using Fusion;
using UnityEngine;

public class Spawner : SimulationBehaviour
{
    [Header("Spawner Settings")]
    [SerializeField] private NetworkPrefabRef SpawnableEntity;

    private LobbyManager lobbyManager;

    private NetworkRunner ActiveRunner =>
        lobbyManager != null ? lobbyManager.Runner : null;

    private void Awake()
    {
        lobbyManager = FindFirstObjectByType<LobbyManager>();
    }

    public void SpawnBatch(int amount)
    {
        if (amount <= 0)
            return;

        if (lobbyManager == null)
            lobbyManager = FindFirstObjectByType<LobbyManager>();

        if (ActiveRunner == null ||
            !ActiveRunner.IsRunning ||
            !ActiveRunner.IsServer)
            return;

        if (SpawnableEntity == null)
        {
            Debug.LogError("No entity assigned to Spawner.");
            return;
        }

        CampgroundObjective owningObjective =
            GetComponentInParent<CampgroundObjective>();

        for (int i = 0; i < amount; i++)
        {
            ActiveRunner.Spawn(
                SpawnableEntity,
                transform.position,
                Quaternion.identity,
                onBeforeSpawned: (runner, spawnedObject) =>
                {
                    DummyEnemy enemy =
                        spawnedObject.GetComponent<DummyEnemy>();

                    if (enemy != null)
                    {
                        enemy.SetOwningObjective(owningObjective);
                    }
                }
            );
        }

        Debug.Log($"Spawned a batch of {amount} enemies.");
    }
}
