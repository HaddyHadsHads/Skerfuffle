using System.Collections.Generic;
using Fusion;
using UnityEngine;

public class Spawner : SimulationBehaviour
{
    [Header("Spawner Settings")]
    [SerializeField] private NetworkPrefabRef SpawnableEntity;
    [SerializeField] private float spawnRadius = 2f;

    [Header("Domination Spawning")]
    [SerializeField] private float spawnOutsideCameraDistance = 2f;
    [SerializeField] private int maxSpawnAttempts = 30;

    private LobbyManager lobbyManager;

    private NetworkRunner ActiveRunner =>
        lobbyManager != null ? lobbyManager.Runner : null;

    private void Awake()
    {
        lobbyManager = FindFirstObjectByType<LobbyManager>();
    }

    // EXTERMINATION

    public void SpawnBatch(int amount)
    {
        if (amount <= 0 || !CanSpawn())
            return;

        CampgroundObjective owningObjective =
            GetComponentInParent<CampgroundObjective>();

        for (int i = 0; i < amount; i++)
        {
            Vector2 randomOffset =
                Random.insideUnitCircle * spawnRadius;

            Vector3 spawnPosition =
                transform.position + (Vector3)randomOffset;

            ActiveRunner.Spawn(
                SpawnableEntity,
                spawnPosition,
                Quaternion.identity,
                onBeforeSpawned: (runner, spawnedObject) =>
                {
                    DummyEnemy enemy =
                        spawnedObject.GetComponent<DummyEnemy>();

                    if (enemy != null)
                        enemy.SetOwningObjective(owningObjective);
                }
            );
        }

        Debug.Log($"Spawned a batch of {amount} enemies.");
    }

    // DOMINATION: INITIAL GUARDS

    public int SpawnInitialDominationEnemies(
        int amount,
        CampgroundObjective owningObjective)
    {
        if (amount <= 0 || owningObjective == null || !CanSpawn())
            return 0;

        Collider2D area = owningObjective.CampgroundArea;

        if (area == null)
        {
            Debug.LogError("Campground has no assigned area collider.");
            return 0;
        }

        int spawnedCount = 0;

        for (int i = 0; i < amount; i++)
        {
            if (!TryGetCampgroundSpawnPosition(
                area,
                out Vector3 spawnPosition))
                continue;

            NetworkObject spawnedObject = ActiveRunner.Spawn(
                SpawnableEntity,
                spawnPosition,
                Quaternion.identity,
                onBeforeSpawned: (runner, spawned) =>
                {
                    DummyEnemy enemy =
                        spawned.GetComponent<DummyEnemy>();

                    if (enemy != null)
                    {
                        enemy.SetDominationRole(
                            owningObjective,
                            false,
                            0
                        );
                    }

                    EnemyAI enemyAI =
                        spawned.GetComponent<EnemyAI>();

                    if (enemyAI != null)
                    {
                        enemyAI.ClearCampgroundTarget();
                    }
                }
            );

            if (spawnedObject != null)
                spawnedCount++;
        }

        Debug.Log(
            $"Spawned {spawnedCount}/{amount} initial Domination guards."
        );

        return spawnedCount;
    }

    // DOMINATION: SUBSEQUENT WAVES

    public int SpawnDominationBatch(
        int amount,
        CampgroundObjective owningObjective,
        int waveNumber)
    {
        if (amount <= 0 || owningObjective == null || !CanSpawn())
            return 0;

        int spawnedCount = 0;

        for (int i = 0; i < amount; i++)
        {
            if (!TryFindDominationSpawnPosition(
                owningObjective,
                out Vector3 spawnPosition))
                continue;

            NetworkObject spawnedObject = ActiveRunner.Spawn(
                SpawnableEntity,
                spawnPosition,
                Quaternion.identity,
                onBeforeSpawned: (runner, spawned) =>
                {
                    DummyEnemy enemy =
                        spawned.GetComponent<DummyEnemy>();

                    if (enemy != null)
                    {
                        enemy.SetDominationRole(
                            owningObjective,
                            true,
                            waveNumber
                        );
                    }

                    EnemyAI enemyAI =
                        spawned.GetComponent<EnemyAI>();

                    if (enemyAI != null)
                    {
                        enemyAI.SetCampgroundTarget(
                            owningObjective.transform,
                            true
                        );
                    }
                }
            );

            if (spawnedObject != null)
                spawnedCount++;
        }

        Debug.Log(
            $"Domination Wave {waveNumber}: spawned {spawnedCount}/{amount} enemies."
        );

        return spawnedCount;
    }

