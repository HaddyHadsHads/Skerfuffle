
using Fusion;
using System.Collections.Generic;
using UnityEngine;

public class WorldObject : NetworkBehaviour
{
    [Header("Despawn Settings")]
    [SerializeField] private float undiscoveredDespawnTime = 10f;
    [SerializeField] private float discoveredDespawnTime = 20f;

    [Networked]
    public bool IsDiscovered { get; private set; }

    [Networked]
    private TickTimer DespawnTimer { get; set; }

    // Players whose cameras currently see this object.
    private readonly HashSet<PlayerRef> playersViewing =
        new HashSet<PlayerRef>();

    // Enemies belonging to this WorldObject.
    // Only the State Authority needs to track this collection.
    private readonly HashSet<NetworkObject> linkedEnemies =
        new HashSet<NetworkObject>();

    public int LinkedEnemyCount => linkedEnemies.Count;

    public override void Spawned()
    {
        if (!Object.HasStateAuthority)
            return;

        IsDiscovered = false;

        StartDespawnTimer(undiscoveredDespawnTime);
    }

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority)
            return;

        // Do not despawn while any linked enemies remain.
        if (linkedEnemies.Count > 0)
            return;

        if (DespawnTimer.Expired(Runner))
        {
            Runner.Despawn(Object);
        }
    }

    // ENEMY REGISTRATION

    public void RegisterLinkedEnemy(NetworkObject enemy)
    {
        if (!Object.HasStateAuthority || enemy == null)
            return;

        if (linkedEnemies.Add(enemy))
        {
            // Keep this campground alive while the enemy exists.
            DespawnTimer = TickTimer.None;

            Debug.Log(
                name + " registered enemy. Linked enemies: " +
                linkedEnemies.Count
            );
        }
    }

    public void UnregisterLinkedEnemy(NetworkObject enemy)
    {
        if (!Object.HasStateAuthority || enemy == null)
            return;

        if (linkedEnemies.Remove(enemy))
        {
            Debug.Log(
                name + " unregistered enemy. Linked enemies: " +
                linkedEnemies.Count
            );

            // If no enemies or viewers remain, resume despawning.
            if (linkedEnemies.Count == 0 &&
                playersViewing.Count == 0)
            {
                StartDespawnTimer(
                    IsDiscovered
                        ? discoveredDespawnTime
                        : undiscoveredDespawnTime
                );
            }
        }
    }

    // CAMERA VISIBILITY

    public void ReportCameraVisibility(bool isVisible)
    {
        if (Object == null)
            return;

        if (Object.HasStateAuthority)
        {
            UpdateVisibility(Runner.LocalPlayer, isVisible);
        }
        else
        {
            RPC_ReportCameraVisibility(isVisible);
        }
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_ReportCameraVisibility(
        bool isVisible,
        RpcInfo info = default)
    {
        UpdateVisibility(info.Source, isVisible);
    }

    private void UpdateVisibility(
        PlayerRef player,
        bool isVisible)
    {
        if (!Object.HasStateAuthority)
            return;

        if (isVisible)
        {
            playersViewing.Add(player);

            IsDiscovered = true;

            // Visible objects do not despawn.
            DespawnTimer = TickTimer.None;
        }
        else
        {
            playersViewing.Remove(player);

            if (playersViewing.Count == 0 &&
                linkedEnemies.Count == 0)
            {
                float despawnTime = IsDiscovered
                    ? discoveredDespawnTime
                    : undiscoveredDespawnTime;

                StartDespawnTimer(despawnTime);
            }
        }
    }

    private void StartDespawnTimer(float duration)
    {
        DespawnTimer =
            TickTimer.CreateFromSeconds(Runner, duration);
    }
}
