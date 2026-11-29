using System.Collections;
using UnityEngine;

public class BossAttack : MonoBehaviour
{
    [Header("Attack References")]
    [SerializeField] private SpriteRenderer warningRenderer;
    [SerializeField] private SpriteRenderer shockwaveRenderer;
    [SerializeField] private CircleCollider2D damageCollider;

    [Header("Shockwave")]
    [SerializeField] private float shockwaveFadeDuration = 0.4f;

    private BossAI bossAI;

    private bool damageActive;

    private Color originalShockwaveColor;
    private Coroutine shockwaveFadeCoroutine;

    public bool IsDamageActive => damageActive;

    private void Awake()
    {
        bossAI = GetComponentInParent<BossAI>();

        if (shockwaveRenderer != null)
            originalShockwaveColor = shockwaveRenderer.color;

        if (warningRenderer != null)
            warningRenderer.enabled = false;

        if (shockwaveRenderer != null)
            shockwaveRenderer.enabled = false;

        if (damageCollider != null)
        {
            damageCollider.isTrigger = true;
            damageCollider.enabled = false;
        }
    }

    // ANIMATION EVENT: When the melee attack begins.
    public void SpawnWarning()
    {
        if (warningRenderer != null)
            warningRenderer.enabled = true;

        damageActive = false;
    }

    // ANIMATION EVENT: When the slam impacts.
    public void AttackImpact()
    {
        if (damageCollider != null)
            damageCollider.enabled = true;
        if (warningRenderer != null)
            warningRenderer.enabled = false;

        damageActive = bossAI != null && bossAI.HasStateAuthority;

        if (shockwaveRenderer != null)
        {
            shockwaveRenderer.color = originalShockwaveColor;
            shockwaveRenderer.enabled = true;

            if (shockwaveFadeCoroutine != null)
                StopCoroutine(shockwaveFadeCoroutine);

            shockwaveFadeCoroutine =
                StartCoroutine(FadeShockwave());
        }
    }

    // ANIMATION EVENT: When the damage window ends.
    public void EndDamageWindow()
    {
        damageActive = false;
        if (damageCollider != null)
        damageCollider.enabled = false;
    }

    // ANIMATION EVENT: Begin continuous clockwise spiral emission.
    public void StartSpiral()
    {
        if (bossAI != null)
            bossAI.StartSpiral();
    }

    // ANIMATION EVENT: Stop continuous spiral emission.
    public void StopSpiral()
    {
        if (bossAI != null)
            bossAI.StopSpiral();
    }

    // ANIMATION EVENT: At the end of the melee animation.
    public void EndAttack()
    {
        damageActive = false;

        if (warningRenderer != null)
            warningRenderer.enabled = false;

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

        if (bossAI != null)
        {
            bossAI.StopSpiral();
            bossAI.EndMeleeAttack();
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

    private void OnDisable()
    {
        if (shockwaveFadeCoroutine != null)
        {
            StopCoroutine(shockwaveFadeCoroutine);
            shockwaveFadeCoroutine = null;
        }

        damageActive = false;
    }
}
