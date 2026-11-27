
using Fusion;
using UnityEngine;

public class WorldObjectSpawner : SimulationBehaviour
{
    [Header("World Object Prefabs")]
    [SerializeField] private NetworkPrefabRef rockPrefab;
    [SerializeField] private NetworkPrefabRef campgroundPrefab;

    [Header("Maximum Amounts")]
    [SerializeField] private int maxRocks = 20;
    [SerializeField] private int maxCampgrounds = 5;

    [Header("Spawn Intervals")]
    [SerializeField] private float rockSpawnInterval = 8f;
    [SerializeField] private float campgroundSpawnInterval = 30f;

    [Header("Spawn Restrictions")]
    [SerializeField] private float minimumPlayerDistance = 8f;
    [SerializeField] private float minimumRockSpacing = 3f;
    [SerializeField] private float minimumCampgroundSpacing = 8f;
    [SerializeField] private float edgeMargin = 2f;

    [Header("Spawn Attempts")]
    [SerializeField] private int maxSpawnAttempts = 30;

    private LobbyManager lobbyManager;
    private NetworkRunner ActiveRunner =>
    lobbyManager != null ? lobbyManager.Runner : null;

    private float nextRockSpawnTime;
    private float nextCampgroundSpawnTime;

    private void Awake()
    {
        lobbyManager = FindObjectOfType<LobbyManager>();
    }

    private bool loggedRunnerMissing;
    private bool loggedNotRunning;
    private bool loggedNotServer;
    private bool loggedLobbyMissing;
    private bool loggedNotPlaying;
    private bool loggedReady;

    private void Update()
    {
        if (lobbyManager == null)
            lobbyManager = FindObjectOfType<LobbyManager>();

        if (lobbyManager == null)
            return;

        if (ActiveRunner == null ||
            !ActiveRunner.IsRunning ||
            !ActiveRunner.IsServer)
            return;

        if (lobbyManager.CurrentState != LobbyGameState.Playing)
            return;

        if (Time.time >= nextRockSpawnTime)
        {
            nextRockSpawnTime = Time.time + rockSpawnInterval;
            TrySpawnRock();
        }

        if (Time.time >= nextCampgroundSpawnTime)
        {
            nextCampgroundSpawnTime = Time.time + campgroundSpawnInterval;
            TrySpawnCampground();
        }
    }

    private void TrySpawnRock()
    {
        if (CountWorldObjects(false) >= maxRocks)
            return;

        if (TryFindSpawnPosition(false, out Vector2 position))
        {
            ActiveRunner.Spawn(
                rockPrefab,
                position,
                Quaternion.identity
            );

            Debug.Log("Rock spawned at: " + position);
        }
    }

    private void TrySpawnCampground()
    {
        if (CountWorldObjects(true) >= maxCampgrounds)
            return;

        if (TryFindSpawnPosition(true, out Vector2 position))
        {
            ActiveRunner.Spawn(
                campgroundPrefab,
                position,
                Quaternion.identity
            );

            Debug.Log("Campground spawned at: " + position);
        }
    }

    private int CountWorldObjects(bool countCampgrounds)
    {
        WorldObject[] objects =
            FindObjectsByType<WorldObject>(FindObjectsSortMode.None);

        int count = 0;

        foreach (WorldObject worldObject in objects)
        {
            if (worldObject == null)
                continue;

            bool isCampground = worldObject is Campground;

            if (isCampground == countCampgrounds)
                count++;
        }

        return count;
    }

    private bool TryFindSpawnPosition(
        bool isCampground,
        out Vector2 spawnPosition)
    {
        spawnPosition = Vector2.zero;

        MapWrapManager map = MapWrapManager.Instance;

        if (map == null)
        {
            Debug.LogWarning("MapWrapManager was not found.");
            return false;
        }

        for (int i = 0; i < maxSpawnAttempts; i++)
        {
            float x = Random.Range(
                map.Left + edgeMargin,
                map.Right - edgeMargin
            );

            float y = Random.Range(
                map.Bottom + edgeMargin,
                map.Top - edgeMargin
            );

            Vector2 candidate = new Vector2(x, y);

            if (!IsPositionValid(candidate, isCampground, map))
                continue;

            spawnPosition = candidate;
            return true;
        }

        Debug.Log("Could not find a valid spawn position.");
        return false;
    }

    private bool IsPositionValid(
        Vector2 candidate,
        bool isCampground,
        MapWrapManager map)
    {
        // Check distance from every player.
        Movement[] players =
            FindObjectsByType<Movement>(FindObjectsSortMode.None);

        foreach (Movement player in players)
        {
            if (player == null)
                continue;

            float distance = GetWrappedDistance(
                candidate,
                player.transform.position,
                map
            );

            if (distance < minimumPlayerDistance)
                return false;
        }

        // Check distance from existing world objects.
        WorldObject[] objects =
            FindObjectsByType<WorldObject>(FindObjectsSortMode.None);

        foreach (WorldObject worldObject in objects)
        {
            if (worldObject == null)
                continue;

            bool existingIsCampground = worldObject is Campground;

            float requiredSpacing =
                (isCampground || existingIsCampground)
                ? minimumCampgroundSpacing
                : minimumRockSpacing;

            float distance = GetWrappedDistance(
                candidate,
                worldObject.transform.position,
                map
            );

            if (distance < requiredSpacing)
                return false;
        }

        return true;
    }

    private float GetWrappedDistance(
        Vector2 a,
        Vector2 b,
        MapWrapManager map)
    {
        float mapWidth = map.Right - map.Left;
        float mapHeight = map.Top - map.Bottom;

        float dx = Mathf.Abs(a.x - b.x) % mapWidth;
        float dy = Mathf.Abs(a.y - b.y) % mapHeight;

        dx = Mathf.Min(dx, mapWidth - dx);
        dy = Mathf.Min(dy, mapHeight - dy);

        return Vector2.Distance(
            Vector2.zero,
            new Vector2(dx, dy)
        );
    }
}
