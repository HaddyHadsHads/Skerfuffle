
using Fusion;
using UnityEngine;
using System.Collections.Generic;

public class Sentry : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private Transform turretHead;
    [SerializeField] private Transform barrel;

    [Header("Targeting")]
    [SerializeField] private float detectionRange = 12f;
    [SerializeField] private float rotationSpeed = 180f;

    [Header("Firing")]
    [SerializeField] private float damagePerShot = 5f;
    [SerializeField] private int shotsPerBurst = 5;
    [SerializeField] private float timeBetweenShots = 1.5f;
    [SerializeField] private float reloadDuration = 2f;
    [SerializeField] private float hitscanRange = 20f;

    [Header("Beam Visual")]
    [SerializeField] private float beamDuration = 0.15f;
    [SerializeField] private float beamWidth = 0.08f;

    [Networked]
    private float AimAngle { get; set; }

    [Networked]
    private int ShotsRemaining { get; set; }

    [Networked]
    private TickTimer NextShotTimer { get; set; }

    [Networked]
    private TickTimer ReloadTimer { get; set; }

    private LineRenderer beamLine;
    private GameObject beamObject;
    private Material beamMaterial;
    private float beamTimer;
    private bool isSpawned;

    public override void Spawned()
    {
        isSpawned = true;

        CreateBeamRenderer();

        if (HasStateAuthority)
        {
            ShotsRemaining = Mathf.Max(1, shotsPerBurst);
            NextShotTimer = TickTimer.None;
            ReloadTimer = TickTimer.None;

            if (turretHead != null)
                AimAngle = turretHead.eulerAngles.z;
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority)
            return;

        DummyEnemy target = FindClosestEnemy();

        if (target == null)
            return;

        // Aim at the target.
        Vector2 direction =
            (Vector2)target.transform.position -
            (Vector2)turretHead.position;

        if (direction.sqrMagnitude <= 0.001f)
            return;

        float desiredAngle =
            Mathf.Atan2(direction.y, direction.x) *
            Mathf.Rad2Deg;

        AimAngle = Mathf.MoveTowardsAngle(
            AimAngle,
            desiredAngle,
            rotationSpeed * Runner.DeltaTime
        );

        // Wait for the current reload.
        if (ReloadTimer.IsRunning)
        {
            if (!ReloadTimer.Expired(Runner))
                return;

            ReloadTimer = TickTimer.None;
            ShotsRemaining = Mathf.Max(1, shotsPerBurst);

            Debug.Log("Sentry reload complete.");
        }

        // Wait between individual shots.
        if (!NextShotTimer.ExpiredOrNotRunning(Runner))
            return;

        // Fire only when sufficiently aimed.
        if (Mathf.Abs(
            Mathf.DeltaAngle(AimAngle, desiredAngle)
        ) > 5f)
            return;

        FireHitscan();

        ShotsRemaining--;

        if (ShotsRemaining <= 0)
        {
            // Entire burst completed.
            ReloadTimer = TickTimer.CreateFromSeconds(
                Runner,
                reloadDuration
            );

            NextShotTimer = TickTimer.None;

            Debug.Log("Sentry reloading.");
        }
        else
        {
            NextShotTimer = TickTimer.CreateFromSeconds(
                Runner,
                timeBetweenShots
            );
        }
    }

    private void Update()
    {
        if (!isSpawned)
            return;

        // Apply replicated aiming direction on every client.
        if (turretHead != null)
        {
            turretHead.rotation = Quaternion.Euler(
                0f,
                0f,
                AimAngle - 90
            );
        }

        UpdateBeamVisual();
    }

    private DummyEnemy FindClosestEnemy()
    {
        DummyEnemy[] enemies =
            FindObjectsByType<DummyEnemy>(
                FindObjectsSortMode.None
            );

        DummyEnemy closestEnemy = null;
        float closestDistance = detectionRange;

        foreach (DummyEnemy enemy in enemies)
        {
            if (enemy == null || enemy.CurrentHealth <= 0)
                continue;

            float distance = Vector2.Distance(
                transform.position,
                enemy.transform.position
            );

            if (distance >= closestDistance)
                continue;

            closestDistance = distance;
            closestEnemy = enemy;
        }

        return closestEnemy;
    }

    private void FireHitscan()
    {
        if (barrel == null)
            return;

        Vector2 origin = barrel.position;
        Vector2 direction = barrel.right.normalized;

        RaycastHit2D[] hits = Physics2D.RaycastAll(
            origin,
            direction,
            hitscanRange - 90
        );

        HashSet<DummyEnemy> damagedEnemies =
            new HashSet<DummyEnemy>();

        foreach (RaycastHit2D hit in hits)
        {
            DummyEnemy enemy =
                hit.collider.GetComponentInParent<DummyEnemy>();

            if (enemy == null || !damagedEnemies.Add(enemy))
                continue;

            if (enemy.CurrentHealth > 0)
            {
                // Sentry damage is not attributed to a player.
                enemy.TakeDamage(
                    PlayerRef.None,
                    damagePerShot
                );

                Debug.Log(
                    "Sentry hit " + enemy.name +
                    " for " + damagePerShot + " damage."
                );
            }
        }

        Vector2 beamEnd =
            origin + direction * hitscanRange;

        RPC_ShowBeam(origin, beamEnd);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_ShowBeam(Vector2 start, Vector2 end)
    {
        if (beamLine == null)
            CreateBeamRenderer();

        if (beamLine == null)
            return;

        beamLine.SetPosition(0, start);
        beamLine.SetPosition(1, end);

        beamLine.startWidth = beamWidth;
        beamLine.endWidth = beamWidth;

        beamTimer = beamDuration;
        beamLine.enabled = true;
    }

    private void CreateBeamRenderer()
    {
        if (beamLine != null)
            return;

        beamObject = new GameObject("SentryBeamVisual");

        beamLine = beamObject.AddComponent<LineRenderer>();

        beamLine.useWorldSpace = true;
        beamLine.positionCount = 2;
        beamLine.sortingOrder = 100;

        Shader shader = Shader.Find("Sprites/Default");

        if (shader == null)
        {
            shader = Shader.Find(
                "Universal Render Pipeline/2D/Sprite-Unlit-Default"
            );
        }

        if (shader == null)
        {
            shader = Shader.Find("Unlit/Color");
        }

        if (shader == null)
        {
            Debug.LogError("Sentry beam shader not found.");
            return;
        }

        beamMaterial = new Material(shader);
        beamLine.material = beamMaterial;

        beamLine.startColor = Color.white;
        beamLine.endColor = Color.white;

        beamLine.enabled = false;
    }

    private void UpdateBeamVisual()
    {
        if (beamLine == null || !beamLine.enabled)
            return;

        beamTimer -= Time.deltaTime;

        float alpha = beamDuration > 0f
            ? Mathf.Clamp01(beamTimer / beamDuration)
            : 0f;

        Color beamColor = new Color(1f, 1f, 1f, alpha);

        beamLine.startColor = beamColor;
        beamLine.endColor = beamColor;

        if (beamTimer <= 0f)
            beamLine.enabled = false;
    }

    private void OnDestroy()
    {
        if (beamObject != null)
            Destroy(beamObject);

        if (beamMaterial != null)
            Destroy(beamMaterial);
    }
}
