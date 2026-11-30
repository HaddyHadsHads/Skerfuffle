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
    [SerializeField] private GameObject playerVisuals;
    [SerializeField] private Sprite downedSprite;

    [Header("Damage Effects")]
    [SerializeField] private float invulnerabilityDuration = 0.67f;
    [SerializeField] private float damageFlashDuration = 0.12f;
    [SerializeField] private float blinkFrequency = 10f;

    [Header("Downed Settings")]
    [SerializeField] private PlayerAnimation playerAnimations;

    private int originalLayer;

    [Networked]
    private TickTimer InvulnerabilityTimer { get; set; }

    [Networked]
    private TickTimer DamageFlashTimer { get; set; }

    private Color originalColor;
    private Sprite originalSprite;

    private Transform[] childObjects;
    private bool[] originalChildStates;

    private bool downedVisualsApplied;

    public int MaxHealth => maxHealth;

    private void Awake()
    {
        originalLayer = gameObject.layer;

        if (playerRenderer != null)
        {
            originalColor = playerRenderer.color;
            originalSprite = playerRenderer.sprite;
        }

        int count = transform.childCount;

        childObjects = new Transform[count];
        originalChildStates = new bool[count];

        for (int i = 0; i < count; i++)
        {
            childObjects[i] = transform.GetChild(i);
            originalChildStates[i] =
                childObjects[i].gameObject.activeSelf;
        }
    }

    public override void Spawned()
    {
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

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_TakeDamage(int damage)
    {
        if (damage <= 0 || IsDowned)
            return;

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
        gameObject.layer = LayerMask.NameToLayer("Object");
        playerAnimations.enabled = false;
        downedVisualsApplied = true;

        playerRenderer.color = originalColor;

        if (downedSprite != null)
            playerRenderer.sprite = downedSprite;

        for (int i = 0; i < childObjects.Length; i++)
        {
            if (childObjects[i] == null)
                continue;

            if (playerVisuals != null &&
                childObjects[i].gameObject == playerVisuals)
                continue;

            childObjects[i].gameObject.SetActive(false);
        }
    }

    private void RestoreNormalVisuals()
    {
        playerAnimations.enabled = true;
        gameObject.layer = originalLayer;
        downedVisualsApplied = false;

        playerRenderer.sprite = originalSprite;
        playerRenderer.color = originalColor;

        for (int i = 0; i < childObjects.Length; i++)
        {
            if (childObjects[i] == null)
                continue;

            childObjects[i].gameObject.SetActive(
                originalChildStates[i]
            );
        }
    }
}
