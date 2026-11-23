
using Fusion;
using System.Collections.Generic;
using UnityEngine;

public class PlayerSpawner : SimulationBehaviour, IPlayerJoined, IPlayerLeft
{
    [Header("Player Settings")]
    [SerializeField] private NetworkObject playerPrefab;

    [Header("Spawn Point Settings")]
    [SerializeField] private string spawnPointsObjectName = "PlayerSpawnPoints";

    [Header("Player Slots")]
    [SerializeField] private int maxPlayerSlots = 4;

    private Transform[] spawnPoints;

    // Tracks which slots are currently occupied.
    private bool[] occupiedSlots;

    // Tracks which slot belongs to each connected player.
    private Dictionary<PlayerRef, int> playerSlots =
        new Dictionary<PlayerRef, int>();

    private void Awake()
    {
        occupiedSlots = new bool[maxPlayerSlots];
    }

    private void FindSpawnPoints()
    {
        GameObject spawnPointsObject = GameObject.Find(spawnPointsObjectName);

        if (spawnPointsObject == null)
        {
            Debug.LogError("Could not find PlayerSpawnPoints in the scene!");
            spawnPoints = null;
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

    private bool SpawnPointsAreInvalid()
    {
        if (spawnPoints == null || spawnPoints.Length == 0)
            return true;

        foreach (Transform point in spawnPoints)
        {
            if (point == null)
                return true;
        }

        return false;
    }

    private int GetAvailableSlot()
    {
        for (int i = 0; i < occupiedSlots.Length; i++)
        {
            if (!occupiedSlots[i])
                return i;
        }

        return -1;
    }

    public void PlayerJoined(PlayerRef player)
    {
        if (!Runner.IsServer)
            return;

        // Refresh spawn points if the old scene references were destroyed.
        if (SpawnPointsAreInvalid())
            FindSpawnPoints();

        if (SpawnPointsAreInvalid())
        {
            Debug.LogError("No valid player spawn points available!");
            return;
        }

        if (playerPrefab == null)
        {
            Debug.LogError("Player prefab has not been assigned!");
            return;
        }

        // Find the first available slot.
        int slotIndex = GetAvailableSlot();

        if (slotIndex == -1)
        {
            Debug.LogWarning("No available player slots!");
            return;
        }

        // Reserve the slot.
        occupiedSlots[slotIndex] = true;

        int slotNumber = slotIndex + 1;

        playerSlots[player] = slotNumber;

        // Use the matching spawn point if available.
        Transform spawnPoint = spawnPoints[slotIndex % spawnPoints.Length];

        NetworkObject spawnedPlayer = Runner.Spawn(
            playerPrefab,
            spawnPoint.position,
            spawnPoint.rotation,
            player
        );

        if (spawnedPlayer == null)
        {
            occupiedSlots[slotIndex] = false;
            playerSlots.Remove(player);

            Debug.LogError("Failed to spawn player character!");
            return;
        }

        // Assign the player's networked slot number.
        PlayerSlot playerSlot = spawnedPlayer.GetComponent<PlayerSlot>();

        if (playerSlot != null)
        {
            playerSlot.SlotNumber = slotNumber;
        }
        else
        {
            Debug.LogError("Player prefab is missing the PlayerSlot component!");
        }

        Runner.SetPlayerObject(player, spawnedPlayer);

        Debug.Log(
            "Spawned " + player +
            " in Player Slot " + slotNumber +
            " at " + spawnPoint.name
        );
    }

    public void PlayerLeft(PlayerRef player)
    {
        if (!Runner.IsServer)
            return;
            
        // Free the player's slot.
        if (playerSlots.TryGetValue(player, out int slotNumber))
        {
            occupiedSlots[slotNumber - 1] = false;
            playerSlots.Remove(player);

            Debug.Log("Freed Player Slot " + slotNumber);
        }

        // For now, we still despawn disconnected characters.
        if (Runner.TryGetPlayerObject(player, out NetworkObject playerObject))
        {
            Runner.Despawn(playerObject);

            Debug.Log("Despawned player character: " + player);
        }
    }
}
