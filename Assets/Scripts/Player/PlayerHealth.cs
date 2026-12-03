using Fusion;
using UnityEngine;

public class PlayerHealth : NetworkBehaviour
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 40;

    [Networked]
    public int CurrentHealth { get; private set; }

    [Networked]
    public NetworkBool IsDowned { get; private set; }

    [Header("Visual References")]
    [SerializeField] private SpriteRenderer playerRenderer;
    [SerializeField] private GameObject arm;
    [SerializeField] private Sprite downedSprite;

    [Header("Damage Effects")]
    [SerializeField] private float invulnerabilityDuration = 0.67f;
    [SerializeField] private float damageFlashDuration = 0.12f;
    [SerializeField] private float blinkFrequency = 10f;

    [Header("Downed Settings")]
    [SerializeField] private PlayerAnimation playerAnimations;

    [Networked]
    private TickTimer InvulnerabilityTimer { get; set; }

    [Networked]
    private TickTimer DamageFlashTimer { get; set; }

    [Networked]
    private float HealingRemainder { get; set; }

    private ClassAbilityController classAbilityController;
    private Color originalColor;
    private Sprite originalSprite;

    private bool downedVisualsApplied;

    public int MaxHealth => maxHealth;

    private void Awake()
    {
        if (playerRenderer != null)
        {
            originalColor = playerRenderer.color;
            originalSprite = playerRenderer.sprite;
        }
    }

    public override void Spawned()
    {
        classAbilityController = GetComponent<ClassAbilityController>();

        if (!HasStateAuthority)
            return;

        CurrentHealth = maxHealth;
        IsDowned = false;
    }

    public void TakeDamage(int damage)
    {
        if (damage <= 0 || Object == null || !Object.IsValid)
            return;

        RPC_TakeDamage(damage);
    }
    public void HealFraction(float amount)
    {
        if (!HasStateAuthority || amount <= 0 || IsDowned)
            return;

        HealingRemainder += amount;

        int wholeHealing = Mathf.FloorToInt(HealingRemainder);

        if (wholeHealing <= 0)
            return;

        int actualHealing = Mathf.Min(
            wholeHealing,
            maxHealth - CurrentHealth
        );

        CurrentHealth += actualHealing;
        HealingRemainder -= wholeHealing;

        if (actualHealing > 0)
        {
            Debug.Log(
                name + " was healed for " + actualHealing +
                " HP! Current HP: " + CurrentHealth + "/" + maxHealth
            );
        }
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_TakeDamage(int damage)
    {
        if (damage <= 0 || IsDowned)
            return;

        // Dynamic ultimate protection.
        if (classAbilityController != null &&
            classAbilityController.IsDynamicUltimateActive)
        {
            return;
        }

        // Normal damage invulnerability.
        if (!InvulnerabilityTimer.ExpiredOrNotRunning(Runner))
            return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);

        InvulnerabilityTimer = TickTimer.CreateFromSeconds(
            Runner, invulnerabilityDuration
        );

        DamageFlashTimer = TickTimer.CreateFromSeconds(
            Runner, damageFlashDuration
        );

        if (CurrentHealth <= 0)
        {
            CurrentHealth = 0;
            IsDowned = true;
            Debug.Log($"{name} is downed!");
        }
    }

    public override void Render()
    {
        if (playerRenderer == null)
            return;

        if (IsDowned)
        {
            if (!downedVisualsApplied)
                ApplyDownedVisuals();

            return;
        }

        if (downedVisualsApplied)
            RestoreNormalVisuals();

        bool invulnerable =
            !InvulnerabilityTimer.ExpiredOrNotRunning(Runner);

        bool flashing =
            !DamageFlashTimer.ExpiredOrNotRunning(Runner);

        Color color = originalColor;

        if (flashing)
        {
            color = new Color(
                1f, 0.1f, 0.1f, originalColor.a
            );
        }

        if (invulnerable)
        {
            bool visible =
                Mathf.FloorToInt(Time.time * blinkFrequency) % 2 == 0;

            if (!visible)
                color.a = originalColor.a * 0.15f;
        }

        playerRenderer.color = color;
    }

    private void ApplyDownedVisuals()
    {
        downedVisualsApplied = true;

        playerAnimations.enabled = false;   
        arm.SetActive(false);

        playerRenderer.color = originalColor;

        if (downedSprite != null)
            playerRenderer.sprite = downedSprite;
    }

    private void RestoreNormalVisuals()
    {
        downedVisualsApplied = false;

        playerAnimations.enabled = true;
        arm.SetActive(true);

        playerRenderer.sprite = originalSprite;
        playerRenderer.color = originalColor;
    }
}
