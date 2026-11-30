
using Fusion;
using System.Collections.Generic;
using UnityEngine;

public enum MinionPassiveType
{
    DamageUp,
    AttackSpeedUp,
    Tenacity,
    SpeedUp,
    Artillery,
    Multitasking,
    Rallying,
    Motivating,
    Fortifying
}

public class MinionManager : NetworkBehaviour
{
    [Header("Team Passive Stacks")]
    [Networked] public int DamageUpStacks { get; private set; }
    [Networked] public int AttackSpeedUpStacks { get; private set; }
    [Networked] public int TenacityStacks { get; private set; }
    [Networked] public int SpeedUpStacks { get; private set; }
    [Networked] public int ArtilleryStacks { get; private set; }
    [Networked] public int MultitaskingStacks { get; private set; }
    [Networked] public int RallyingStacks { get; private set; }
    [Networked] public int MotivatingStacks { get; private set; }
    [Networked] public int FortifyingStacks { get; private set; }

    [Header("Minion Settings")]
    [SerializeField] private NetworkPrefabRef minionPrefab;
    [SerializeField] private int maxActiveMinions = 5;
    [SerializeField] private float replacementDelay = 1f;
    [SerializeField] private float spawnRadius = 1.5f;

    [Header("Initial Stock")]
    [SerializeField] private int startingMinionStock = 0;

    [Networked]
    public int MinionStock { get; private set; }

    private readonly List<NetworkObject> activeMinions =
        new List<NetworkObject>();

    private Movement leader;

    private TickTimer replacementTimer;
    private bool replacementPending;

    public int ActiveMinionCount => activeMinions.Count;

    public void AddPassive(MinionPassiveType passive)
    {
        if (!HasStateAuthority)
            return;

        switch (passive)
        {
            case MinionPassiveType.DamageUp:
                DamageUpStacks = Mathf.Min(DamageUpStacks + 1, 25);
                break;

            case MinionPassiveType.AttackSpeedUp:
                AttackSpeedUpStacks = Mathf.Min(AttackSpeedUpStacks + 1, 25);
                break;

            case MinionPassiveType.Tenacity:
                TenacityStacks = Mathf.Min(TenacityStacks + 1, 25);
                break;

            case MinionPassiveType.SpeedUp:
                SpeedUpStacks = Mathf.Min(SpeedUpStacks + 1, 15);
                break;

            case MinionPassiveType.Artillery:
                ArtilleryStacks = 1;
                break;

            case MinionPassiveType.Multitasking:
                MultitaskingStacks = Mathf.Min(MultitaskingStacks + 1, 5);
                break;

            case MinionPassiveType.Rallying:
                RallyingStacks = Mathf.Min(RallyingStacks + 1, 10);
                break;

            case MinionPassiveType.Motivating:
                MotivatingStacks = Mathf.Min(MotivatingStacks + 1, 5);
                break;

            case MinionPassiveType.Fortifying:
                FortifyingStacks = Mathf.Min(FortifyingStacks + 1, 10);
                break;
        }

        Debug.Log("Team passive acquired: " + passive);
    }

    public override void Spawned()
    {
        if (!HasStateAuthority)
            return;

        MinionStock = startingMinionStock;

        UpdateLeader();
        SpawnAvailableMinions();
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority)
            return;

        RemoveInvalidMinions();
        UpdateLeader();

        // Wait before replacing a dead minion.
        if (replacementPending &&
            replacementTimer.Expired(Runner))
        {
            replacementPending = false;
        }

        // Spawn reserve minions if there is room.
        if (!replacementPending &&
            leader != null &&
            activeMinions.Count < maxActiveMinions &&
            activeMinions.Count < MinionStock)
        {
            SpawnAvailableMinions();
        }
    }

    private void UpdateLeader()
    {
        PlayerSlot[] players =
            FindObjectsByType<PlayerSlot>(
                FindObjectsSortMode.None
            );

        PlayerSlot selectedPlayer = null;

        foreach (PlayerSlot player in players)
        {
            if (player.Object == null ||
                !player.Object.IsValid)
                continue;

            if (player.SlotNumber <= 0)
                continue;

            if (selectedPlayer == null ||
                player.SlotNumber < selectedPlayer.SlotNumber)
            {
                selectedPlayer = player;
            }
        }

        Movement newLeader = selectedPlayer != null
            ? selectedPlayer.GetComponent<Movement>()
            : null;

        // Only update minions when the leader changes.
        if (newLeader == leader)
            return;

        leader = newLeader;

        foreach (NetworkObject minion in activeMinions)
        {
            if (minion == null || !minion.IsValid)
                continue;

            MinionAI minionAI =
                minion.GetComponent<MinionAI>();

            if (minionAI != null)
            {
                minionAI.SetLeader(leader);
            }
        }
    }

    private void RemoveInvalidMinions()
    {
        activeMinions.RemoveAll(
            minion => minion == null || !minion.IsValid
        );
    }

    public void RecruitMinions(int amount)
    {
        if (!HasStateAuthority || amount <= 0)
            return;

        MinionStock += amount;

        // Recruitment can immediately fill available slots.
        replacementPending = false;

        SpawnAvailableMinions();

        Debug.Log(
            "Recruited " + amount +
            " minions. Total stock: " + MinionStock
        );
    }

    public void MinionDied(NetworkObject minion)
    {
        if (!HasStateAuthority || minion == null)
            return;

        // Only process minions registered as active.
        if (!activeMinions.Remove(minion))
            return;

        MinionStock = Mathf.Max(0, MinionStock - 1);

        Debug.Log(
            "Minion died. Remaining stock: " + MinionStock +
            " | Active minions: " + activeMinions.Count
        );

        if (minion.IsValid)
        {
            Runner.Despawn(minion);
        }

        // If reserve stock remains, schedule a replacement.
        if (MinionStock > activeMinions.Count &&
            activeMinions.Count < maxActiveMinions)
        {
            replacementPending = true;

            replacementTimer =
                TickTimer.CreateFromSeconds(
                    Runner,
                    replacementDelay
                );
        }
    }

    private void SpawnAvailableMinions()
    {
        if (!HasStateAuthority || leader == null)
            return;

        if (minionPrefab == default)
        {
            Debug.LogError(
                "MinionManager has no Minion Prefab assigned!"
            );
            return;
        }

        while (activeMinions.Count < maxActiveMinions &&
               activeMinions.Count < MinionStock)
        {
            if (!SpawnOneMinion())
                break;
        }
    }

    private bool SpawnOneMinion()
    {
        if (leader == null)
            return false;

        Vector2 offset =
            Random.insideUnitCircle * spawnRadius;

        Vector3 spawnPosition =
            leader.transform.position +
            new Vector3(offset.x, offset.y, 0f);

        NetworkObject spawnedMinion = Runner.Spawn(
            minionPrefab,
            spawnPosition,
            Quaternion.identity
        );

        if (spawnedMinion == null)
        {
            Debug.LogWarning("Failed to spawn a minion!");
            return false;
        }

        MinionAI minionAI =
            spawnedMinion.GetComponent<MinionAI>();

        if (minionAI == null)
        {
            Debug.LogError(
                "Minion prefab is missing MinionAI!"
            );

            Runner.Despawn(spawnedMinion);
            return false;
        }

        minionAI.SetLeader(leader);

        activeMinions.Add(spawnedMinion);

        Debug.Log(
            "Spawned minion. Active: " +
            activeMinions.Count +
            " | Stock: " + MinionStock
        );

        return true;
    }
}
