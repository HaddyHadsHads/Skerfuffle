
using System.Collections.Generic;
using Fusion;
using UnityEngine;

public class ClassAbilityController : NetworkBehaviour
{
    [Header("Ultimate Charge")]
    [Networked]
    public int UltimateCharge { get; private set; }

    [Header("Cowboy Passive")]
    [Networked]
    public int CowboyStacks { get; private set; }

    [Networked]
    private TickTimer CowboyStackTimer { get; set; }

    [SerializeField] private float cowboyStackDuration = 12f;
    [SerializeField] private int maxCowboyStacks = 25;
    [SerializeField] private float fireRateIncreasePerStack = 0.01f;

    [Header("Cowboy Ultimate")]
    [SerializeField] private float cowboyUltimateDuration = 1f;

    [Header("Cowboy Ultimate Visual")]
    [SerializeField] private GameObject cowboyUltHitboxPrefab;

    [Networked]
    private NetworkBool CowboyUltimateActive { get; set; }

    [Networked]
    private TickTimer CowboyUltimateTimer { get; set; }

    [Header("Dynamic Passive")]
    [SerializeField] private float dynamicAuraRadius = 5f;
    [SerializeField] private float dynamicMoveSpeedMultiplier = 1.2f;

    [Header("Dynamic Ultimate")]
    [SerializeField] private float dynamicUltimateDuration = 3.75f;
    [SerializeField] private float dynamicUltimatePullDuration = 2.75f;
    [SerializeField] private float dynamicUltimatePullRadius = 8f;
    [SerializeField] private float dynamicUltimatePullStrength = 8f;
    [SerializeField] private float dynamicUltimateSlowMultiplier = 0.6f;

    [Header("Dynamic Aura Visual")]
    [SerializeField] private GameObject dynamicAuraObject;

    [Networked]
    public NetworkBool IsDynamicUltimateActive { get; private set; }

    [Networked]
    public NetworkBool IsDynamicPullActive { get; private set; }

    public float DynamicUltimatePullRadius => dynamicUltimatePullRadius;

    public float DynamicUltimatePullStrength => dynamicUltimatePullStrength;

    public float DynamicUltimateSlowMultiplier => dynamicUltimateSlowMultiplier;

    [Networked]
    private TickTimer DynamicPullTimer { get; set; }

    [Networked]
    public NetworkBool IsDynamicDamageBoosted { get; private set; }

    [Networked]
    private TickTimer DynamicUltimateTimer { get; set; }

    private float originalMoveSpeed;

    private NetworkButtons previousUltimateButtons;

    private Movement movement;
    private Shooting shooting;
    private PlayerHealth playerHealth;
    private LobbyManager lobbyManager;

    private float originalFireRate;
    private bool hasOriginalFireRate;

    private int nextShotId;

    private readonly Dictionary<int, float> processedShots =
        new Dictionary<int, float>();

    private const float ShotRecordDuration = 5f;

    public int UltimateChargeRequired
    {
        get
        {
            if (movement == null) return 0;

            switch (movement.SelectedClass)
            {
                case PlayerClass.Cowboy: return 35;
                case PlayerClass.Nurse: return 20;
                case PlayerClass.Dynamic: return 15;
                case PlayerClass.Engineer: return 0;
                default: return 0;
            }
        }
    }

    public bool IsUltimateReady =>
        UltimateChargeRequired > 0 &&
        UltimateCharge >= UltimateChargeRequired;

    public override void Spawned()
    {
        movement = GetComponent<Movement>();
        playerHealth = GetComponent<PlayerHealth>();
        lobbyManager = FindObjectOfType<LobbyManager>();

        if (movement != null)
            originalMoveSpeed = movement.MoveSpeed;

        if (!HasStateAuthority)
            return;

        UpdateDynamicPassive();

        UltimateCharge = 0;
        CowboyStacks = 0;
        CowboyStackTimer = TickTimer.None;

        CowboyUltimateActive = false;
        CowboyUltimateTimer = TickTimer.None;

        IsDynamicUltimateActive = false;
        DynamicUltimateTimer = TickTimer.None;

        previousUltimateButtons = default;

        nextShotId = 0;
    }

