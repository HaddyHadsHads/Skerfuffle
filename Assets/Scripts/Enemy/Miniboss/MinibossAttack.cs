using System.Collections;
using Fusion;
using UnityEngine;

public class MinibossAttack : NetworkBehaviour
{
    [Header("Attack Settings")]
    [SerializeField] private float attackCooldown = 2.5f;

    [Header("Attack References")]
    [SerializeField] private SpriteRenderer warningRenderer;
    [SerializeField] private SpriteRenderer shockwaveRenderer;
    [SerializeField] private CircleCollider2D damageCollider;

    [Header("Shockwave")]
    [SerializeField] private float shockwaveFadeDuration = 0.4f;

    [Header("Rubble Burst")]
    [SerializeField] private NetworkObject rubblePrefab;
    [SerializeField] private int projectileCount = 12;
    [SerializeField] private float projectileSpeed = 4f;
    [SerializeField] private float projectileLifetime = 2f;

    private MinibossAI minibossAI;
    private Transform bossRoot;

    private bool isAttacking;
    private bool damageActive;
    private bool originalEffectPositionCached;

    private float nextAttackTime;

    private Vector3 originalEffectPosition;
    private Color originalShockwaveColor;

    private Coroutine shockwaveFadeCoroutine;

    public bool IsDamageActive => damageActive;

    private void Awake()
    {
        minibossAI = GetComponentInParent<MinibossAI>();

        if (minibossAI != null)
            bossRoot = minibossAI.transform;

        CacheEffectPosition();

        if (shockwaveRenderer != null)
            originalShockwaveColor = shockwaveRenderer.color;

        if (warningRenderer != null)
            warningRenderer.enabled = false;

        if (shockwaveRenderer != null)
            shockwaveRenderer.enabled = false;

        if (damageCollider != null)
        {
            damageCollider.isTrigger = true;
            damageCollider.enabled = true;
        }
    }

    private void CacheEffectPosition()
    {
        if (shockwaveRenderer == null ||
            originalEffectPositionCached)
            return;

        originalEffectPosition =
            shockwaveRenderer.transform.localPosition;

        originalEffectPositionCached = true;
    }

    public void SetFacing(bool faceLeft)
    {
        CacheEffectPosition();

        if (shockwaveRenderer == null)
            return;

        Vector3 position = originalEffectPosition;

        position.x = Mathf.Abs(originalEffectPosition.x) *
                     (faceLeft ? -1f : 1f);

        shockwaveRenderer.transform.localPosition = position;
    }

    private void Update()
    {
        if (!HasStateAuthority ||
            minibossAI == null ||
            damageCollider == null ||
            isAttacking)
            return;

        if (Time.time < nextAttackTime)
            return;

        Collider2D targetCollider = null;

        // Players have priority.
        Transform target = minibossAI.GetTarget();

        if (target != null && target.gameObject.activeInHierarchy)
        {
            PlayerHealth targetHealth =
                target.GetComponent<PlayerHealth>();

            if (targetHealth != null && !targetHealth.IsDowned)
            {
                targetCollider = target.GetComponent<Collider2D>();

                if (targetCollider == null)
                {
                    targetCollider =
                        target.GetComponentInChildren<Collider2D>();
                }
            }
        }
        else
        {
            // No player target: check for a building.
            BuildingHealth building =
                minibossAI.GetBuildingTarget();

            if (building != null && !building.IsDestroyed)
            {
                Collider2D[] colliders =
                    building.GetComponentsInChildren<Collider2D>();

                foreach (Collider2D buildingCollider in colliders)
                {
                    if (buildingCollider == null ||
                        !buildingCollider.enabled ||
                        buildingCollider.isTrigger)
                        continue;

                    targetCollider = buildingCollider;
                    break;
                }
            }
        }

        if (targetCollider == null)
            return;

        ColliderDistance2D overlap =
            Physics2D.Distance(damageCollider, targetCollider);

        if (overlap.isOverlapped)
            StartAttack();
    }

    private void StartAttack()
    {
        if (!HasStateAuthority || isAttacking)
            return;

        isAttacking = true;
        damageActive = false;

        minibossAI.SetAttacking(true);
    }

    // ANIMATION EVENT: Frame 1
    public void SpawnWarning()
    {
        if (warningRenderer != null)
            warningRenderer.enabled = true;

        damageActive = false;

        MinibossDamageHitbox hitbox =
            damageCollider.GetComponent<MinibossDamageHitbox>();

        if (hitbox != null)
            hitbox.ResetHitPlayers();
    }

    // ANIMATION EVENT: Frame 47
    public void AttackImpact()
    {
        if (warningRenderer != null)
            warningRenderer.enabled = false;

        damageActive = true;

        if (shockwaveRenderer != null)
        {
            shockwaveRenderer.color = originalShockwaveColor;
            shockwaveRenderer.enabled = true;

            if (shockwaveFadeCoroutine != null)
                StopCoroutine(shockwaveFadeCoroutine);

            shockwaveFadeCoroutine =
                StartCoroutine(FadeShockwave());
        }

        if (HasStateAuthority)
            SpawnRubbleBurst();
    }

    // ANIMATION EVENT: Your chosen damage-ending frame
    public void EndDamageWindow()
    {
        damageActive = false;
    }

    // ANIMATION EVENT: Frame 80
    public void EndAttack()
    {
        damageActive = false;

        if (shockwaveFadeCoroutine != null)
        {
            StopCoroutine(shockwaveFadeCoroutine);
            shockwaveFadeCoroutine = null;
        }

        if (shockwaveRenderer != null)
        {
            shockwaveRenderer.enabled = false;
            shockwaveRenderer.color = originalShockwaveColor;
        }

        if (HasStateAuthority)
        {
            isAttacking = false;
            nextAttackTime = Time.time + attackCooldown;

            if (minibossAI != null)
                minibossAI.SetAttacking(false);
        }
    }

    private IEnumerator FadeShockwave()
    {
        if (shockwaveRenderer == null)
            yield break;

        float elapsed = 0f;

        while (elapsed < shockwaveFadeDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(
                elapsed / shockwaveFadeDuration
            );

            Color color = originalShockwaveColor;
            color.a = originalShockwaveColor.a * (1f - progress);

            shockwaveRenderer.color = color;

            yield return null;
        }

        shockwaveRenderer.enabled = false;
        shockwaveRenderer.color = originalShockwaveColor;

        shockwaveFadeCoroutine = null;
    }

    private void SpawnRubbleBurst()
    {
        if (!HasStateAuthority ||
            rubblePrefab == null ||
            projectileCount <= 0 ||
            bossRoot == null)
            return;

        if (Runner == null || !Runner.IsRunning)
            return;

        Vector3 spawnPosition = shockwaveRenderer != null
            ? shockwaveRenderer.transform.position
            : bossRoot.position;

        for (int i = 0; i < projectileCount; i++)
        {
            float angle = i * (360f / projectileCount);
            float radians = angle * Mathf.Deg2Rad;

            Vector2 direction = new Vector2(
                Mathf.Cos(radians),
                Mathf.Sin(radians)
            );

            Runner.Spawn(
                rubblePrefab,
                spawnPosition,
                Quaternion.identity,
                onBeforeSpawned: (runner, spawnedObject) =>
                {
                    RubbleProjectile projectile =
                        spawnedObject.GetComponent<RubbleProjectile>();

                    if (projectile != null)
                    {
                        projectile.Launch(
                            direction,
                            projectileSpeed,
                            projectileLifetime
                        );
                    }
                }
            );
        }
    }
}
