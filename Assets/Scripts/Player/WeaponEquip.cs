
using Fusion;
using UnityEngine;

public class WeaponEquip : NetworkBehaviour
{
    [Header("Weapon Settings")]
    [SerializeField] private NetworkObject startingWeaponPrefab;

    private NetworkObject equippedWeapon;
    private bool monitorWeaponParent;

    public override void Spawned()
    {
        // Only the host should spawn the weapon.
        if (!Object.HasStateAuthority)
            return;

        if (startingWeaponPrefab == null)
        {
            Debug.LogWarning("No starting weapon assigned!");
            return;
        }

        EquipWeapon(startingWeaponPrefab);
    }

    public SpriteRenderer EquippedWeaponSprite
    {
        get
        {
            if (equippedWeapon == null || !equippedWeapon.IsValid)
                return null;

            return equippedWeapon.GetComponent<SpriteRenderer>();
        }
    }

    private void LateUpdate()
    {
        if (!monitorWeaponParent)
            return;

        if (equippedWeapon == null || !equippedWeapon.IsValid)
            return;

        if (equippedWeapon.transform.parent != transform)
        {
            Debug.LogError(
                "WEAPON DETACHED! Current parent: " +
                (equippedWeapon.transform.parent != null
                    ? equippedWeapon.transform.parent.name
                    : "NONE")
            );

            monitorWeaponParent = false;
        }
    }

    public void EquipWeapon(NetworkObject weaponPrefab)
    {
        if (!Object.HasStateAuthority)
            return;

        if (weaponPrefab == null)
        {
            Debug.LogError("Weapon prefab is missing!");
            return;
        }

        Debug.Log("WEAPONEQUIP: Requested weapon: " + weaponPrefab.name);

        // Remove the previously equipped weapon.
        if (equippedWeapon != null && equippedWeapon.IsValid)
        {
            Runner.Despawn(equippedWeapon);
        }

        monitorWeaponParent = false;

        // Spawn the weapon and assign its parent before Fusion initializes it.
        equippedWeapon = Runner.Spawn(
            weaponPrefab,
            transform.position,
            transform.rotation,
            Object.InputAuthority,
            onBeforeSpawned: (runner, spawnedWeapon) =>
            {
                spawnedWeapon.transform.SetParent(transform, false);
            }
        );

        Debug.Log(
    "WEAPON LOCAL POSITION: " + equippedWeapon.transform.localPosition +
    " | LOCAL ROTATION: " + equippedWeapon.transform.localEulerAngles
);

        if (equippedWeapon == null)
        {
            Debug.LogError("Failed to spawn weapon!");
            return;
        }

        equippedWeapon.transform.localScale =
            new Vector3(0.7f, 0.7f, 0.7f);

        monitorWeaponParent = true;

        Transform weaponConnection =
            equippedWeapon.transform.Find("WeaponConnection");

        if (weaponConnection == null)
        {
            Debug.LogError("WeaponConnection not found in weapon prefab!");
            Runner.Despawn(equippedWeapon);
            equippedWeapon = null;
            return;
        }

        Debug.Log(
    "WEAPON CONNECTION LOCAL POSITION: " +
    weaponConnection.localPosition +
    " | LOCAL ROTATION: " +
    weaponConnection.localEulerAngles
);

        Debug.Log(
            "ARM CONNECTION LOCAL POSITION: " +
            transform.localPosition +
            " | LOCAL ROTATION: " +
            transform.localEulerAngles
        );

        // Align WeaponConnection with ArmConnection.
        Transform weaponTransform = equippedWeapon.transform;

        weaponTransform.localRotation =
            Quaternion.Inverse(weaponConnection.localRotation);

        weaponTransform.localPosition =
            -(weaponTransform.localRotation * weaponConnection.localPosition);

        Debug.Log(
    "WEAPON AFTER ALIGNMENT - POSITION: " +
    weaponTransform.localPosition +
    " | ROTATION: " +
    weaponTransform.localEulerAngles
);

        // Match the starting weapon's default sprite orientation.
        SpriteRenderer weaponRenderer =
            equippedWeapon.GetComponent<SpriteRenderer>();

        if (weaponRenderer != null)
        {
            weaponRenderer.flipY = false;
        }

        Debug.Log("Equipped weapon: " + weaponPrefab.name);
    }
}
