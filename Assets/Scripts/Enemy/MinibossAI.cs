
using Fusion;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MinibossAI : NetworkBehaviour
{
    private enum BossState
    {
        Scanning,
        Chasing,
        Positioning,
        Firing
    }

    private Vector2 GetForwardDirection() => -transform.up;

    [Header("Detection")]
    [SerializeField] private float detectionRadius = 5f;
    [SerializeField] private float visionAngle = 90f;
    [SerializeField] private LayerMask playerLayer;

    [Header("Rotation")]
    [SerializeField] private float rotationSpeed = 360f;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float minMoveInterval = 3f;
    [SerializeField] private float maxMoveInterval = 6f;
    [SerializeField] private float moveDuration = 1f;

    [Header("Chase")]
    [SerializeField] private float maxChaseDistance = Mathf.Infinity;

    [Header("Overhead Assault")]
    [SerializeField] private float attackCooldown = 8f;
    [SerializeField] private float dashSpeed = 12f;
    [SerializeField] private Vector2 attackOffset = new Vector2(0f, 4f);
    [SerializeField] private float dashArrivalDistance = 0.2f;

    [Header("Projectile Burst")]
    [SerializeField] private NetworkObject projectilePrefab;
    [SerializeField] private Transform projectileSpawnPoint;
    [SerializeField] private int projectileCount = 6;
    [SerializeField] private float projectileInterval = 0.15f;
    [SerializeField] private float projectileSpeed = 5f;
    [SerializeField] private float projectileLifetime = 3f;

    private Rigidbody2D rb;
    private Transform target;

    private BossState currentState = BossState.Scanning;

    private float moveTimer;
    private float moveRemaining;
    private Vector2 moveDirection;

    private float attackCooldownTimer;
    private float shotTimer;

    private int shotsRemaining;

    public override void Spawned()
    {
        rb = GetComponent<Rigidbody2D>();

        if (!HasStateAuthority)
            return;

        moveTimer = Random.Range(minMoveInterval, maxMoveInterval);
        attackCooldownTimer = attackCooldown;

        rb.linearVelocity = Vector2.zero;
    }

    private void FixedUpdate()
    {
        if (Object == null || !HasStateAuthority)
            return;

        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        switch (currentState)
        {
            case BossState.Scanning:
                ScanForPlayers();
                break;

            case BossState.Chasing:
                ChaseTarget();
                break;

            case BossState.Positioning:
                PerformPositioning();
                break;

            case BossState.Firing:
                PerformFiring();
                break;
        }
    }

    private void ScanForPlayers()
    {
        target = FindPlayerInVision();

        if (target != null)
        {
            currentState = BossState.Chasing;
            moveRemaining = 0f;
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (moveRemaining > 0f)
        {
            rb.linearVelocity = moveDirection * moveSpeed;
            moveRemaining -= Time.fixedDeltaTime;

            if (moveRemaining <= 0f)
            {
                moveRemaining = 0f;
                rb.linearVelocity = Vector2.zero;
            }
        }
        else
        {
            rb.MoveRotation(
                rb.rotation + rotationSpeed * Time.fixedDeltaTime
            );

            rb.linearVelocity = Vector2.zero;

            moveTimer -= Time.fixedDeltaTime;

            if (moveTimer <= 0f)
            {
                moveDirection = GetForwardDirection();
                moveRemaining = moveDuration;

                moveTimer = Random.Range(
                    minMoveInterval,
                    maxMoveInterval
                );
            }
        }
    }

    private void ChaseTarget()
    {
        if (!IsTargetValid())
        {
            StopChasing();
            return;
        }

        float distance = Vector2.Distance(
            rb.position,
            target.position
        );

        if (distance > maxChaseDistance)
        {
            StopChasing();
            return;
        }

        Vector2 direction =
            ((Vector2)target.position - rb.position).normalized;

        RotateTowards(direction);

        rb.linearVelocity = direction * moveSpeed;

        attackCooldownTimer -= Time.fixedDeltaTime;

        if (attackCooldownTimer <= 0f)
        {
            StartOverheadAssault();
        }
    }

    private void StopChasing()
    {
        target = null;
        currentState = BossState.Scanning;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        moveTimer = Random.Range(
            minMoveInterval,
            maxMoveInterval
        );

        moveRemaining = 0f;
        attackCooldownTimer = attackCooldown;
    }

    private bool IsTargetValid()
    {
        return target != null &&
               target.gameObject.activeInHierarchy;
    }

    private void StartOverheadAssault()
    {
        if (!IsTargetValid())
            return;

        currentState = BossState.Positioning;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
    }

    private void PerformPositioning()
    {
        if (!IsTargetValid())
        {
            StopChasing();
            return;
        }

        Vector2 desiredPosition = new Vector2(
            target.position.x,
            target.position.y + attackOffset.y
        );

        Vector2 difference = desiredPosition - rb.position;
        float distance = difference.magnitude;

        if (distance <= dashArrivalDistance)
        {
            rb.position = desiredPosition;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;

            currentState = BossState.Firing;

            shotsRemaining = Mathf.Max(0, projectileCount);
            shotTimer = 0f;

            if (shotsRemaining == 0)
                FinishOverheadAssault();

            return;
        }

        Vector2 direction = difference.normalized;

        RotateTowards(direction);

        float actualSpeed = Mathf.Min(
            dashSpeed,
            distance / Time.fixedDeltaTime
        );

        rb.linearVelocity = direction * actualSpeed;
    }

    private void PerformFiring()
    {
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        if (!IsTargetValid())
        {
            StopChasing();
            return;
        }

        Vector2 direction =
            (Vector2)target.position - rb.position;

        if (direction.sqrMagnitude > 0.001f)
            RotateTowards(direction.normalized);

        shotTimer -= Time.fixedDeltaTime;

        if (shotTimer > 0f)
            return;

        if (!FireProjectile())
        {
            FinishOverheadAssault();
            return;
        }

        shotsRemaining--;

        if (shotsRemaining <= 0)
        {
            FinishOverheadAssault();
        }
        else
        {
            shotTimer = projectileInterval;
        }
    }

    private bool FireProjectile()
    {
        if (projectilePrefab == null)
        {
            Debug.LogError(
                "Miniboss projectile prefab is missing!"
            );

            return false;
        }

        Vector2 currentTargetPosition = target.position;

        Vector2 spawnPosition = projectileSpawnPoint != null
            ? (Vector2)projectileSpawnPoint.position
            : rb.position;

        Vector2 direction =
            (currentTargetPosition - spawnPosition).normalized;

        if (direction.sqrMagnitude < 0.001f)
            return false;

        Quaternion projectileRotation =
            Quaternion.FromToRotation(Vector3.up, direction);

        Runner.Spawn(
            projectilePrefab,
            spawnPosition,
            projectileRotation,
            PlayerRef.None,
            (runner, spawnedObject) =>
            {
                EnemyProjectile projectile =
                    spawnedObject.GetComponent<EnemyProjectile>();

                if (projectile != null)
                {
                    projectile.Init(
                        direction,
                        projectileSpeed,
                        projectileLifetime
                    );
                }
            }
        );

        return true;
    }

    private void FinishOverheadAssault()
    {
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        attackCooldownTimer = attackCooldown;

        if (IsTargetValid())
        {
            currentState = BossState.Chasing;
        }
        else
        {
            StopChasing();
        }
    }

    private void RotateTowards(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.001f)
            return;

        float targetAngle =
            Mathf.Atan2(direction.y, direction.x) *
            Mathf.Rad2Deg + 90f;

        float newAngle = Mathf.MoveTowardsAngle(
            rb.rotation,
            targetAngle,
            rotationSpeed * Time.fixedDeltaTime
        );

        rb.MoveRotation(newAngle);
    }

    private Transform FindPlayerInVision()
    {
        Collider2D[] detectedPlayers =
            Physics2D.OverlapCircleAll(
                transform.position,
                detectionRadius,
                playerLayer
            );

        Transform nearestPlayer = null;
        float nearestDistance = float.MaxValue;

        foreach (Collider2D player in detectedPlayers)
        {
            if (player == null ||
                !player.gameObject.activeInHierarchy)
                continue;

            Vector2 direction =
                (Vector2)player.transform.position - rb.position;

            float distance = direction.magnitude;

            if (distance == 0f)
                continue;

            float angle = Vector2.Angle(
                GetForwardDirection(),
                direction
            );

            if (angle > visionAngle / 2f)
                continue;

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestPlayer = player.transform;
            }
        }

        return nearestPlayer;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            detectionRadius
        );

        Vector3 forward = GetForwardDirection();

        Vector3 leftBoundary =
            Quaternion.Euler(
                0f, 0f, visionAngle / 2f
            ) * forward;

        Vector3 rightBoundary =
            Quaternion.Euler(
                0f, 0f, -visionAngle / 2f
            ) * forward;

        Gizmos.color = Color.green;

        Gizmos.DrawRay(
            transform.position,
            leftBoundary * detectionRadius
        );

        Gizmos.DrawRay(
            transform.position,
            rightBoundary * detectionRadius
        );

        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position + new Vector3(0f, attackOffset.y, 0f),
            0.2f
        );
    }
}