    private void UpdateDynamicPassive()
    {
        if (movement == null)
            return;

        bool insideDynamicAura = false;

        foreach (PlayerRef player in Runner.ActivePlayers)
        {
            if (!Runner.TryGetPlayerObject(
                player, out NetworkObject playerObject))
                continue;

            if (playerObject == null || !playerObject.IsValid)
                continue;

            Movement dynamicMovement =
                playerObject.GetComponent<Movement>();

            if (dynamicMovement == null ||
                dynamicMovement.SelectedClass != PlayerClass.Dynamic)
                continue;

            float distance = Vector2.Distance(
                transform.position,
                playerObject.transform.position
            );

            ClassAbilityController dynamicController =
                playerObject.GetComponent<ClassAbilityController>();

            if (dynamicController == null)
                continue;

            if (distance <= dynamicController.dynamicAuraRadius)
            {
                insideDynamicAura = true;
                break;
            }
        }

        if (!insideDynamicAura)
        {
            movement.MoveSpeed = originalMoveSpeed;
            IsDynamicDamageBoosted = false;
            return;
        }

        Shooting currentShooting =
            GetComponentInChildren<Shooting>(true);

        bool attacking =
            currentShooting != null &&
            currentShooting.IsAttacking;

        if (attacking)
        {
            movement.MoveSpeed = originalMoveSpeed;
            IsDynamicDamageBoosted = true;
        }
        else
        {
            movement.MoveSpeed =
                originalMoveSpeed * dynamicMoveSpeedMultiplier;

            IsDynamicDamageBoosted = false;
        }
    }
    private void UpdateDynamicAuraVisual()
    {
        if (dynamicAuraObject == null)
            return;

        bool shouldShowAura =
            movement != null &&
            movement.SelectedClass == PlayerClass.Dynamic &&
            lobbyManager != null &&
            lobbyManager.IsSpawned &&
            lobbyManager.CurrentState == LobbyGameState.Playing;

        dynamicAuraObject.SetActive(shouldShowAura);
    }
    private void Update()
    {
        UpdateDynamicAuraVisual();
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority)
            return;

        UpdateDynamicPassive();

        UpdateCowboyUltimate();
        UpdateDynamicUltimate();

        // Expire all Cowboy passive stacks together.
        if (CowboyStacks > 0 &&
            CowboyStackTimer.Expired(Runner))
        {
            CowboyStacks = 0;
            CowboyStackTimer = TickTimer.None;

            ApplyCowboyFireRate();

            Debug.Log("Cowboy stacks expired.");
        }

        // Clean up old shot records.
        List<int> expiredShots = new List<int>();

        foreach (var entry in processedShots)
        {
            if (Time.time - entry.Value >= ShotRecordDuration)
                expiredShots.Add(entry.Key);
        }

        foreach (int shotId in expiredShots)
            processedShots.Remove(shotId);

