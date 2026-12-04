
using System.Collections;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MinibossAI : NetworkBehaviour
{
    [Header("Detection")]
    [SerializeField] private float detectionRadius = 6f;
    [SerializeField] private LayerMask playerLayer;

    [Header("Camp Leash")]
    [SerializeField] private float maxCampDistance = 8f;
    [SerializeField] private float returnDistance = 0.1f;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 1.5f;
    [SerializeField] private float stopDistance = 1.2f;

    [Header("Facing Correction")]
    [SerializeField] private float flippedVisualOffsetPixels = 74f;

    [Header("Idle Looking")]
    [SerializeField] private float minLookInterval = 2f;
    [SerializeField] private float maxLookInterval = 5f;

    [Header("Player Contact Damage")]
    [SerializeField] private int contactDamage = 10;
    [SerializeField] private float contactDamageInterval = 0.67f;

    private readonly Dictionary<PlayerHealth, TickTimer>
        contactDamageTimers = new Dictionary<PlayerHealth, TickTimer>();

    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform visuals;

    private Rigidbody2D rb;
    private CapsuleCollider2D bodyCollider;

    private Transform target;
    private BuildingHealth buildingTarget;

    private MinibossAttack minibossAttack;

    private Vector2 homePosition;
    private Vector3 originalVisualPosition;

    [Networked]
    private NetworkBool NetworkIsMoving { get; set; }

    [Networked]
    private NetworkBool NetworkIsAttacking { get; set; }

    [Networked]
    private NetworkBool NetworkFacingLeft { get; set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<CapsuleCollider2D>();

        if (visuals == null)
            visuals = transform.Find("Visuals");

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        minibossAttack = GetComponentInChildren<MinibossAttack>();

        if (visuals != null)
        {
            originalVisualPosition = visuals.localPosition;

            Vector3 scale = visuals.localScale;
            scale.x = Mathf.Abs(scale.x);
            visuals.localScale = scale;
        }
    }

    public override void Spawned()
    {
        homePosition = rb.position;

        if (HasStateAuthority)
        {
            NetworkIsMoving = false;
            NetworkIsAttacking = false;
            NetworkFacingLeft = false;

            rb.linearVelocity = Vector2.zero;
        }

        ApplyFacing(NetworkFacingLeft);
        UpdateAnimation();
    }

    private void Start()
    {
        if (HasStateAuthority)
            StartCoroutine(IdleLooking());
    }

    private void Update()
    {
        if (!HasStateAuthority || !Runner.IsRunning || NetworkIsAttacking)
            return;

        // Validate the current player target.
        if (target != null)
        {
            PlayerHealth targetHealth =
                target.GetComponent<PlayerHealth>();

            if (!target.gameObject.activeInHierarchy ||
                targetHealth == null ||
                targetHealth.IsDowned ||
                Vector2.Distance(homePosition, target.position)
                > maxCampDistance)
            {
                target = null;
            }
        }

        // Players always take priority.
        if (target != null)
        {
            buildingTarget = null;
        }
        else
        {
            // Search for a player before considering buildings.
            Transform nearbyPlayer = FindPlayerInRange();

            if (nearbyPlayer != null)
            {
                target = nearbyPlayer;
                buildingTarget = null;
            }
            else if (!IsBuildingValid(buildingTarget))
            {
                buildingTarget = FindNearestBuildingInRange();
            }
        }

        NetworkIsMoving =
            rb.linearVelocity.sqrMagnitude > 0.01f;
    }

    private void FixedUpdate()
    {
        if (!HasStateAuthority)
            return;

        if (NetworkIsAttacking)
        {
            rb.linearVelocity = Vector2.zero;
        }
        else if (target != null)
        {
            ChaseTarget();
        }
        else if (buildingTarget != null)
        {
            ChaseBuilding();
        }
        else
        {
            ReturnHome();
        }

        // Apply Dynamic's ultimate after normal miniboss movement.
        rb.linearVelocity = DynamicUltimateMovement.Apply(
            Runner,
            rb.position,
            rb.linearVelocity
        );
    }

    public override void Render()
    {
        UpdateAnimation();
        ApplyFacing(NetworkFacingLeft);
    }

    private Transform FindPlayerInRange()
    {
        Collider2D[] detectedPlayers =
            Physics2D.OverlapCircleAll(
                rb.position,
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

            PlayerHealth playerHealth =
                player.GetComponentInParent<PlayerHealth>();

            if (playerHealth == null || playerHealth.IsDowned)
                continue;

            Transform playerTransform = playerHealth.transform;

            Vector2 direction =
                (Vector2)playerTransform.position - rb.position;

            float distance = direction.magnitude;

            if (distance == 0f || distance > detectionRadius)
                continue;

            if (Vector2.Distance(homePosition, playerTransform.position)
                > maxCampDistance)
                continue;

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestPlayer = playerTransform;
            }
        }

        return nearestPlayer;
    }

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
            if (!IsBuildingValid(building))
                continue;

            float distance = Vector2.Distance(
                rb.position,
                building.transform.position
            );

            // Respect the miniboss's home leash.
            if (Vector2.Distance(
                homePosition,
                building.transform.position
            ) > maxCampDistance)
                continue;

            if (distance >= nearestDistance)
                continue;

            nearestDistance = distance;
            nearestBuilding = building;
        }

        return nearestBuilding;
    }

    private bool IsBuildingValid(BuildingHealth building)
    {
        if (building == null)
            return false;

        if (!building.HasSpawned)
            return false;

        if (!building.gameObject.activeInHierarchy)
            return false;

        return !building.IsDestroyed;
    }

    private void ChaseTarget()
    {
        if (target == null)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        PlayerHealth targetHealth =
            target.GetComponent<PlayerHealth>();

        if (targetHealth == null || targetHealth.IsDowned)
        {
            target = null;
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 difference =
            (Vector2)target.position - rb.position;

        float distance = difference.magnitude;

        if (distance <= stopDistance)
        {
            rb.linearVelocity = Vector2.zero;
            FaceDirection(difference);
            return;
        }

        Vector2 direction = difference.normalized;

        FaceDirection(direction);

        Vector2 nextPosition =
            rb.position +
            direction * moveSpeed * Time.fixedDeltaTime;

        if (Vector2.Distance(homePosition, nextPosition)
            > maxCampDistance)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        rb.linearVelocity = direction * moveSpeed;
    }

    private void ChaseBuilding()
    {
        if (!IsBuildingValid(buildingTarget))
        {
            buildingTarget = null;
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 difference =
            (Vector2)buildingTarget.transform.position - rb.position;

        float distance = difference.magnitude;

        if (distance <= stopDistance)
        {
            rb.linearVelocity = Vector2.zero;
            FaceDirection(difference);
            return;
        }

        Vector2 direction = difference.normalized;

        FaceDirection(direction);

        Vector2 nextPosition =
            rb.position +
            direction * moveSpeed * Time.fixedDeltaTime;

        if (Vector2.Distance(homePosition, nextPosition)
            > maxCampDistance)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        rb.linearVelocity = direction * moveSpeed;
    }

    private void ReturnHome()
    {
        Vector2 direction = homePosition - rb.position;

        float distance = direction.magnitude;

        if (distance <= returnDistance)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        direction.Normalize();

        FaceDirection(direction);

        rb.linearVelocity = direction * moveSpeed;
    }

    private void FaceDirection(Vector2 direction)
    {
        if (Mathf.Abs(direction.x) < 0.01f)
        {
            SetFacing(false);
            return;
        }

        SetFacing(direction.x < 0f);
    }

    private void SetFacing(bool faceLeft)
    {
        NetworkFacingLeft = faceLeft;
    }

    private void ApplyFacing(bool faceLeft)
    {
        if (spriteRenderer != null)
            spriteRenderer.flipX = faceLeft;

        if (visuals != null)
        {
            Vector3 position = originalVisualPosition;

            if (faceLeft &&
                spriteRenderer != null &&
                spriteRenderer.sprite != null)
            {
                float pixelsPerUnit =
                    spriteRenderer.sprite.pixelsPerUnit;

                if (pixelsPerUnit > 0f)
                {
                    float correction =
                        flippedVisualOffsetPixels / pixelsPerUnit;

                    correction *= Mathf.Abs(visuals.localScale.x);

                    position.x -= correction;
                }
            }

            visuals.localPosition = position;
        }

        if (minibossAttack != null)
            minibossAttack.SetFacing(faceLeft);
    }

    private void UpdateAnimation()
    {
        if (animator == null)
            return;

        animator.SetBool("IsMoving", NetworkIsMoving);
        animator.SetBool("IsAttacking", NetworkIsAttacking);
    }

    private IEnumerator IdleLooking()
    {
        while (true)
        {
            yield return new WaitForSeconds(
                Random.Range(minLookInterval, maxLookInterval)
            );

            if (HasStateAuthority &&
                target == null &&
                buildingTarget == null &&
                !NetworkIsAttacking &&
                rb.linearVelocity.sqrMagnitude < 0.01f &&
                Vector2.Distance(rb.position, homePosition)
                <= returnDistance)
            {
                SetFacing(Random.value > 0.5f);
            }
        }
    }

    public void SetAttacking(bool attacking)
    {
        if (!HasStateAuthority)
            return;

        NetworkIsAttacking = attacking;

        if (attacking)
        {
            NetworkIsMoving = false;
            rb.linearVelocity = Vector2.zero;
        }
    }

    public Transform GetTarget()
    {
        if (!HasStateAuthority)
            return null;

        return target;
    }

    public BuildingHealth GetBuildingTarget()
    {
        if (!HasStateAuthority)
            return null;

        return buildingTarget;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!HasStateAuthority || contactDamage <= 0)
            return;

        PlayerHealth playerHealth =
            other.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null || playerHealth.IsDowned)
            return;

        // Only the parent capsule causes body contact damage.
        if (!Physics2D.Distance(bodyCollider, other).isOverlapped)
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
                Runner, contactDamageInterval
            );
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        Gizmos.color = Color.red;

        Vector3 home = Application.isPlaying
            ? (Vector3)homePosition
            : transform.position;

        Gizmos.DrawWireSphere(home, maxCampDistance);
    }
}
