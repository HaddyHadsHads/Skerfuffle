
using Fusion;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MinionAI : NetworkBehaviour
{
    private enum MinionState
    {
        Wandering,
        Following,
        Chasing,
        Attacking
    }

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 2.5f;
    [SerializeField] private float returnDistance = 5f;
    [SerializeField] private float wanderRadius = 3f;
    [SerializeField] private float wanderArrivalDistance = 0.3f;
    [SerializeField] private float minWanderWait = 1f;
    [SerializeField] private float maxWanderWait = 3f;

    [Header("Enemy Detection")]
    [SerializeField] private float detectionRadius = 5f;

    private Rigidbody2D rb;
    private MinionStats stats;
    private Movement leader;

    private DummyEnemy target;

    private MinionState currentState = MinionState.Wandering;

    private Vector2 wanderDestination;
    private float wanderTimer;
    private float attackTimer;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        stats = GetComponent<MinionStats>();
    }

    public override void Spawned()
    {
        if (!HasStateAuthority)
            return;

        currentState = MinionState.Wandering;
        PickWanderDestination();
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority)
            return;

        attackTimer -= Runner.DeltaTime;

        if (leader == null)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        // Find an enemy if we don't currently have a valid target.
        if (!IsTargetValid(target))
        {
            target = FindNearestEnemy();
        }

        if (target != null)
        {
            UpdateCombat();
        }
        else
        {
            UpdateWandering();
        }
    }

    public void SetLeader(Movement newLeader)
    {
        if (!HasStateAuthority)
            return;

        leader = newLeader;

        // Choose a new wander point around the new leader.
        PickWanderDestination();
    }

    private void UpdateWandering()
    {
        Vector2 leaderPosition = leader.transform.position;
        Vector2 currentPosition = rb.position;

        float distanceToLeader =
            Vector2.Distance(currentPosition, leaderPosition);

        // If too far away, waddle back to the leader.
        if (distanceToLeader > returnDistance)
        {
            currentState = MinionState.Following;

            MoveTowards(leaderPosition);
            return;
        }

        // Keep wander destinations close to the leader.
        if (Vector2.Distance(
                wanderDestination,
                leaderPosition) > wanderRadius)
        {
            PickWanderDestination();
        }

        wanderTimer -= Runner.DeltaTime;

        float distanceToDestination =
            Vector2.Distance(currentPosition, wanderDestination);

        if (distanceToDestination <= wanderArrivalDistance)
        {
            rb.linearVelocity = Vector2.zero;

            if (wanderTimer <= 0f)
            {
                PickWanderDestination();
            }

            return;
        }

        currentState = MinionState.Wandering;
        MoveTowards(wanderDestination);
    }

    private void PickWanderDestination()
    {
        if (leader == null)
            return;

        Vector2 leaderPosition = leader.transform.position;

        Vector2 randomOffset =
            Random.insideUnitCircle * wanderRadius;

        wanderDestination = leaderPosition + randomOffset;

        wanderTimer = Random.Range(
            minWanderWait,
            maxWanderWait
        );
    }

    private void MoveTowards(Vector2 destination)
    {
        Vector2 direction = destination - rb.position;

        if (direction.sqrMagnitude <= 0.01f)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        rb.linearVelocity = direction.normalized * moveSpeed;
    }

    private void UpdateCombat()
    {
        float distance = Vector2.Distance(
            rb.position,
            target.transform.position
        );

        if (distance > stats.AttackRange)
        {
            currentState = MinionState.Chasing;

            MoveTowards(target.transform.position);
        }
        else
        {
            currentState = MinionState.Attacking;
            rb.linearVelocity = Vector2.zero;

            if (attackTimer <= 0f)
            {
                Attack();
                attackTimer = stats.AttackCooldown;
            }
        }
    }

    private DummyEnemy FindNearestEnemy()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            rb.position,
            detectionRadius
        );

        DummyEnemy nearestEnemy = null;
        float nearestDistance = float.MaxValue;

        foreach (Collider2D hit in hits)
        {
            DummyEnemy enemy =
                hit.GetComponentInParent<DummyEnemy>();

            if (!IsTargetValid(enemy))
                continue;

            float distance = Vector2.Distance(
                rb.position,
                enemy.transform.position
            );

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestEnemy = enemy;
            }
        }

        return nearestEnemy;
    }

    private bool IsTargetValid(DummyEnemy enemy)
    {
        if (enemy == null)
            return false;

        if (enemy.Object == null || !enemy.Object.IsValid)
            return false;

        if (enemy.CurrentHealth <= 0)
            return false;

        if (enemy.IsFlying)
            return false;

        return true;
    }

    private void Attack()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            rb.position,
            stats.AttackRange
        );

        // Prevent hitting the same enemy more than once
        // if it has multiple colliders.
        HashSet<DummyEnemy> hitEnemies =
            new HashSet<DummyEnemy>();

        int targetsHit = 0;

        foreach (Collider2D hit in hits)
        {
            DummyEnemy enemy =
                hit.GetComponentInParent<DummyEnemy>();

            if (!IsTargetValid(enemy))
                continue;

            if (hitEnemies.Contains(enemy))
                continue;

            hitEnemies.Add(enemy);

            enemy.TakeDamage(
                PlayerRef.None,
                stats.AttackDamage
            );

            targetsHit++;

            if (targetsHit >= stats.MaxTargetsPerAttack)
                break;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(
            transform.position,
            detectionRadius
        );

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(
            transform.position,
            returnDistance
        );

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(
            transform.position,
            wanderRadius
        );

        MinionStats currentStats =
            GetComponent<MinionStats>();

        if (currentStats != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(
                transform.position,
                currentStats.AttackRange
            );
        }
    }
}
