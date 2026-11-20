
using Fusion;
using UnityEngine;

public class PlayerSpawner : SimulationBehaviour, IPlayerJoined, IPlayerLeft
{
    [Header("Player Settings")]
    [SerializeField] private NetworkObject playerPrefab;

    [Header("Spawn Point Settings")]
    [SerializeField] private string spawnPointsObjectName = "PlayerSpawnPoints";

    private Transform[] spawnPoints;
    private int nextSpawnIndex = 0;

    private void FindSpawnPoints()
    {
        GameObject spawnPointsObject = GameObject.Find(spawnPointsObjectName);

        if (spawnPointsObject == null)
        {
            Debug.LogError("Could not find PlayerSpawnPoints in the scene!");
            return;
        }

        int childCount = spawnPointsObject.transform.childCount;
        spawnPoints = new Transform[childCount];

        for (int i = 0; i < childCount; i++)
        {
            spawnPoints[i] = spawnPointsObject.transform.GetChild(i);
        }

        Debug.Log("Found " + spawnPoints.Length + " player spawn points.");
    }

    public void PlayerJoined(PlayerRef player)
    {
        if (!Runner.IsServer)
            return;

        if (spawnPoints == null)
            FindSpawnPoints();

        if (spawnPoints == null || spawnPoints.Length == 0)
            return;

        Transform spawnPoint = spawnPoints[nextSpawnIndex % spawnPoints.Length];
        nextSpawnIndex++;

        NetworkObject spawnedPlayer = Runner.Spawn(
            playerPrefab,
            spawnPoint.position,
            spawnPoint.rotation,
            player
        );

        Runner.SetPlayerObject(player, spawnedPlayer);

        Debug.Log("Spawned player " + player + " at " + spawnPoint.name);
    }

    public void PlayerLeft(PlayerRef player)
    {
        if (!Runner.IsServer)
            return;

        if (Runner.TryGetPlayerObject(player, out NetworkObject playerObject))
        {
            Runner.Despawn(playerObject);

            Debug.Log("Despawned player character: " + player);
        }
    }
}
