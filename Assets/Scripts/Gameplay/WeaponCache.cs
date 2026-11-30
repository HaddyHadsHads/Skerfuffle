
using Fusion;
using TMPro;
using UnityEngine;

public class WeaponCache : MonoBehaviour
{
    [Header("Cache References")]
    [SerializeField] private CampgroundObjective owningObjective;
    [SerializeField] private TMP_Text priceText;

    [Header("Cache Appearance")]
    [SerializeField] private SpriteRenderer cacheSpriteRenderer;
    [SerializeField] private Sprite lockedCacheSprite;
    [SerializeField] private Sprite unlockedCacheSprite;

    [Header("Interaction")]
    [SerializeField] private float interactionRange = 2.5f;

    [Header("Available Weapons")]
    [SerializeField] private CacheWeaponData[] availableWeapons;

    [Header("Available Passives")]
    [SerializeField] private CachePassiveData[] availablePassives;

    [Header("Passive Type Mapping")]
    [SerializeField] private MinionPassiveType[] passiveTypes;

    private bool? previousUnlockedState;

    // Uses the existing campground NetworkObject to identify this cache.
    public NetworkId CacheNetworkId
    {
        get
        {
            if (owningObjective == null ||
                owningObjective.Object == null ||
                !owningObjective.Object.IsValid)
                return default;

            return owningObjective.Object.Id;
        }
    }

    private void Awake()
    {
        if (owningObjective == null)
            owningObjective = GetComponentInParent<CampgroundObjective>();

        if (priceText == null)
            priceText = GetComponentInChildren<TMP_Text>(true);

        if (cacheSpriteRenderer == null)
            cacheSpriteRenderer = GetComponent<SpriteRenderer>();

        if (priceText != null)
            priceText.gameObject.SetActive(false);
    }

    private void Update()
    {
        UpdateCacheAppearance();
        UpdatePricePrompt();
    }

    private void UpdateCacheAppearance()
    {
        if (owningObjective == null ||
            cacheSpriteRenderer == null)
            return;

        bool isUnlocked = owningObjective.CacheUnlocked;

        if (previousUnlockedState.HasValue &&
            previousUnlockedState.Value == isUnlocked)
            return;

        previousUnlockedState = isUnlocked;

        cacheSpriteRenderer.sprite = isUnlocked
            ? unlockedCacheSprite
            : lockedCacheSprite;
    }

    private void UpdatePricePrompt()
    {
        if (priceText == null || owningObjective == null)
        {
            HidePrompt();
            return;
        }

        if (!owningObjective.CacheUnlocked)
        {
            HidePrompt();
            return;
        }

        Movement localPlayer = FindLocalPlayer();

        if (localPlayer == null)
        {
            HidePrompt();
            return;
        }

        float distance = GetWrappedDistance(
            transform.position,
            localPlayer.transform.position
        );

        if (distance > interactionRange)
        {
            HidePrompt();
            return;
        }

        PlayerPoints points =
            localPlayer.GetComponent<PlayerPoints>();

        if (points == null)
        {
            HidePrompt();
            return;
        }

        priceText.gameObject.SetActive(true);
        priceText.text = owningObjective.CacheCost + " Points";

        priceText.color =
            points.Points >= owningObjective.CacheCost
                ? Color.yellow
                : Color.red;
    }

    private Movement FindLocalPlayer()
    {
        Movement[] players =
            FindObjectsByType<Movement>(
                FindObjectsSortMode.None
            );

        foreach (Movement player in players)
        {
            if (player == null || player.Object == null)
                continue;

            if (player.Object.HasInputAuthority)
                return player;
        }

        return null;
    }

    private void HidePrompt()
    {
        if (priceText != null)
            priceText.gameObject.SetActive(false);
    }

    public static bool TryPurchaseNearest(
        Transform playerTransform,
        PlayerRef playerRef)
    {
        WeaponCache[] caches =
            FindObjectsByType<WeaponCache>(
                FindObjectsSortMode.None
            );

        WeaponCache nearestCache = null;
        float nearestDistance = float.MaxValue;

        foreach (WeaponCache cache in caches)
        {
            if (cache == null ||
                cache.owningObjective == null ||
                !cache.owningObjective.CacheUnlocked)
                continue;

            float distance = GetWrappedDistance(
                playerTransform.position,
                cache.transform.position
            );

            if (distance > cache.interactionRange)
                continue;

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestCache = cache;
            }
        }

        if (nearestCache == null)
            return false;

