
using Fusion;
using UnityEngine;

public class PlayerSpawner : SimulationBehaviour, IPlayerJoined
{
    [Header("Player Settings")]
    [SerializeField] private NetworkObject playerPrefab;

    [Header("Spawn Settings")]
    [SerializeField] private float spawnSpacing = 1.5f;

    private int spawnCount = 0;

    public void PlayerJoined(PlayerRef player)
    {
        // Only the host is allowed to spawn players.
        if (!Runner.IsServer)
            return;

        // Calculate a position around the center of the hub.
        Vector3 spawnPosition = new Vector3(
            spawnCount * spawnSpacing,
            0f,
            0f
        );

        spawnCount++;

        // Spawn the player across the network.
        NetworkObject spawnedPlayer = Runner.Spawn(
            playerPrefab,
            spawnPosition,
            Quaternion.identity,
            player
        );

        // Associate this player with their spawned character.
        Runner.SetPlayerObject(player, spawnedPlayer);

        Debug.Log("Spawned player: " + player);
    }
}
