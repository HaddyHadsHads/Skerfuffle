
using Fusion;
using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyAI : NetworkBehaviour
{
    private enum EnemyState
    {
        Wandering,
        Chasing,
        MovingToBuilding,
        AttackingBuilding,
        MovingToCampground,
        AttackingCampground
    }

    [Header("Player Contact Damage")]
    [SerializeField] private int contactDamage = 10;
    [SerializeField] private float contactDamageInterval = 0.67f;

    private readonly Dictionary<PlayerHealth, TickTimer>
        contactDamageTimers = new Dictionary<PlayerHealth, TickTimer>();

    [Header("Detection")]
    [SerializeField] private float detectionRadius = 5f;

    [Header("Rotation")]
    [SerializeField] private float rotationSpeed = 360f;

    [Header("Wandering")]
    [SerializeField] private float minWanderRadius = 0.5f;
    [SerializeField] private float maxWanderRadius = 2f;
    [SerializeField] private float wanderSpeed = 1.5f;
    [SerializeField] private float wanderAngularSpeed = 45f;

    [Header("Chase")]
    [SerializeField] private float maxChaseDistance = 12f;
    [SerializeField] private float circleDistance = 3f;
    [SerializeField] private float circleSpeed = 2f;
    [SerializeField] private float circleAngularSpeed = 100f;

    [Header("Rush")]
    [SerializeField] private float rushSpeed = 6f;
    [SerializeField] private float circleDuration = 2.5f;
    [SerializeField] private float rushDuration = 0.6f;

    [Header("Building Attack")]
    [SerializeField] private int buildingDamage = 10;
    [SerializeField] private float buildingDamageInterval = 0.67f;
    [SerializeField] private float buildingAttackRange = 0.5f;

    [Header("Campground Occupancy Damage")]
    [SerializeField] private int campgroundDamage = 1;
    [SerializeField] private float damageInterval = 1f;

    private Rigidbody2D rb;

    private Transform target;
    private BuildingHealth buildingTarget;

    private Transform campgroundTarget;
    private Collider2D campgroundArea;
    private CampgroundObjective owningObjective;

    private bool canMoveToCampground = true;
    private bool canDamageCampground = true;
    private bool campgroundReachedWithoutDamage;
    private bool isRushing;
    private bool patrolInitialized;

    // Independent campground occupancy tracking.
    private float campgroundOccupancyTimer;
    private bool wasInsideCampground;

    private EnemyState currentState = EnemyState.Wandering;

    private Vector2 wanderCenter;
    private float wanderRadius;
    private float wanderAngle;
    private float orbitAngle;
    private float circleTimer;
    private float rushTimer;
    private float buildingDamageTimer;

    private bool IsAuthority =>
        Object != null && Object.HasStateAuthority;

    public override void Spawned()
    {
        rb = GetComponent<Rigidbody2D>();

        if (!IsAuthority)
            return;

        rb.gravityScale = 0f;
        rb.constraints &= ~RigidbodyConstraints2D.FreezeRotation;

        wanderCenter = rb.position;
        wanderRadius = Random.Range(minWanderRadius, maxWanderRadius);
        wanderAngle = 0f;

        patrolInitialized = true;
    }

    public override void FixedUpdateNetwork()
    {
        if (!IsAuthority || !patrolInitialized)
            return;

        switch (currentState)
        {
            case EnemyState.Wandering:
                ScanAndWander();
                break;

            case EnemyState.Chasing:
                ChaseTarget();
                break;

            case EnemyState.MovingToBuilding:
                MoveToBuilding();
                break;

            case EnemyState.AttackingBuilding:
                AttackBuilding();
                break;

            case EnemyState.MovingToCampground:
                MoveToCampground();
                break;

            case EnemyState.AttackingCampground:
                AttackCampground();
                break;
        }

        // This runs independently of the enemy's AI state.
        UpdateCampgroundOccupancyDamage();

        rb.linearVelocity = DynamicUltimateMovement.Apply(
            Runner,
            rb.position,
            rb.linearVelocity
        );

        HandleMapWrapping();
    }

    // --------------------------------------------------
    // CAMPGROUND TARGET
    // --------------------------------------------------

    public void SetCampgroundTarget(Transform target)
    {
        SetCampgroundTarget(target, true, true);
    }

    public void SetCampgroundTarget(Transform target, bool canDamage)
    {
        SetCampgroundTarget(target, canDamage, canDamage);
    }

    public void SetCampgroundTarget(
        Transform target,
        bool canMove,
        bool canDamage)
    {
        if (!IsAuthority)
            return;

        campgroundTarget = target;
        canMoveToCampground = canMove;
        canDamageCampground = canDamage;
        campgroundReachedWithoutDamage = false;

        campgroundOccupancyTimer = damageInterval;
        wasInsideCampground = false;

        if (target != null)
        {
            owningObjective = target.GetComponent<CampgroundObjective>();
            campgroundArea = target.GetComponentInChildren<Collider2D>();
        }
        else
        {
            owningObjective = null;
            campgroundArea = null;
        }
    }

    private void UpdateCampgroundOccupancyDamage()
    {
        if (!canDamageCampground ||
            owningObjective == null ||
            campgroundArea == null ||
            !campgroundArea.enabled ||
            !owningObjective.IsActive)
        {
            wasInsideCampground = false;
            campgroundOccupancyTimer = damageInterval;
            return;
        }

        bool isInside =
            campgroundArea.OverlapPoint(rb.position);

        // Leaving the campground resets this enemy's timer.
        if (!isInside)
        {
            wasInsideCampground = false;
            campgroundOccupancyTimer = damageInterval;
            return;
        }

        // Start a fresh timer when entering the campground.
        if (!wasInsideCampground)
        {
            wasInsideCampground = true;
            campgroundOccupancyTimer = damageInterval;
        }

        campgroundOccupancyTimer -= Runner.DeltaTime;

        if (campgroundOccupancyTimer <= 0f)
        {
            owningObjective.TakeCampgroundDamage(campgroundDamage);

            campgroundOccupancyTimer = damageInterval;
        }
    }

    // --------------------------------------------------
    // WANDERING AND TARGET SELECTION
    // --------------------------------------------------

    private void ScanAndWander()
    {
        // Priority 1: Players.
        target = FindPlayerInRange();

        if (target != null)
        {
            StartChasing();
            return;
        }

        // Priority 2: Buildings.
        buildingTarget = FindNearestBuildingInRange();

        if (buildingTarget != null)
        {
            StartMovingToBuilding();
            return;
        }

        // Priority 3: Campgrounds.
        if (canMoveToCampground &&
            !campgroundReachedWithoutDamage &&
            campgroundTarget != null &&
            campgroundArea != null)
        {
            currentState = EnemyState.MovingToCampground;
            rb.linearVelocity = Vector2.zero;
            return;
        }

        WanderAroundSpawn();
    }

    private void WanderAroundSpawn()
    {
        wanderAngle += wanderAngularSpeed * Runner.DeltaTime;

        float radians = wanderAngle * Mathf.Deg2Rad;

        Vector2 destination = wanderCenter + new Vector2(
            Mathf.Cos(radians),
            Mathf.Sin(radians)
        ) * wanderRadius;

        Vector2 direction = GetWrappedDirection(
            rb.position,
            destination
        );

        MoveInDirection(direction, wanderSpeed);
    }

    // --------------------------------------------------
    // PLAYER CHASING
    // --------------------------------------------------

    private void StartChasing()
    {
        buildingTarget = null;

        currentState = EnemyState.Chasing;
        isRushing = false;
        circleTimer = circleDuration;

        Vector2 direction = GetWrappedDirection(
            target.position,
            rb.position
        );

        orbitAngle = Mathf.Atan2(
            direction.y,
            direction.x
        ) * Mathf.Rad2Deg;
    }

    private void ChaseTarget()
    {
        if (target == null || !target.gameObject.activeInHierarchy)
        {
            StopChasing();
            return;
        }

        PlayerHealth targetHealth =
            target.GetComponent<PlayerHealth>();

        if (targetHealth == null || targetHealth.IsDowned)
        {
            StopChasing();
            return;
        }

        Vector2 direction = GetWrappedDirection(
            rb.position,
            target.position
        );

        if (direction.magnitude > maxChaseDistance)
        {
            StopChasing();
            return;
        }

        RotateTowards(direction);

        if (isRushing)
            PerformRush(direction);
        else
            CircleTarget();
    }

    private void CircleTarget()
    {
        circleTimer -= Runner.DeltaTime;
        orbitAngle += circleAngularSpeed * Runner.DeltaTime;

        float radians = orbitAngle * Mathf.Deg2Rad;

        Vector2 orbitOffset = new Vector2(
            Mathf.Cos(radians),
            Mathf.Sin(radians)
        ) * circleDistance;

        Vector2 orbitPosition =
            (Vector2)target.position + orbitOffset;

        Vector2 direction = GetWrappedDirection(
            rb.position,
            orbitPosition
        );

        rb.linearVelocity = direction.sqrMagnitude > 0.001f
            ? direction.normalized * circleSpeed
            : Vector2.zero;

        if (circleTimer <= 0f)
        {
            isRushing = true;
            rushTimer = rushDuration;
        }
    }

    private void PerformRush(Vector2 direction)
    {
        rb.linearVelocity = direction.sqrMagnitude > 0.001f
            ? direction.normalized * rushSpeed
            : Vector2.zero;

        RotateTowards(direction);

        rushTimer -= Runner.DeltaTime;

        if (rushTimer <= 0f)
        {
            isRushing = false;
            circleTimer = circleDuration;

            Vector2 fromTarget = GetWrappedDirection(
                target.position,
                rb.position
            );

            orbitAngle = Mathf.Atan2(
                fromTarget.y,
                fromTarget.x
            ) * Mathf.Rad2Deg;
        }
    }

    private void StopChasing()
    {
        target = null;
        currentState = EnemyState.Wandering;
        isRushing = false;
        rb.linearVelocity = Vector2.zero;
    }

    // --------------------------------------------------
    // BUILDING DETECTION
    // --------------------------------------------------

    private BuildingHealth FindNearestBuildingInRange()
    {
        BuildingHealth[] buildings =
            FindObjectsByType<BuildingHealth>(
                FindObjectsSortMode.None
            );

        BuildingHealth nearestBuilding = null;
        float nearestDistance = detectionRadius;

        foreach (BuildingHealth building in buildings)
        {
            if (building == null ||
                !building.gameObject.activeInHierarchy ||
                building.IsDestroyed)
                continue;

            Vector2 direction = GetWrappedDirection(
                rb.position,
                building.transform.position
            );

            float distance = direction.magnitude;

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestBuilding = building;
            }
        }

        return nearestBuilding;
    }

    private void StartMovingToBuilding()
    {
        target = null;
        currentState = EnemyState.MovingToBuilding;
        isRushing = false;
        rb.linearVelocity = Vector2.zero;
    }

    private bool IsBuildingValid()
    {
        return buildingTarget != null &&
               buildingTarget.gameObject.activeInHierarchy &&
               !buildingTarget.IsDestroyed;
    }

    private float GetBuildingCollisionRadius()
    {
        if (!IsBuildingValid())
            return 0f;

        Collider2D[] colliders =
            buildingTarget.GetComponentsInChildren<Collider2D>();

        foreach (Collider2D buildingCollider in colliders)
        {
            if (buildingCollider == null ||
                !buildingCollider.enabled ||
                buildingCollider.isTrigger)
                continue;

            return Mathf.Max(
                buildingCollider.bounds.extents.x,
                buildingCollider.bounds.extents.y
            );
        }

        return 0f;
    }

    private bool IsWithinBuildingAttackRange()
    {
        if (!IsBuildingValid())
            return false;

        Vector2 direction = GetWrappedDirection(
            rb.position,
            buildingTarget.transform.position
        );

        float distance = direction.magnitude;

        float buildingRadius = GetBuildingCollisionRadius();

        return distance <= buildingRadius + buildingAttackRange;
    }

    private void MoveToBuilding()
    {
        // Players always take priority.
        target = FindPlayerInRange();

        if (target != null)
        {
            StartChasing();
            return;
        }

        if (!IsBuildingValid())
        {
            buildingTarget = null;
            currentState = EnemyState.Wandering;
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 direction = GetWrappedDirection(
            rb.position,
            buildingTarget.transform.position
        );

        if (direction.magnitude > maxChaseDistance)
        {
            buildingTarget = null;
            currentState = EnemyState.Wandering;
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (IsWithinBuildingAttackRange())
        {
            currentState = EnemyState.AttackingBuilding;
            buildingDamageTimer = buildingDamageInterval;
            rb.linearVelocity = Vector2.zero;
            return;
        }

        MoveInDirection(direction, wanderSpeed);
    }

    private void AttackBuilding()
    {
        // Players always interrupt building attacks.
        target = FindPlayerInRange();

        if (target != null)
        {
            StartChasing();
            return;
        }

        if (!IsBuildingValid())
        {
            buildingTarget = null;
            currentState = EnemyState.Wandering;
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (!IsWithinBuildingAttackRange())
        {
            currentState = EnemyState.MovingToBuilding;
            return;
        }

        rb.linearVelocity = Vector2.zero;

        buildingDamageTimer -= Runner.DeltaTime;

        if (buildingDamageTimer <= 0f)
        {
            buildingTarget.TakeDamage(buildingDamage);

            buildingDamageTimer = buildingDamageInterval;
        }
    }

    // --------------------------------------------------
    // PLAYER CONTACT DAMAGE
    // --------------------------------------------------

    private void OnTriggerStay2D(Collider2D other)
    {
        TryDamagePlayer(other);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryDamagePlayer(collision.collider);
    }

    private void TryDamagePlayer(Collider2D other)
    {
        if (!IsAuthority || other == null || contactDamage <= 0)
            return;

        PlayerHealth playerHealth =
            other.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null || playerHealth.IsDowned)
            return;

        if (contactDamageTimers.TryGetValue(
            playerHealth, out TickTimer timer))
        {
            if (!timer.ExpiredOrNotRunning(Runner))
                return;
        }

        playerHealth.TakeDamage(contactDamage);

        contactDamageTimers[playerHealth] =
            TickTimer.CreateFromSeconds(
                Runner,
                contactDamageInterval
            );
    }

    // --------------------------------------------------
    // CAMPGROUND MOVEMENT
    // --------------------------------------------------

    private void MoveToCampground()
    {
        // Players have priority.
        target = FindPlayerInRange();

        if (target != null)
        {
            StartChasing();
            return;
        }

        // Buildings have priority over campgrounds.
        buildingTarget = FindNearestBuildingInRange();

        if (buildingTarget != null)
        {
            StartMovingToBuilding();
            return;
        }

        if (campgroundTarget == null ||
            campgroundArea == null ||
            !campgroundArea.enabled)
        {
            currentState = EnemyState.Wandering;
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (campgroundArea.OverlapPoint(rb.position))
        {
            rb.linearVelocity = Vector2.zero;

            if (canDamageCampground)
            {
                currentState = EnemyState.AttackingCampground;
            }
            else
            {
                campgroundReachedWithoutDamage = true;
                currentState = EnemyState.Wandering;
            }

            return;
        }

        Vector2 direction = GetWrappedDirection(
            rb.position,
            campgroundTarget.position
        );

        MoveInDirection(direction, wanderSpeed);
    }

    private void AttackCampground()
    {
        // Players can still interrupt the enemy's movement.
        target = FindPlayerInRange();

        if (target != null)
        {
            StartChasing();
            return;
        }

        buildingTarget = FindNearestBuildingInRange();

        if (buildingTarget != null)
        {
            StartMovingToBuilding();
            return;
        }

        if (!canDamageCampground)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (campgroundArea == null ||
            !campgroundArea.enabled ||
            !campgroundArea.OverlapPoint(rb.position))
        {
            currentState = EnemyState.MovingToCampground;
            return;
        }

        // Occupancy damage is handled independently.
        // This state simply keeps the enemy stationary here.
        rb.linearVelocity = Vector2.zero;
    }

    // --------------------------------------------------
    // PLAYER DETECTION
    // --------------------------------------------------

    private Transform FindPlayerInRange()
    {
        GameObject[] objects = FindObjectsByType<GameObject>(
            FindObjectsSortMode.None
        );

        int playerLayer = LayerMask.NameToLayer("Player");

        foreach (GameObject obj in objects)
        {
            if (obj.layer != playerLayer)
                continue;

            PlayerHealth playerHealth =
                obj.GetComponent<PlayerHealth>();

            if (playerHealth == null || playerHealth.IsDowned)
                continue;

            Vector2 direction = GetWrappedDirection(
                rb.position,
                obj.transform.position
            );

            if (direction.magnitude <= detectionRadius)
                return obj.transform;
        }

        return null;
    }

    // --------------------------------------------------
    // MOVEMENT HELPERS
    // --------------------------------------------------

    private void MoveInDirection(Vector2 direction, float speed)
    {
        if (direction.sqrMagnitude < 0.001f)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        direction.Normalize();

        rb.linearVelocity = direction * speed;

        RotateTowards(direction);
    }

    private void RotateTowards(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.001f)
            return;

        float targetAngle =
            Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 90f;

        float newAngle = Mathf.MoveTowardsAngle(
            rb.rotation,
            targetAngle,
            rotationSpeed * Runner.DeltaTime
        );

        rb.MoveRotation(newAngle);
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
            position.y = map.Top - (map.Top - position.y);

        rb.position = position;
    }

    // --------------------------------------------------
    // CLEANUP
    // --------------------------------------------------

    public void ClearCampgroundTarget()
    {
        if (!IsAuthority)
            return;

        campgroundTarget = null;
        campgroundArea = null;
        owningObjective = null;

        canMoveToCampground = true;
        canDamageCampground = true;
        campgroundReachedWithoutDamage = false;

        campgroundOccupancyTimer = damageInterval;
        wasInsideCampground = false;

        target = null;
        buildingTarget = null;

        currentState = EnemyState.Wandering;
        isRushing = false;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            detectionRadius
        );

        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(
            Application.isPlaying
                ? (Vector3)wanderCenter
                : transform.position,
            Application.isPlaying
                ? wanderRadius
                : maxWanderRadius
        );
    }
}