        return nearestCache.TryPurchase(playerRef);
    }

    private bool TryPurchase(PlayerRef playerRef)
    {
        if (owningObjective == null ||
            owningObjective.Object == null ||
            !owningObjective.Object.IsValid ||
            !owningObjective.HasStateAuthority ||
            !owningObjective.CacheUnlocked)
            return false;

        NetworkRunner runner = owningObjective.Runner;

        if (runner == null)
            return false;

        if (!runner.TryGetPlayerObject(
            playerRef,
            out NetworkObject playerObject))
            return false;

        if (playerObject == null || !playerObject.IsValid)
            return false;

        float distance = GetWrappedDistance(
            transform.position,
            playerObject.transform.position
        );

        if (distance > interactionRange)
            return false;

        PlayerPoints playerPoints =
            playerObject.GetComponent<PlayerPoints>();

        Movement movement =
            playerObject.GetComponent<Movement>();

        if (playerPoints == null || movement == null)
            return false;

        if (movement.HasPendingCacheSelection)
            return false;

        if (availableWeapons == null ||
            availableWeapons.Length == 0 ||
            availablePassives == null ||
            availablePassives.Length == 0 ||
            passiveTypes == null ||
            passiveTypes.Length != availablePassives.Length)
        {
            Debug.LogError(
                "WeaponCache has missing or incorrectly configured weapon/passive data!"
            );
            return false;
        }

        // Generate all three offers before deducting points.
        CacheWeaponData[] offeredWeapons =
            new CacheWeaponData[3];

        CachePassiveData[] offeredPassives =
            new CachePassiveData[3];

        MinionPassiveType[] offeredPassiveTypes =
            new MinionPassiveType[3];

        int[] weaponIndices = new int[3];
        int[] passiveIndices = new int[3];

        for (int i = 0; i < 3; i++)
        {
            int weaponIndex = GetRandomWeaponIndex();
            int passiveIndex =
                Random.Range(0, availablePassives.Length);

            if (weaponIndex < 0 ||
                availablePassives[passiveIndex] == null)
            {
                Debug.LogError(
                    "WeaponCache contains invalid weapon or passive entries!"
                );
                return false;
            }

            weaponIndices[i] = weaponIndex;
            passiveIndices[i] = passiveIndex;

            offeredWeapons[i] = availableWeapons[weaponIndex];
            offeredPassives[i] = availablePassives[passiveIndex];
            offeredPassiveTypes[i] = passiveTypes[passiveIndex];
        }

        if (playerPoints.Points < owningObjective.CacheCost)
        {
            Debug.Log(
                "Player does not have enough points for this cache."
            );
            return false;
        }

        if (!playerPoints.TrySpendPoints(owningObjective.CacheCost))
            return false;

        bool selectionStarted = movement.BeginCacheSelection(
            this,
            offeredWeapons,
            offeredPassives,
            offeredPassiveTypes,
            weaponIndices,
            passiveIndices
        );

        if (!selectionStarted)
        {
            Debug.LogError(
                "Could not start weapon cache selection!"
            );
            return false;
        }

        Debug.Log(
            "Player " + playerRef +
            " purchased from a weapon cache for " +
            owningObjective.CacheCost + " points."
        );

        return true;
    }

    private int GetRandomWeaponIndex()
    {
        float totalWeight = 0f;

        for (int i = 0; i < availableWeapons.Length; i++)
        {
            CacheWeaponData weapon = availableWeapons[i];

            if (weapon == null ||
                weapon.weaponPrefab == null)
                continue;

            totalWeight += Mathf.Max(0f, weapon.rarityWeight);
        }

        if (totalWeight <= 0f)
        {
            for (int i = 0; i < availableWeapons.Length; i++)
            {
                CacheWeaponData weapon = availableWeapons[i];

                if (weapon != null &&
                    weapon.weaponPrefab != null)
                    return i;
            }

            return -1;
        }

        float randomWeight = Random.Range(0f, totalWeight);

        for (int i = 0; i < availableWeapons.Length; i++)
        {
            CacheWeaponData weapon = availableWeapons[i];

            if (weapon == null ||
                weapon.weaponPrefab == null)
                continue;

            randomWeight -= Mathf.Max(0f, weapon.rarityWeight);

            if (randomWeight <= 0f)
                return i;
        }

        return -1;
    }

    // Called by the targeted RPC on the purchasing player's client.
    public void DisplayOffers(
        int weapon0,
        int weapon1,
        int weapon2,
        int passive0,
        int passive1,
        int passive2,
        System.Action<int> onSelected)
    {
        int[] weaponIndices =
        {
            weapon0, weapon1, weapon2
        };

        int[] passiveIndices =
        {
            passive0, passive1, passive2
        };

        CacheWeaponData[] weapons =
            new CacheWeaponData[3];

        CachePassiveData[] passives =
            new CachePassiveData[3];

        for (int i = 0; i < 3; i++)
        {
            if (weaponIndices[i] < 0 ||
                weaponIndices[i] >= availableWeapons.Length ||
                passiveIndices[i] < 0 ||
                passiveIndices[i] >= availablePassives.Length)
            {
                Debug.LogError("Received invalid cache offer indices!");
                return;
            }

            weapons[i] = availableWeapons[weaponIndices[i]];
            passives[i] = availablePassives[passiveIndices[i]];

            if (weapons[i] == null || passives[i] == null)
            {
                Debug.LogError("Cache offer data is missing!");
                return;
            }
        }

        WeaponSelectionUI selectionUI =
            FindFirstObjectByType<WeaponSelectionUI>();

        if (selectionUI == null)
        {
            Debug.LogError("WeaponSelectionUI could not be found!");
            return;
        }

        selectionUI.DisplayOptions(
            weapons,
            passives,
            onSelected
        );
    }

    public static WeaponCache FindCacheByNetworkId(NetworkId id)
    {
        WeaponCache[] caches =
            FindObjectsByType<WeaponCache>(
                FindObjectsSortMode.None
            );

        foreach (WeaponCache cache in caches)
        {
            if (cache == null ||
                cache.owningObjective == null ||
                cache.owningObjective.Object == null ||
                !cache.owningObjective.Object.IsValid)
                continue;

            if (cache.owningObjective.Object.Id == id)
                return cache;
        }

        return null;
    }

    private static float GetWrappedDistance(
        Vector2 a,
        Vector2 b)
    {
        MapWrapManager map = MapWrapManager.Instance;

        if (map == null)
            return Vector2.Distance(a, b);

        float width = map.Right - map.Left;
        float height = map.Top - map.Bottom;

        float dx = Mathf.Abs(a.x - b.x) % width;
        float dy = Mathf.Abs(a.y - b.y) % height;

        dx = Mathf.Min(dx, width - dx);
        dy = Mathf.Min(dy, height - dy);

        return new Vector2(dx, dy).magnitude;
    }
}