        // Read ultimate input.
        if (GetInput(out NetworkInputData inputData))
        {
            NetworkButtons pressedButtons =
                inputData.Buttons.GetPressed(previousUltimateButtons);

            previousUltimateButtons = inputData.Buttons;

            if (pressedButtons.IsSet((int)PlayerButtons.Ultimate))
            {
                Debug.Log("ULTIMATE BUTTON PRESSED!");
                TryActivateUltimate();
            }
        }
    }

    private void TryActivateUltimate()
    {
        Debug.Log("CHECKING ULTIMATE ACTIVATION...");

        if (movement == null)
        {
            Debug.LogWarning("BLOCKED: Movement missing!");
            return;
        }

        if (lobbyManager == null)
            lobbyManager = FindObjectOfType<LobbyManager>();

        if (lobbyManager == null || !lobbyManager.IsSpawned)
        {
            Debug.LogWarning("BLOCKED: LobbyManager not ready!");
            return;
        }

        if (lobbyManager.CurrentState != LobbyGameState.Playing)
        {
            Debug.LogWarning("BLOCKED: Game isn't Playing!");
            return;
        }

        if (playerHealth != null && playerHealth.IsDowned)
        {
            Debug.LogWarning("BLOCKED: Player is downed!");
            return;
        }

        if (!IsUltimateReady)
        {
            Debug.LogWarning(
                "BLOCKED: Not enough charge! " +
                UltimateCharge + "/" + UltimateChargeRequired
            );
            return;
        }

        Debug.Log("ALL CHECKS PASSED! ACTIVATING!");

        switch (movement.SelectedClass)
        {
            case PlayerClass.Cowboy:
                ActivateCowboyUltimate();
                break;

            case PlayerClass.Dynamic:
                ActivateDynamicUltimate();
                break;

            default:
                Debug.LogWarning(
                    "This class doesn't have an ultimate implemented yet!"
                );
                break;
        }
    }

    private void ActivateCowboyUltimate()
    {
        if (cowboyUltHitboxPrefab == null)
        {
            Debug.LogError("Cowboy ultimate hitbox prefab is missing!");
            return;
        }

        // Find the currently equipped weapon's muzzle.
        Shooting currentShooting =
            GetComponentInChildren<Shooting>(true);

        if (currentShooting == null ||
            currentShooting.MuzzleConnection == null)
        {
            Debug.LogError("Cowboy ultimate: Gun muzzle not found!");
            return;
        }

        Transform muzzle = currentShooting.MuzzleConnection;

        // Consume ultimate charge.
        UltimateCharge = 0;

        CowboyUltimateActive = true;

        CowboyUltimateTimer = TickTimer.CreateFromSeconds(
            Runner,
            cowboyUltimateDuration
        );

        // Spawn the hitbox at the gun muzzle.
        Runner.Spawn(
            cowboyUltHitboxPrefab,
            muzzle.position,
            muzzle.rotation,
            onBeforeSpawned: (runner, spawnedObject) =>
            {
                CowboyUltHitbox hitbox =
                    spawnedObject.GetComponent<CowboyUltHitbox>();

                if (hitbox != null)
                {
                    hitbox.Initialize(
                        Object.InputAuthority,
                        cowboyUltimateDuration
                    );
                }
            }
        );

        Debug.Log("COWBOY ULTIMATE ACTIVATED FROM GUN MUZZLE!");
    }

    private void ActivateDynamicUltimate()
    {
        if (IsDynamicUltimateActive)
            return;

        UltimateCharge = 0;

        IsDynamicUltimateActive = true;
        IsDynamicPullActive = true;

        DynamicUltimateTimer = TickTimer.CreateFromSeconds(
            Runner,
            dynamicUltimateDuration
        );

        DynamicPullTimer = TickTimer.CreateFromSeconds(
            Runner,
            dynamicUltimatePullDuration
        );

        Debug.Log("DYNAMIC ULTIMATE ACTIVATED!");
    }

    private void UpdateDynamicUltimate()
    {
        if (!IsDynamicUltimateActive)
            return;

        if (lobbyManager == null)
            lobbyManager = FindObjectOfType<LobbyManager>();

        if (lobbyManager == null ||
            !lobbyManager.IsSpawned ||
            lobbyManager.CurrentState != LobbyGameState.Playing ||
            (playerHealth != null && playerHealth.IsDowned))
        {
            EndDynamicUltimate();
            return;
        }

        // Stop pulling and slowing after 2.75 seconds.
        if (IsDynamicPullActive &&
            DynamicPullTimer.Expired(Runner))
        {
            IsDynamicPullActive = false;

            Debug.Log("DYNAMIC ULTIMATE: PULL PHASE ENDED!");
        }

        // End the entire ultimate after 3.75 seconds.
        if (DynamicUltimateTimer.Expired(Runner))
        {
            EndDynamicUltimate();
        }
    }

    private void UpdateCowboyUltimate()
    {
        if (!CowboyUltimateActive)
            return;

        if (lobbyManager == null)
            lobbyManager = FindObjectOfType<LobbyManager>();

        if (lobbyManager == null ||
            !lobbyManager.IsSpawned ||
            lobbyManager.CurrentState != LobbyGameState.Playing ||
            (playerHealth != null && playerHealth.IsDowned))
        {
            EndCowboyUltimate();
            return;
        }

        if (CowboyUltimateTimer.Expired(Runner))
        {
            EndCowboyUltimate();
        }
    }

    private void EndCowboyUltimate()
    {
        CowboyUltimateActive = false;

        CowboyUltimateTimer = TickTimer.None;

        Debug.Log("COWBOY ULTIMATE ENDED!");
    }

    private void EndDynamicUltimate()
    {
        IsDynamicUltimateActive = false;
        IsDynamicPullActive = false;

        DynamicUltimateTimer = TickTimer.None;
        DynamicPullTimer = TickTimer.None;

        Debug.Log("DYNAMIC ULTIMATE ENDED!");
    }   

    public int GetNextShotId()
    {
        if (!HasStateAuthority)
            return -1;

        return ++nextShotId;
    }

    private void RefreshShootingReference()
    {
        Shooting newShooting =
            GetComponentInChildren<Shooting>(true);

        if (newShooting == shooting)
            return;

        shooting = newShooting;

        hasOriginalFireRate = false;

        if (shooting != null)
        {
            originalFireRate = shooting.FireRate;
            hasOriginalFireRate = true;

            Debug.Log(
                "NEW WEAPON FIRE RATE REGISTERED: " +
                originalFireRate
            );
        }
    }

    public void RegisterCowboyShotHit(int shotId)
    {
        if (!HasStateAuthority)
            return;

        if (movement == null ||
            movement.SelectedClass != PlayerClass.Cowboy)
            return;

        if (shotId < 0 || processedShots.ContainsKey(shotId))
            return;

        processedShots.Add(shotId, Time.time);

        if (CowboyStacks < maxCowboyStacks)
            CowboyStacks++;

        CowboyStackTimer = TickTimer.CreateFromSeconds(
            Runner,
            cowboyStackDuration
        );

        ApplyCowboyFireRate();

        Debug.Log(
            "COWBOY PASSIVE ACTIVATED! Stacks: " +
            CowboyStacks + "/" + maxCowboyStacks
        );
    }

    private void ApplyCowboyFireRate()
    {
        RefreshShootingReference();

        if (shooting == null)
        {
            Debug.LogWarning(
                "ClassAbilityController: Shooting component not found!"
            );
            return;
        }

        if (CowboyStacks <= 0)
        {
            if (hasOriginalFireRate)
                shooting.FireRate = originalFireRate;

            hasOriginalFireRate = false;

            Debug.Log("Cowboy fire rate restored.");
            return;
        }

        if (!hasOriginalFireRate)
        {
            originalFireRate = shooting.FireRate;
            hasOriginalFireRate = true;
        }

        float multiplier =
            1f + (CowboyStacks * fireRateIncreasePerStack);

        shooting.FireRate = originalFireRate / multiplier;

        Debug.Log(
            "COWBOY FIRE RATE UPDATED | Original: " +
            originalFireRate +
            " | Stacks: " + CowboyStacks +
            " | Current: " + shooting.FireRate
        );
    }

    public void AwardKillCharge()
    {
        if (!HasStateAuthority || movement == null)
            return;

        if (movement.SelectedClass == PlayerClass.Engineer ||
            movement.SelectedClass == PlayerClass.None)
            return;

        int requiredCharge = UltimateChargeRequired;

        if (requiredCharge <= 0)
            return;

        UltimateCharge = Mathf.Min(
            UltimateCharge + 1,
            requiredCharge
        );

        Debug.Log(
            "Ultimate charge: " +
            UltimateCharge + "/" + requiredCharge
        );
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = transform.position;
        center.z = 0f;

        // Draw the aura even when the player hasn't selected Dynamic yet.
        Gizmos.color = new Color(0f, 1f, 1f, 0.12f);
        Gizmos.DrawSphere(center, dynamicAuraRadius);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(center, dynamicAuraRadius);
    }

    public static void AwardNearbyKillCharge(
        NetworkRunner runner,
        Vector3 enemyPosition,
        float radius)
    {
        if (runner == null)
            return;

        float radiusSquared = radius * radius;

        foreach (PlayerRef player in runner.ActivePlayers)
        {
            if (!runner.TryGetPlayerObject(
                player, out NetworkObject playerObject))
                continue;

            if (playerObject == null || !playerObject.IsValid)
                continue;

            float distanceSquared =
                (playerObject.transform.position - enemyPosition).sqrMagnitude;

            if (distanceSquared > radiusSquared)
                continue;

            ClassAbilityController controller =
                playerObject.GetComponent<ClassAbilityController>();

            if (controller == null)
                continue;

            PlayerHealth health =
                playerObject.GetComponent<PlayerHealth>();

            if (health != null && health.IsDowned)
                continue;

            controller.AwardKillCharge();
        }
    }
}
