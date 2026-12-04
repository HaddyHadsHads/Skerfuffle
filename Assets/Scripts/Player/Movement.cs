
using Fusion;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Movement : NetworkBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private SpriteRenderer playerSpriteRenderer;

    [Header("Class Appearance")]
    [SerializeField] private Sprite cowboySprite;
    [SerializeField] private Sprite nurseSprite;
    [SerializeField] private Sprite dynamicSprite;
    [SerializeField] private Sprite engineerSprite;

    private Rigidbody2D rb;
    private LobbyManager lobbyManager;
    private Vector2 moveInput;
    private PlayerHealth playerHealth;

    [Networked]
    private NetworkBool FacingLeft { get; set; }

    [Networked]
    public Vector2 NetworkAimDirection { get; private set; }

    [Networked]
    private NetworkButtons PreviousButtons { get; set; }

    [Networked]
    public PlayerClass SelectedClass { get; private set; }

    // Server-side pending offers for this player.
    public bool HasPendingCacheSelection => hasPendingCacheSelection;

    private WeaponCache pendingCache;
    private CacheWeaponData[] pendingWeaponOffers;
    private CachePassiveData[] pendingPassiveOffers;
    private MinionPassiveType[] pendingPassiveTypes;
    private bool hasPendingCacheSelection;

    private void Awake()
    {
        playerHealth = GetComponent<PlayerHealth>();
        rb = GetComponent<Rigidbody2D>();
    }

    public override void Spawned()
    {
        lobbyManager = FindObjectOfType<LobbyManager>();

        if (Object.HasStateAuthority)
            SelectedClass = PlayerClass.None;
    }

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority)
            return;

        if (playerHealth != null && playerHealth.IsDowned)
        {
            moveInput = Vector2.zero;
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (GetInput(out NetworkInputData inputData))
        {
            NetworkAimDirection = inputData.AimDirection;

            if (inputData.AimDirection.x > 0.01f)
                FacingLeft = false;
            else if (inputData.AimDirection.x < -0.01f)
                FacingLeft = true;

            moveInput = inputData.MoveDirection.normalized;

            NetworkButtons pressedButtons =
                inputData.Buttons.GetPressed(PreviousButtons);

            if (pressedButtons.IsSet((int)PlayerButtons.Interact))
            {
                if (!hasPendingCacheSelection)
                {
                    WeaponCache.TryPurchaseNearest(
                        transform,
                        Object.InputAuthority
                    );
                }
            }

            PreviousButtons = inputData.Buttons;
        }
        else
        {
            moveInput = Vector2.zero;
        }

        if (lobbyManager == null)
            return;

        if (lobbyManager.CurrentState != LobbyGameState.Playing)
            moveInput = Vector2.zero;
    }

    private void FixedUpdate()
    {
        if (Object == null || !Object.HasStateAuthority)
            return;

        if (lobbyManager == null ||
            lobbyManager.CurrentState != LobbyGameState.Playing)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        rb.linearVelocity = moveInput * moveSpeed;
        HandleMapWrapping();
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

    // Called by the local player's class-selection UI.
    public bool RequestClassSelection(PlayerClass selectedClass)
    {
        if (Object == null || !Object.IsValid)
            return false;

        if (!Object.HasInputAuthority)
            return false;

        if (lobbyManager == null)
            lobbyManager = FindObjectOfType<LobbyManager>();

        if (lobbyManager == null ||
            lobbyManager.CurrentState != LobbyGameState.Waiting)
            return false;

        // Host can process their own selection directly.
        if (Object.HasStateAuthority)
        {
            ApplyClassSelection(selectedClass);
        }
        else
        {
            RPC_RequestClassSelection(selectedClass);
        }

        return true;
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RPC_RequestClassSelection(
        PlayerClass selectedClass,
        RpcInfo info = default)
    {
        if (info.Source != Object.InputAuthority)
            return;

        ApplyClassSelection(selectedClass);
    }

    // Only State Authority can change the networked selection.
    private void ApplyClassSelection(PlayerClass selectedClass)
    {
        if (!Object.HasStateAuthority)
            return;

        if (lobbyManager == null)
            lobbyManager = FindObjectOfType<LobbyManager>();

        if (lobbyManager == null ||
            lobbyManager.CurrentState != LobbyGameState.Waiting)
        {
            Debug.LogWarning("Class selection rejected: Lobby is not waiting.");
            return;
        }

        if (selectedClass < PlayerClass.Cowboy ||
            (int)selectedClass > (int)PlayerClass.Engineer)
        {
            Debug.LogWarning("Invalid class selection!");
            return;
        }

        SelectedClass = selectedClass;

        // Apply class-specific maximum health.
        if (playerHealth != null)
        {
            int classMaxHealth = selectedClass switch
            {
                PlayerClass.Nurse => 36,
                _ => 40
            };

            playerHealth.SetMaxHealthForClass(classMaxHealth);
        }

        Debug.Log(
            "Player " + Object.InputAuthority +
            " selected class: " + selectedClass
        );
    }

    private Sprite GetClassSprite(PlayerClass selectedClass)
    {
        switch (selectedClass)
        {
            case PlayerClass.Cowboy:
                return cowboySprite;

            case PlayerClass.Nurse:
                return nurseSprite;

            case PlayerClass.Dynamic:
                return dynamicSprite;

            case PlayerClass.Engineer:
                return engineerSprite;

            default:
                return null;
        }
    }

    public override void Render()
    {
        if (playerSpriteRenderer == null)
            return;

        Sprite selectedSprite = GetClassSprite(SelectedClass);

        if (selectedSprite != null)
            playerSpriteRenderer.sprite = selectedSprite;

        playerSpriteRenderer.flipX = !FacingLeft;
    }

    // Called by WeaponCache on State Authority after a successful purchase.
    public bool BeginCacheSelection(
        WeaponCache cache,
        CacheWeaponData[] weapons,
        CachePassiveData[] passives,
        MinionPassiveType[] passiveTypes,
        int[] weaponIndices,
        int[] passiveIndices)
    {
        if (!HasStateAuthority || hasPendingCacheSelection)
            return false;

        if (cache == null ||
            weapons == null || weapons.Length != 3 ||
            passives == null || passives.Length != 3 ||
            passiveTypes == null || passiveTypes.Length != 3 ||
            weaponIndices == null || weaponIndices.Length != 3 ||
            passiveIndices == null || passiveIndices.Length != 3)
            return false;

        pendingCache = cache;
        pendingWeaponOffers = weapons;
        pendingPassiveOffers = passives;
        pendingPassiveTypes = passiveTypes;
        hasPendingCacheSelection = true;

        RPC_ShowCacheOffers(
            cache.CacheNetworkId,
            weaponIndices[0],
            weaponIndices[1],
            weaponIndices[2],
            passiveIndices[0],
            passiveIndices[1],
            passiveIndices[2]
        );

        return true;
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority)]
    private void RPC_ShowCacheOffers(
        NetworkId cacheId,
        int weapon0,
        int weapon1,
        int weapon2,
        int passive0,
        int passive1,
        int passive2)
    {
        WeaponCache cache =
            WeaponCache.FindCacheByNetworkId(cacheId);

        if (cache == null)
        {
            Debug.LogError(
                "Could not find the cache that generated the offers!"
            );
            return;
        }

        cache.DisplayOffers(
            weapon0,
            weapon1,
            weapon2,
            passive0,
            passive1,
            passive2,
            SelectCacheOption
        );
    }

    private void SelectCacheOption(int selectionIndex)
    {
        Debug.Log(
            "CLIENT: Selection callback triggered. Index: " +
            selectionIndex
        );

        if (Object.HasStateAuthority)
        {
            ProcessCacheSelection(selectionIndex);
            return;
        }

        RPC_SelectCacheOption(selectionIndex);

        Debug.Log("CLIENT: Selection RPC called.");
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RPC_SelectCacheOption(
        int selectionIndex,
        RpcInfo info = default)
    {
        Debug.Log(
            "HOST: Selection RPC received. Source: " +
            info.Source
        );

        if (!Object.HasStateAuthority)
            return;

        if (info.Source != Object.InputAuthority)
        {
            Debug.LogWarning("Selection rejected: Invalid RPC source.");
            return;
        }

        ProcessCacheSelection(selectionIndex);
    }

    private void ProcessCacheSelection(int selectionIndex)
    {
        if (!Object.HasStateAuthority)
            return;

        if (!hasPendingCacheSelection)
        {
            Debug.LogWarning("No pending cache selection!");
            return;
        }

        if (selectionIndex < 0 || selectionIndex >= 3)
        {
            Debug.LogWarning("Invalid cache selection index!");
            return;
        }

        CacheWeaponData selectedWeapon =
            pendingWeaponOffers[selectionIndex];

        MinionPassiveType selectedPassive =
            pendingPassiveTypes[selectionIndex];

        WeaponEquip weaponEquip = GetComponentInChildren<WeaponEquip>();

        if (weaponEquip == null)
        {
            Debug.LogError("Player is missing WeaponEquip!");
            ClearPendingSelection();
            return;
        }

        if (selectedWeapon == null ||
            selectedWeapon.weaponPrefab == null)
        {
            Debug.LogError("Selected weapon or prefab is missing!");
            ClearPendingSelection();
            return;
        }

        Debug.Log(
            "HOST: Equipping selected weapon: " +
            selectedWeapon.weaponName
        );

        weaponEquip.EquipWeapon(selectedWeapon.weaponPrefab);

        MinionManager minionManager =
            FindObjectOfType<MinionManager>();

        if (minionManager != null)
        {
            minionManager.AddPassive(selectedPassive);
        }
        else
        {
            Debug.LogError("MinionManager could not be found!");
        }

        Debug.Log(
            "Player " + Object.InputAuthority +
            " selected " + selectedWeapon.weaponName +
            " and passive " + selectedPassive
        );

        ClearPendingSelection();
    }

    private void ClearPendingSelection()
    {
        pendingCache = null;
        pendingWeaponOffers = null;
        pendingPassiveOffers = null;
        pendingPassiveTypes = null;
        hasPendingCacheSelection = false;
    }

    public float MoveSpeed
    {
        set { moveSpeed = value; }
        get { return moveSpeed; }
    }
}