    // ASSASSINATION: MINIBOSS

    public bool SpawnAssassinationBoss(
        NetworkPrefabRef bossPrefab,
        CampgroundObjective owningObjective)
    {
        if (owningObjective == null || !CanSpawnRunner())
            return false;

        if (bossPrefab == null)
        {
            Debug.LogError("No Assassination boss prefab assigned.");
            return false;
        }

        NetworkObject spawnedBoss = ActiveRunner.Spawn(
            bossPrefab,
            owningObjective.transform.position,
            Quaternion.identity,
            onBeforeSpawned: (runner, spawned) =>
            {
                DummyEnemy enemy =
                    spawned.GetComponent<DummyEnemy>();

                if (enemy != null)
                {
                    enemy.SetAssassinationBoss(owningObjective);
                }
                else
                {
                    Debug.LogError(
                        "Assassination boss prefab has no DummyEnemy component."
                    );
                }
            }
        );

        if (spawnedBoss == null)
            return false;

        Debug.Log("Assassination boss spawned at campground.");

        return true;
    }

    // ASSASSINATION: INITIAL ENEMIES

    public int SpawnAssassinationInitialEnemies(
        int amount,
        CampgroundObjective owningObjective)
    {
        if (amount <= 0 || owningObjective == null || !CanSpawn())
            return 0;

        Collider2D area = owningObjective.CampgroundArea;

        if (area == null)
        {
            Debug.LogError("Campground has no assigned area collider.");
            return 0;
        }

        int spawnedCount = 0;

        for (int i = 0; i < amount; i++)
        {
            if (!TryGetCampgroundSpawnPosition(
                area,
                out Vector3 spawnPosition))
                continue;

            NetworkObject spawnedObject = ActiveRunner.Spawn(
                SpawnableEntity,
                spawnPosition,
                Quaternion.identity,
                onBeforeSpawned: (runner, spawned) =>
                {
                    DummyEnemy enemy =
                        spawned.GetComponent<DummyEnemy>();

                    if (enemy != null)
                        enemy.SetAssassinationEnemy(owningObjective);

                    EnemyAI enemyAI =
                        spawned.GetComponent<EnemyAI>();

                    if (enemyAI != null)
                    {
                        enemyAI.ClearCampgroundTarget();
                    }
                }
            );

            if (spawnedObject != null)
                spawnedCount++;
        }

        Debug.Log(
            $"Spawned {spawnedCount}/{amount} initial Assassination enemies."
        );

        return spawnedCount;
    }

    // ASSASSINATION: REINFORCEMENTS

    public int SpawnAssassinationReinforcements(
        int amount,
        CampgroundObjective owningObjective)
    {
        if (amount <= 0 || owningObjective == null || !CanSpawn())
            return 0;

        int spawnedCount = 0;

        for (int i = 0; i < amount; i++)
        {
            if (!TryFindDominationSpawnPosition(
                owningObjective,
                out Vector3 spawnPosition))
                continue;

            NetworkObject spawnedObject = ActiveRunner.Spawn(
                SpawnableEntity,
                spawnPosition,
                Quaternion.identity,
                onBeforeSpawned: (runner, spawned) =>
                {
                    DummyEnemy enemy =
                        spawned.GetComponent<DummyEnemy>();

                    if (enemy != null)
                        enemy.SetAssassinationEnemy(owningObjective);

                    EnemyAI enemyAI =
                        spawned.GetComponent<EnemyAI>();

                    if (enemyAI != null)
                    {
                        enemyAI.SetCampgroundTarget(
                            owningObjective.transform,
                            true,
                            false
                        );
                    }
                }
            );

            if (spawnedObject != null)
                spawnedCount++;
        }

        Debug.Log(
            $"Spawned {spawnedCount}/{amount} Assassination reinforcements."
        );

        return spawnedCount;
    }

    // SPAWNING VALIDATION

    private bool CanSpawnRunner()
    {
        if (lobbyManager == null)
            lobbyManager = FindFirstObjectByType<LobbyManager>();

        return ActiveRunner != null &&
               ActiveRunner.IsRunning &&
               ActiveRunner.IsServer;
    }

    private bool CanSpawn()
    {
        if (!CanSpawnRunner())
            return false;

        if (SpawnableEntity == null)
        {
            Debug.LogError("No entity assigned to Spawner.");
            return false;
        }

        return true;
    }

    // CAMPGROUND SPAWNING

