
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

    public override void Spawned()
    {
        if (!Object.HasStateAuthority)
            return;

        IsDiscovered = false;

        // Start the initial undiscovered countdown.
        StartDespawnTimer(undiscoveredDespawnTime);
    }

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority)
            return;

        if (DespawnTimer.Expired(Runner))
        {
            Runner.Despawn(Object);
        }
    }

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

    private void UpdateVisibility(PlayerRef player, bool isVisible)
    {
        if (!Object.HasStateAuthority)
            return;

        if (isVisible)
        {
            playersViewing.Add(player);

            // Discovery is permanent for this object's lifetime.
            IsDiscovered = true;

            // At least one player can see it.
            DespawnTimer = TickTimer.None;
        }
        else
        {
            playersViewing.Remove(player);

            // Only start the timer when nobody can see it.
            if (playersViewing.Count == 0)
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
        DespawnTimer = TickTimer.CreateFromSeconds(Runner, duration);
    }
}
