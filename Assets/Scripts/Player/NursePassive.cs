
using Fusion;
using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(PlayerHealth))]
[RequireComponent(typeof(Movement))]
public class NursePassive : NetworkBehaviour
{
    [Header("Tether Detection")]
    [SerializeField] private float detectionRadius = 5f;
    [SerializeField] private float activationTime = 2f;
    [SerializeField] private float tetherBreakDistance = 7f;

    [Header("Tether Healing")]
    [SerializeField] private float baseHealingRate = 3f;

    [Header("Healing Bonus")]
    [SerializeField] private float bonusDuration = 2f;

    [Header("Tether Visual")]
    [SerializeField] private LineRenderer tetherLine;

    [Networked]
    private NetworkBool IsTetherActive { get; set; }

    [Networked]
    private NetworkId TetherTargetId { get; set; }

    [Networked]
    private float ActivationProgress { get; set; }

    [Networked]
    private float BonusHealingRate { get; set; }

    [Networked]
    private TickTimer BonusTimer { get; set; }

    private PlayerHealth playerHealth;
    private Movement movement;

    private PlayerHealth tetherTarget;
    private PlayerHealth candidateTarget;

    private float activationElapsed;
    private float healingRemainder;

    private bool manualDetachRequested;

    public override void Spawned()
    {
        playerHealth = GetComponent<PlayerHealth>();
        movement = GetComponent<Movement>();

        if (tetherLine != null)
        {
            tetherLine.enabled = false;
            tetherLine.positionCount = 2;
        }

        if (HasStateAuthority)
        {
            IsTetherActive = false;
            TetherTargetId = default;
            ActivationProgress = 0f;
            BonusHealingRate = 0f;
        }

        playerHealth.OnHealed += HandleHealingReceived;
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (playerHealth != null)
            playerHealth.OnHealed -= HandleHealingReceived;
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority)
            return;

        if (movement.SelectedClass != PlayerClass.Nurse ||
            playerHealth.IsDowned ||
            Runner == null ||
            !Runner.IsRunning)
        {
            ClearTether();
            return;
        }

        UpdateHealingBonus();