    private bool TryGetCampgroundSpawnPosition(
        Collider2D area,
        out Vector3 spawnPosition)
    {
        Bounds bounds = area.bounds;

        for (int attempt = 0; attempt < maxSpawnAttempts; attempt++)
        {
            Vector2 candidate = new Vector2(
                Random.Range(bounds.min.x, bounds.max.x),
                Random.Range(bounds.min.y, bounds.max.y)
            );

            if (!area.OverlapPoint(candidate))
                continue;

            spawnPosition = new Vector3(
                candidate.x,
                candidate.y,
                transform.position.z
            );

            return true;
        }

        spawnPosition = Vector3.zero;
        return false;
    }

    // OFFSCREEN SPAWNING

    private bool TryFindDominationSpawnPosition(
        CampgroundObjective owningObjective,
        out Vector3 spawnPosition)
    {
        spawnPosition = Vector3.zero;

        Movement[] players =
            FindObjectsByType<Movement>(FindObjectsSortMode.None);

        List<Camera> allCameras = new List<Camera>();
        List<Camera> participantCameras = new List<Camera>();

        foreach (Movement player in players)
        {
            if (player == null ||
                player.Object == null ||
                !player.Object.IsValid)
                continue;

            Camera playerCamera =
                player.GetComponentInChildren<Camera>(true);

            if (playerCamera == null)
                continue;

            if (!allCameras.Contains(playerCamera))
                allCameras.Add(playerCamera);

            if (owningObjective.IsParticipant(
                player.Object.InputAuthority))
            {
                if (!participantCameras.Contains(playerCamera))
                    participantCameras.Add(playerCamera);
            }
        }

        if (participantCameras.Count == 0)
            return false;

        for (int attempt = 0; attempt < maxSpawnAttempts; attempt++)
        {
            Camera sourceCamera = participantCameras[
                Random.Range(0, participantCameras.Count)
            ];

            if (!TryGetPointOutsideCamera(
                sourceCamera,
                out Vector3 candidate))
                continue;

            if (!IsInsideMap(candidate))
                continue;

            bool visibleToPlayer = false;

            foreach (Camera playerCamera in allCameras)
            {
                if (IsInsideCamera(playerCamera, candidate))
                {
                    visibleToPlayer = true;
                    break;
                }
            }

            if (visibleToPlayer)
                continue;

            spawnPosition = candidate;
            return true;
        }

        return false;
    }

    private bool TryGetPointOutsideCamera(
        Camera camera,
        out Vector3 position)
    {
        position = Vector3.zero;

        if (camera == null || !camera.orthographic)
            return false;

        float cameraWidth =
            camera.orthographicSize * 2f * camera.aspect;

        float cameraHeight =
            camera.orthographicSize * 2f;

        if (cameraWidth <= 0f || cameraHeight <= 0f)
            return false;

        float offsetX =
            spawnOutsideCameraDistance / cameraWidth;

        float offsetY =
            spawnOutsideCameraDistance / cameraHeight;

        float viewportX;
        float viewportY;

        int edge = Random.Range(0, 4);

        switch (edge)
        {
            case 0:
                viewportX = -offsetX;
                viewportY = Random.Range(0f, 1f);
                break;

            case 1:
                viewportX = 1f + offsetX;
                viewportY = Random.Range(0f, 1f);
                break;

            case 2:
                viewportX = Random.Range(0f, 1f);
                viewportY = -offsetY;
                break;

            default:
                viewportX = Random.Range(0f, 1f);
                viewportY = 1f + offsetY;
                break;
        }

        float forwardZ = camera.transform.forward.z;

        if (Mathf.Abs(forwardZ) < 0.001f)
            return false;

        float depth =
            (0f - camera.transform.position.z) / forwardZ;

        if (depth <= 0f)
            return false;

        Vector3 worldPosition =
            camera.ViewportToWorldPoint(
                new Vector3(viewportX, viewportY, depth)
            );

        position = new Vector3(
            worldPosition.x,
            worldPosition.y,
            0f
        );

        return true;
    }

    private bool IsInsideCamera(
        Camera camera,
        Vector3 position)
    {
        if (camera == null)
            return false;

        Vector3 viewportPosition =
            camera.WorldToViewportPoint(position);

        return viewportPosition.z > 0f &&
               viewportPosition.x >= 0f &&
               viewportPosition.x <= 1f &&
               viewportPosition.y >= 0f &&
               viewportPosition.y <= 1f;
    }

    private bool IsInsideMap(Vector2 position)
    {
        MapWrapManager map = MapWrapManager.Instance;

        if (map == null)
            return true;

        return position.x >= map.Left &&
               position.x <= map.Right &&
               position.y >= map.Bottom &&
               position.y <= map.Top;
    }
}
