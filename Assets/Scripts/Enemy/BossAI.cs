
using System.Collections.Generic;
using Fusion;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class BossAI : NetworkBehaviour
{
    private enum BossState
    {
        Scanning,
        Chasing,
        RangedAttack,
        MeleeDashing,
        MeleeAttacking,
        Recovery
    }

    [Header("Detection")]
    [SerializeField] private float aggroRange = 5f;
    [SerializeField] private LayerMask playerLayer;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float dashSpeed = 12f;
    [SerializeField] private float dashArrivalDistance = 0.2f;
    [SerializeField] private float attackOffsetY = 4f;

    [Header("Facing")]
    [SerializeField] private Vector2 facingLeftVisualOffset;
    [SerializeField] private Transform shockwaveRoot;
    [SerializeField] private Transform shootRoot;

    [Header("Attack Timing")]
    [SerializeField] private float initialAttackDelay = 2f;
    [SerializeField] private float recoveryDuration = 2f;

    [Header("Ranged Attack")]
    [SerializeField] private float rangedAttackDuration = 3f;
    [SerializeField] private float rangedProjectileInterval = 0.5f;
    [SerializeField] private NetworkObject projectilePrefab;
    [SerializeField] private Transform rangedProjectileSpawnPoint;
    [SerializeField] private float projectileSpeed = 5f;
    [SerializeField] private float projectileLifetime = 3f;

    [Header("Melee Attack - Radial Spiral")]
    [SerializeField] private Transform spiralProjectileSpawnPoint;
    [SerializeField] private int spiralProjectilesPerVolley = 8;
    [SerializeField] private float spiralProjectileInterval = 0.1f;
    [SerializeField] private float spiralRotationPerVolley = 12f;
    [SerializeField] private float spiralProjectileSpeed = 5f;
    [SerializeField] private float spiralProjectileLifetime = 3f;

    [Networked] private NetworkBool NetworkIsMoving { get; set; }
    [Networked] private NetworkBool NetworkIsAttacking { get; set; }
    [Networked] private NetworkBool NetworkIsDashing { get; set; }
    [Networked] private NetworkBool NetworkFacingLeft { get; set; }

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer bossSpriteRenderer;

    private Transform visualsTransform;
    private Vector3 originalVisualsLocalPosition;

    private Vector3 originalShockwaveLocalPosition;
    private Vector3 originalShockwaveLocalScale;

    private Vector3 originalShootLocalPosition;
    private Vector3 originalShootLocalScale;

    private Transform target;
    private BossState currentState = BossState.Scanning;

    private bool nextAttackIsRanged = true;
    private bool spiralActive;

    private float attackTimer;
    private float recoveryTimer;
    private float rangedDurationTimer;
    private float rangedShotTimer;
    private float spiralShotTimer;
    private float spiralAngle;

    public override void Spawned()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponentInChildren<Animator>();

        if (animator != null)
        {
            visualsTransform = animator.transform;
            originalVisualsLocalPosition = visualsTransform.localPosition;
            bossSpriteRenderer = visualsTransform.GetComponent<SpriteRenderer>();
        }

        if (shockwaveRoot != null)
        {
            originalShockwaveLocalPosition = shockwaveRoot.localPosition;
            originalShockwaveLocalScale = shockwaveRoot.localScale;
        }

        if (shootRoot != null)
        {
            originalShootLocalPosition = shootRoot.localPosition;
            originalShootLocalScale = shootRoot.localScale;
        }

        if (!HasStateAuthority)
            return;

        rb.linearVelocity = Vector2.zero;
        currentState = BossState.Scanning;
        attackTimer = initialAttackDelay;

        NetworkIsMoving = false;
        NetworkIsAttacking = false;
        NetworkIsDashing = false;

        // Original boss artwork faces LEFT.
        NetworkFacingLeft = true;
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority || Object == null)
            return;

        float deltaTime = Runner.DeltaTime;

        UpdateSpiral(deltaTime);

        switch (currentState)
        {
            case BossState.Scanning:
                ScanForPlayers();
                break;
            case BossState.Chasing:
                ChaseTarget(deltaTime);
                break;
            case BossState.RangedAttack:
                PerformRangedAttack(deltaTime);
                break;
            case BossState.MeleeDashing:
                PerformMeleeDash();
                break;
            case BossState.MeleeAttacking:
                StopMovement();
                break;
            case BossState.Recovery:
                PerformRecovery(deltaTime);
                break;
        }

        rb.linearVelocity = DynamicUltimateMovement.Apply(
            Runner,
            rb.position,
            rb.linearVelocity
        );

        if (rb.linearVelocity.sqrMagnitude > 0.01f)
            NetworkIsMoving = true;
    }

    public override void Render()
    {
        bool facingLeft = NetworkFacingLeft;

        if (animator != null)
        {
            animator.SetBool("IsMoving", NetworkIsMoving);
            animator.SetBool("IsAttacking", NetworkIsAttacking);
            animator.SetBool("IsDashing", NetworkIsDashing);
            animator.speed = NetworkIsDashing ? 2f : 1f;
        }

        if (bossSpriteRenderer != null)
            bossSpriteRenderer.flipX = !facingLeft;

        if (visualsTransform != null)
        {
            Vector3 offset = facingLeft
                ? (Vector3)facingLeftVisualOffset
                : Vector3.zero;

            visualsTransform.localPosition =
                originalVisualsLocalPosition + offset;
        }

        // Original orientation is LEFT.
        // Keep the original local position when facing left.
        // Mirror its X position when facing right.
        float direction = facingLeft ? 1f : -1f;

        if (shockwaveRoot != null)
        {
            Vector3 position = originalShockwaveLocalPosition;
            Vector3 scale = originalShockwaveLocalScale;

            position.x = originalShockwaveLocalPosition.x * direction;
            scale.x = originalShockwaveLocalScale.x * direction;

            shockwaveRoot.localPosition = position;
            shockwaveRoot.localScale = scale;
        }

        if (shootRoot != null)
        {
            Vector3 position = originalShootLocalPosition;
            Vector3 scale = originalShootLocalScale;

            position.x = originalShootLocalPosition.x * direction;
            scale.x = originalShootLocalScale.x * direction;

            shootRoot.localPosition = position;
            shootRoot.localScale = scale;
        }
    }

    private void ScanForPlayers()
    {
        StopMovement();
        target = FindClosestPlayer(null);

        if (IsTargetValid())
            currentState = BossState.Chasing;
    }

    private void ChaseTarget(float deltaTime)
    {
        if (!IsTargetValid())
        {
            LoseTarget();
            return;
        }

        MoveTowardsTarget(moveSpeed);
        attackTimer -= deltaTime;

        if (attackTimer <= 0f)
            StartNextAttack();
    }

    private void StartNextAttack()
    {
        if (!IsTargetValid())
            return;

        if (nextAttackIsRanged)
        {
            currentState = BossState.RangedAttack;
            rangedDurationTimer = rangedAttackDuration;
            rangedShotTimer = 0f;
        }
        else
        {
            currentState = BossState.MeleeDashing;
        }
    }

    private void PerformRangedAttack(float deltaTime)
    {
        if (!IsTargetValid())
        {
            LoseTarget();
            return;
        }

        MoveTowardsTarget(moveSpeed);

        rangedDurationTimer -= deltaTime;
        rangedShotTimer -= deltaTime;

        if (rangedShotTimer <= 0f)
        {
            FireAimedProjectile();
            rangedShotTimer = rangedProjectileInterval;
        }

        if (rangedDurationTimer <= 0f)
            BeginRecovery(true);
    }

    private void FireAimedProjectile()
    {
        if (projectilePrefab == null || !IsTargetValid())
            return;

        Vector2 spawnPosition =
            GetProjectileSpawnPosition(rangedProjectileSpawnPoint);

        Vector2 direction =
            ((Vector2)target.position - spawnPosition).normalized;

        if (direction.sqrMagnitude < 0.001f)
            return;

        SpawnProjectile(
            direction,
            projectileSpeed,
            projectileLifetime,
            rangedProjectileSpawnPoint
        );
    }

    private void PerformMeleeDash()
        {
        if (!IsTargetValid())
        {
            LoseTarget();
            return;
        }

        Movement playerMovement = target.GetComponent<Movement>();

        float aimX = playerMovement != null
            ? playerMovement.NetworkAimDirection.x
            : 0f;

        float behindDirection = Mathf.Abs(aimX) > 0.01f
            ? -Mathf.Sign(aimX)
            : -1f;

        Vector2 desiredPosition = new Vector2(
            target.position.x + behindDirection * attackOffsetY,
            target.position.y
        );

        UpdateFacing(target.position.x);

        Vector2 difference = desiredPosition - rb.position;
        float distance = difference.magnitude;

        if (distance <= dashArrivalDistance)
        {
            rb.position = desiredPosition;
            StopMovement();

            currentState = BossState.MeleeAttacking;
            NetworkIsAttacking = true;
            return;
        }

        Vector2 direction = difference.normalized;

        rb.linearVelocity = direction * dashSpeed;

        NetworkIsMoving = true;
        NetworkIsDashing = true;
    }

    public void EndMeleeAttack()
    {
        if (!HasStateAuthority ||
            currentState != BossState.MeleeAttacking)
            return;

        NetworkIsAttacking = false;
        StopSpiral();
        BeginRecovery(false);
    }

    public void StartSpiral()
    {
        if (!HasStateAuthority ||
            currentState != BossState.MeleeAttacking)
            return;

        spiralActive = true;
        spiralShotTimer = 0f;
        spiralAngle = 0f;
    }

    public void StopSpiral()
    {
        if (!HasStateAuthority)
            return;

        spiralActive = false;
    }

    private void UpdateSpiral(float deltaTime)
    {
        if (!spiralActive || projectilePrefab == null)
            return;

        spiralShotTimer -= deltaTime;

        if (spiralShotTimer > 0f)
            return;

        int projectileCount = Mathf.Max(1, spiralProjectilesPerVolley);
        float angleBetweenProjectiles = 360f / projectileCount;

        for (int i = 0; i < projectileCount; i++)
        {
            float angle = spiralAngle + angleBetweenProjectiles * i;
            float radians = angle * Mathf.Deg2Rad;

            Vector2 direction = new Vector2(
                Mathf.Cos(radians),
                Mathf.Sin(radians)
            );

            SpawnProjectile(
                direction,
                spiralProjectileSpeed,
                spiralProjectileLifetime,
                spiralProjectileSpawnPoint
            );
        }

        spiralAngle -= spiralRotationPerVolley;
        spiralShotTimer = spiralProjectileInterval;
    }

    private void BeginRecovery(bool completedRangedAttack)
    {
        StopMovement();
        NetworkIsAttacking = false;
        StopSpiral();

        nextAttackIsRanged = !completedRangedAttack;

        SwitchAggroIfAnotherPlayerIsNearby();

        currentState = BossState.Recovery;
        recoveryTimer = recoveryDuration;
    }

    private void PerformRecovery(float deltaTime)
    {
        StopMovement();
        recoveryTimer -= deltaTime;

        if (recoveryTimer <= 0f)
        {
            if (!IsTargetValid())
            {
                LoseTarget();
                return;
            }

            attackTimer = 0f;
            currentState = BossState.Chasing;
        }
    }

    private void SwitchAggroIfAnotherPlayerIsNearby()
    {
        if (!IsTargetValid())
            return;

        Transform otherPlayer = FindClosestPlayer(target);

        if (otherPlayer != null)
            target = otherPlayer;
    }

    private Transform FindClosestPlayer(Transform excludedTarget)
    {
        Collider2D[] detectedPlayers = Physics2D.OverlapCircleAll(
            transform.position,
            aggroRange,
            playerLayer
        );

        Transform closestPlayer = null;
        float closestDistance = float.MaxValue;

        HashSet<Transform> checkedPlayers = new HashSet<Transform>();

        foreach (Collider2D playerCollider in detectedPlayers)
        {
            if (playerCollider == null ||
                !playerCollider.gameObject.activeInHierarchy)
                continue;

            Transform playerRoot = playerCollider.attachedRigidbody != null
                ? playerCollider.attachedRigidbody.transform
                : playerCollider.transform.root;

            if (playerRoot == excludedTarget ||
                !checkedPlayers.Add(playerRoot))
                continue;

            float distance = (
                (Vector2)playerRoot.position - rb.position
            ).sqrMagnitude;

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestPlayer = playerRoot;
            }
        }

        return closestPlayer;
    }

    private void UpdateFacing(float targetX)
    {
        float difference = targetX - rb.position.x;

        if (difference < -0.01f)
            NetworkFacingLeft = true;
        else if (difference > 0.01f)
            NetworkFacingLeft = false;
    }

    private void MoveTowardsTarget(float speed)
    {
        UpdateFacing(target.position.x);

        Vector2 direction =
            ((Vector2)target.position - rb.position).normalized;

        rb.linearVelocity = direction * speed;

        NetworkIsMoving = true;
        NetworkIsDashing = false;
    }

    private void StopMovement()
    {
        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        NetworkIsMoving = false;
        NetworkIsDashing = false;
    }

    private bool IsTargetValid()
    {
        return target != null &&
               target.gameObject.activeInHierarchy;
    }

    private void LoseTarget()
    {
        target = null;

        StopMovement();
        StopSpiral();

        NetworkIsAttacking = false;

        currentState = BossState.Scanning;
        attackTimer = initialAttackDelay;
        nextAttackIsRanged = true;
    }

    private Vector2 GetProjectileSpawnPosition(Transform spawnPoint)
    {
        return spawnPoint != null
            ? (Vector2)spawnPoint.position
            : rb.position;
    }

    private void SpawnProjectile(
        Vector2 direction,
        float speed,
        float lifetime,
        Transform spawnPoint)
    {
        if (projectilePrefab == null)
            return;

        direction.Normalize();

        if (direction.sqrMagnitude < 0.001f)
            return;

        Vector2 spawnPosition =
            GetProjectileSpawnPosition(spawnPoint);

        Quaternion rotation = Quaternion.FromToRotation(
            Vector3.up,
            direction
        );

        Runner.Spawn(
            projectilePrefab,
            spawnPosition,
            rotation,
            PlayerRef.None,
            (runner, spawnedObject) =>
            {
                EnemyProjectile projectile =
                    spawnedObject.GetComponent<EnemyProjectile>();

                if (projectile != null)
                {
                    projectile.Init(
                        direction,
                        speed,
                        lifetime
                    );
                }
            }
        );
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, aggroRange);
    }
}
