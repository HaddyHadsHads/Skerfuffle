
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyAI : MonoBehaviour
{
    private enum EnemyState
    {
        Scanning,
        Chasing
    }

    private Vector2 GetForwardDirection()
    {
        return -transform.up;
    }

    [Header("Detection")]
    [SerializeField] private float detectionRadius = 5f;
    [SerializeField] private float visionAngle = 90f;
    [SerializeField] private LayerMask playerLayer;

    [Header("Rotation")]
    [SerializeField] private float rotationSpeed = 90f;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float minMoveInterval = 3f;
    [SerializeField] private float maxMoveInterval = 6f;
    [SerializeField] private float moveDuration = 1f;

    [Header("Chase")]
    [SerializeField] private float maxChaseDistance = 12f;

    private Rigidbody2D rb;
    private Transform target;

    private EnemyState currentState = EnemyState.Scanning;

    private float moveTimer;
    private float moveRemaining;
    private Vector2 moveDirection;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        moveTimer = Random.Range(minMoveInterval, maxMoveInterval);
    }

    private void FixedUpdate()
    {
        switch (currentState)
        {
            case EnemyState.Scanning:
                ScanForPlayers();
                break;

            case EnemyState.Chasing:
                ChaseTarget();
                break;
        }
    }

    private void ScanForPlayers()
    {
        target = FindPlayerInVision();

        if (target != null)
        {
            currentState = EnemyState.Chasing;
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
                moveTimer = Random.Range(minMoveInterval, maxMoveInterval);
            }
        }
    }

    private void ChaseTarget()
    {
        if (target == null || !target.gameObject.activeInHierarchy)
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

        float targetAngle =
            Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 90f;

        rb.MoveRotation(targetAngle);

        rb.linearVelocity = direction * moveSpeed;
    }

    private void StopChasing()
    {
        target = null;
        currentState = EnemyState.Scanning;

        rb.linearVelocity = Vector2.zero;
        moveTimer = Random.Range(minMoveInterval, maxMoveInterval);
        moveRemaining = 0f;
    }

    private Transform FindPlayerInVision()
    {
        Collider2D[] detectedPlayers = Physics2D.OverlapCircleAll(
            transform.position,
            detectionRadius,
            playerLayer
        );

        Transform nearestPlayer = null;
        float nearestDistance = float.MaxValue;

        foreach (Collider2D player in detectedPlayers)
        {
            if (player == null || !player.gameObject.activeInHierarchy)
                continue;

            Vector2 direction =
                (Vector2)player.transform.position - rb.position;

            float distance = direction.magnitude;

            if (distance == 0f)
                continue;

            float angle = Vector2.Angle(GetForwardDirection(), direction);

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

        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        Vector3 forward = GetForwardDirection();

        Vector3 leftBoundary =
            Quaternion.Euler(0f, 0f, visionAngle / 2f) * forward;

        Vector3 rightBoundary =
            Quaternion.Euler(0f, 0f, -visionAngle / 2f) * forward;

        Gizmos.color = Color.green;

        Gizmos.DrawRay(
            transform.position,
            leftBoundary * detectionRadius
        );

        Gizmos.DrawRay(
            transform.position,
            rightBoundary * detectionRadius
        );
    }
}
