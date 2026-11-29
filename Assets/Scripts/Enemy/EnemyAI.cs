
using Fusion;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyAI : MonoBehaviour
{
    private enum EnemyState
    {
        Scanning,
        Chasing,
        MovingToCampground,
        AttackingCampground
    }

    [Header("Detection")]
    [SerializeField] private float detectionRadius = 5f;
    [SerializeField] private float visionAngle = 90f;

    [Header("Rotation")]
    [SerializeField] private float rotationSpeed = 90f;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float minMoveInterval = 3f;
    [SerializeField] private float maxMoveInterval = 6f;
    [SerializeField] private float moveDuration = 1f;

    [Header("Chase")]
    [SerializeField] private float maxChaseDistance = 12f;

    [Header("Campground Attack")]
    [SerializeField] private int campgroundDamage = 1;
    [SerializeField] private float damageInterval = 1f;

    private Rigidbody2D rb;
    private NetworkObject networkObject;

    private Transform campgroundTarget;
    private Collider2D campgroundArea;
    private CampgroundObjective owningObjective;

    private bool canMoveToCampground = true;
    private bool canDamageCampground = true;

    private Transform target;

    private EnemyState currentState = EnemyState.Scanning;

    private float moveTimer;
    private float moveRemaining;
    private float damageTimer;

    private Vector2 moveDirection;

    private Vector2 GetForwardDirection()
    {
        return -transform.up;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        networkObject = GetComponent<NetworkObject>();

        moveTimer = Random.Range(minMoveInterval, maxMoveInterval);
    }

    // Original one-argument version.
    public void SetCampgroundTarget(Transform target)
    {
        SetCampgroundTarget(target, true, true);
    }

    // Compatibility version:
    // false means the enemy neither approaches nor damages the campground.
    public void SetCampgroundTarget(
        Transform target,
        bool canDamage)
    {
        SetCampgroundTarget(target, canDamage, canDamage);
    }

    // Separate movement and damage permissions.
    public void SetCampgroundTarget(
        Transform target,
        bool canMove,
        bool canDamage)
    {
        campgroundTarget = target;
        canMoveToCampground = canMove;
        canDamageCampground = canDamage;

        if (target != null)
        {
            owningObjective =
                target.GetComponent<CampgroundObjective>();

            campgroundArea =
                target.GetComponentInChildren<Collider2D>();
        }
    }

    private void FixedUpdate()
    {
        if (networkObject != null &&
            !networkObject.HasStateAuthority)
            return;

        switch (currentState)
        {
            case EnemyState.Scanning:
                ScanForPlayers();
                break;

            case EnemyState.Chasing:
                ChaseTarget();
                break;

            case EnemyState.MovingToCampground:
                MoveToCampground();
                break;

            case EnemyState.AttackingCampground:
                AttackCampground();
                break;
        }

        HandleMapWrapping();
    }

    private void ScanForPlayers()
    {
        target = FindPlayerInVision();

        if (target != null)
        {
            StartChasing();
            return;
        }

        if (campgroundTarget != null &&
            !canMoveToCampground)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (canMoveToCampground &&
            campgroundTarget != null &&
            campgroundArea != null)
        {
            currentState = EnemyState.MovingToCampground;
            rb.linearVelocity = Vector2.zero;
            return;
        }

        // Original random wandering behaviour.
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

    private void StartChasing()
    {
        currentState = EnemyState.Chasing;

        moveRemaining = 0f;
        rb.linearVelocity = Vector2.zero;
    }

    private void ChaseTarget()
    {
        if (target == null || !target.gameObject.activeInHierarchy)
        {
            StopChasing();
            return;
        }

        Vector2 direction = GetWrappedDirection(
            rb.position,
            target.position
        );

        float distance = direction.magnitude;

        if (distance > maxChaseDistance)
        {
            StopChasing();
            return;
        }

        direction.Normalize();

        RotateTowards(direction);

        rb.linearVelocity = direction * moveSpeed;
    }

    private void StopChasing()
    {
        target = null;
        currentState = EnemyState.Scanning;

        rb.linearVelocity = Vector2.zero;

        moveTimer = Random.Range(
            minMoveInterval,
            maxMoveInterval
        );

        moveRemaining = 0f;
    }

    private void MoveToCampground()
    {
        // Players always take priority.
        target = FindPlayerInVision();

        if (target != null)
        {
            StartChasing();
            return;
        }

        if (campgroundArea == null ||
            !campgroundArea.enabled ||
            campgroundTarget == null)
        {
            currentState = EnemyState.Scanning;
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (campgroundArea.OverlapPoint(rb.position))
        {
            if (canDamageCampground)
            {
                currentState = EnemyState.AttackingCampground;
                damageTimer = damageInterval;
            }
            else
            {
                // Assassination reinforcements stop at the campground.
                currentState = EnemyState.Scanning;
            }

            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 direction = GetWrappedDirection(
            rb.position,
            campgroundTarget.position
        );

        direction.Normalize();

        RotateTowards(direction);

        rb.linearVelocity = direction * moveSpeed;
    }

    private void AttackCampground()
    {
        if (!canDamageCampground)
        {
            target = FindPlayerInVision();

            if (target != null)
            {
                StartChasing();
                return;
            }

            rb.linearVelocity = Vector2.zero;
            return;
        }

        target = FindPlayerInVision();

        if (target != null)
        {
            StartChasing();
            return;
        }

        if (campgroundArea == null ||
            !campgroundArea.OverlapPoint(rb.position))
        {
            currentState = EnemyState.MovingToCampground;
            return;
        }

        rb.linearVelocity = Vector2.zero;

        damageTimer -= Time.fixedDeltaTime;

        if (damageTimer <= 0f)
        {
            if (owningObjective != null)
            {
                owningObjective.TakeCampgroundDamage(
                    campgroundDamage
                );
            }

            damageTimer = damageInterval;
        }
    }

    private Transform FindPlayerInVision()
    {
        Movement[] players =
            FindObjectsByType<Movement>(FindObjectsSortMode.None);

        Transform nearestPlayer = null;
        float nearestDistance = float.MaxValue;

        foreach (Movement player in players)
        {
            if (player == null ||
                !player.gameObject.activeInHierarchy ||
                player.Object == null ||
                !player.Object.IsValid)
                continue;

            Vector2 direction = GetWrappedDirection(
                rb.position,
                player.transform.position
            );

            float distance = direction.magnitude;

            if (distance == 0f || distance > detectionRadius)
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

    private Vector2 GetWrappedDirection(Vector2 from, Vector2 to)
    {
        Vector2 direction = to - from;

        MapWrapManager map = MapWrapManager.Instance;

        if (map == null)
            return direction;

        float width = map.Right - map.Left;
        float height = map.Top - map.Bottom;

        if (Mathf.Abs(direction.x) > width / 2f)
            direction.x -= Mathf.Sign(direction.x) * width;

        if (Mathf.Abs(direction.y) > height / 2f)
            direction.y -= Mathf.Sign(direction.y) * height;

        return direction;
    }

    private void RotateTowards(Vector2 direction)
    {
        float targetAngle =
            Mathf.Atan2(direction.y, direction.x) *
            Mathf.Rad2Deg + 90f;

        rb.MoveRotation(targetAngle);
    }


    public void ClearCampgroundTarget()
    {
        campgroundTarget = null;
        campgroundArea = null;
        owningObjective = null;

        canMoveToCampground = true;
        canDamageCampground = true;

        target = null;
        currentState = EnemyState.Scanning;

        moveRemaining = 0f;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        moveTimer = Random.Range(
            minMoveInterval,
            maxMoveInterval
        );
    }


    private void HandleMapWrapping()
    {
        MapWrapManager map = MapWrapManager.Instance;

        if (map == null)
            return;

        Vector2 position = rb.position;

        if (position.x > map.Right)
            position.x = map.Left + (position.x - map.Right);
        else if (position.x < map.Left)
            position.x = map.Right - (map.Left - position.x);

        if (position.y > map.Top)
            position.y = map.Bottom + (position.y - map.Top);
        else if (position.y < map.Bottom)
            position.y = map.Top - (map.Bottom - position.y);

        rb.position = position;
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
