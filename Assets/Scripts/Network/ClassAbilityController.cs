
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

    [Networked]
    public NetworkBool IsDynamicDamageBoosted { get; private set; }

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

        previousUltimateButtons = default;

        nextShotId = 0;
    }

    private void UpdateDynamicPassive()
    {
        if (movement == null)
            return;

        Debug.Log(
    "Player: " + Object.InputAuthority +
    " | Current Move Speed: " + movement.MoveSpeed
);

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

            Debug.Log(
                "DYNAMIC PASSIVE: DAMAGE BOOST ACTIVE | Player: " +
                Object.InputAuthority
            );
        }
        else
        {
            movement.MoveSpeed =
                originalMoveSpeed * dynamicMoveSpeedMultiplier;

            IsDynamicDamageBoosted = false;

            Debug.Log(
                "DYNAMIC PASSIVE: SPEED BOOST ACTIVE | Player: " +
                Object.InputAuthority
            );
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority)
            return;

        UpdateDynamicPassive();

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

        if (movement.SelectedClass != PlayerClass.Cowboy)
        {
            Debug.LogWarning("BLOCKED: Player isn't Cowboy!");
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

        ActivateCowboyUltimate();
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