        if (IsTetherActive)
        {
            UpdateActiveTether();
        }
        else
        {
            UpdateTargetAcquisition();
        }
    }

    private void UpdateTargetAcquisition()
    {
        PlayerHealth bestTarget = FindLowestHealthTeammate();

        if (bestTarget == null)
        {
            candidateTarget = null;
            activationElapsed = 0f;
            ActivationProgress = 0f;
            return;
        }

        if (candidateTarget != bestTarget)
        {
            candidateTarget = bestTarget;
            activationElapsed = 0f;
        }

        activationElapsed += Runner.DeltaTime;

        ActivationProgress = Mathf.Clamp01(
            activationElapsed / activationTime
        );

        if (activationElapsed >= activationTime)
        {
            ActivateTether(bestTarget);
        }
    }

    private PlayerHealth FindLowestHealthTeammate()
    {
        PlayerHealth[] players =
            FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None);

        List<PlayerHealth> validTargets = new List<PlayerHealth>();

        int lowestHealth = int.MaxValue;

        foreach (PlayerHealth candidate in players)
        {
            if (!IsValidTarget(candidate))
                continue;

            float distance = GetWrappedDistance(
                transform.position,
                candidate.transform.position
            );

            if (distance > detectionRadius)
                continue;

            int health = candidate.CurrentHealth;

            if (health >= candidate.MaxHealth)
                continue;

            if (health < lowestHealth)
            {
                lowestHealth = health;
                validTargets.Clear();
                validTargets.Add(candidate);
            }
            else if (health == lowestHealth)
            {
                validTargets.Add(candidate);
            }
        }

        if (validTargets.Count == 0)
            return null;

        // Keep the current candidate if they're still tied for lowest HP.
        if (candidateTarget != null &&
            validTargets.Contains(candidateTarget))
        {
            return candidateTarget;
        }

        // Otherwise, randomly select from the tied lowest-health players.
        return validTargets[
            Random.Range(0, validTargets.Count)
        ];
    }

    private bool IsValidTarget(PlayerHealth candidate)
    {
        if (candidate == null ||
            candidate == playerHealth ||
            candidate.Object == null ||
            !candidate.Object.IsValid ||
            !candidate.HasStateAuthority)
            return false;

        if (candidate.IsDowned)
            return false;

        Movement candidateMovement =
            candidate.GetComponent<Movement>();

        if (candidateMovement == null ||
            candidateMovement.SelectedClass == PlayerClass.None)
            return false;

        return true;
    }

    private void ActivateTether(PlayerHealth target)
    {
        if (target == null)
            return;

        tetherTarget = target;
        TetherTargetId = target.Object.Id;

        IsTetherActive = true;

        candidateTarget = null;
        activationElapsed = 0f;
        ActivationProgress = 1f;

        Debug.Log(
            "Nurse tether activated on " + target.name
        );
    }

    private void UpdateActiveTether()
    {
        if (tetherTarget == null ||
            !tetherTarget.Object.IsValid ||
            tetherTarget.IsDowned)
        {
            BreakTether();
            return;
        }

        float distance = GetWrappedDistance(
            transform.position,
            tetherTarget.transform.position
        );

        if (distance > tetherBreakDistance)
        {
            BreakTether();
            return;
        }

        if (tetherTarget.CurrentHealth >= tetherTarget.MaxHealth)
        {
            BreakTether();
            return;
        }

        float healingRate =
            baseHealingRate + BonusHealingRate;

        float healingThisTick =
            healingRate * Runner.DeltaTime;

        tetherTarget.HealFraction(
            healingThisTick,
            false
        );
    }

    private void HandleHealingReceived(float incomingHealing)
    {
        if (!HasStateAuthority ||
            !IsTetherActive ||
            incomingHealing <= 0)
            return;

        BonusHealingRate += incomingHealing;

        BonusTimer = TickTimer.CreateFromSeconds(
            Runner,
            bonusDuration
        );

        Debug.Log(
            "Nurse received incoming healing: " +
            incomingHealing +
            ". Tether bonus rate: " +
            BonusHealingRate
        );
    }

    private void UpdateHealingBonus()
    {
        if (BonusHealingRate <= 0f)
            return;

        if (BonusTimer.Expired(Runner))
        {
            BonusHealingRate = 0f;

            Debug.Log("Nurse tether healing bonus expired.");
        }
    }

    // Called by the local player's UI or ability input.
    public void RequestManualDetach()
    {
        if (Object == null ||
            !Object.IsValid ||
            !Object.HasInputAuthority)
            return;

        if (Object.HasStateAuthority)
        {
            BreakTether();
        }
        else
        {
            RPC_RequestManualDetach();
        }
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RPC_RequestManualDetach()
    {
        if (IsTetherActive)
            BreakTether();
    }

    private void BreakTether()
    {
        bool wasConnected = IsTetherActive;

        IsTetherActive = false;
        TetherTargetId = default;

        tetherTarget = null;
        candidateTarget = null;

        activationElapsed = 0f;
        ActivationProgress = 0f;

        // Only log when an actual tether was disconnected.
        if (wasConnected)
        {
            Debug.Log("Nurse tether disconnected.");
        }
    }

    private void ClearTether()
    {
        BreakTether();

        BonusHealingRate = 0f;
        BonusTimer = TickTimer.None;
    }

    private float GetWrappedDistance(Vector2 first, Vector2 second)
    {
        Vector2 difference = second - first;

        MapWrapManager map = MapWrapManager.Instance;

        if (map != null)
        {
            float width = map.Right - map.Left;
            float height = map.Top - map.Bottom;

            if (width > 0f)
                difference.x = Mathf.DeltaAngle(
                    0f,
                    difference.x / width * 360f
                ) / 360f * width;

            if (height > 0f)
                difference.y = Mathf.DeltaAngle(
                    0f,
                    difference.y / height * 360f
                ) / 360f * height;
        }

        return difference.magnitude;
    }

    public override void Render()
    {
        if (tetherLine == null)
            return;

        if (!IsTetherActive)
        {
            tetherLine.enabled = false;
            return;
        }

        PlayerHealth target = FindTargetByNetworkId(TetherTargetId);

        if (target == null)
        {
            tetherLine.enabled = false;
            return;
        }

        tetherLine.enabled = true;

        Vector3 start = transform.position;
        Vector3 end = target.transform.position;

        tetherLine.SetPosition(0, start);
        tetherLine.SetPosition(1, end);
    }

    private PlayerHealth FindTargetByNetworkId(NetworkId targetId)
    {
        if (targetId == default)
            return null;

        PlayerHealth[] players =
            FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None);

        foreach (PlayerHealth player in players)
        {
            if (player.Object != null &&
                player.Object.Id == targetId)
                return player;
        }

        return null;
    }
}
