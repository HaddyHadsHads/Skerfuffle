
using Fusion;
using UnityEngine;

public class WeaponEquip : NetworkBehaviour
{
    [Header("Weapon Settings")]
    [SerializeField] private NetworkObject startingWeaponPrefab;

    private NetworkObject equippedWeapon;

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

    public void EquipWeapon(NetworkObject weaponPrefab)
    {
        if (!Object.HasStateAuthority)
            return;

        if (weaponPrefab == null)
        {
            Debug.LogError("Weapon prefab is missing!");
            return;
        }

        // Remove the previously equipped weapon.
        if (equippedWeapon != null && equippedWeapon.IsValid)
        {
            Runner.Despawn(equippedWeapon);
        }

        // Spawn the new weapon with the player's input authority.
        equippedWeapon = Runner.Spawn(
            weaponPrefab,
            transform.position,
            transform.rotation,
            Object.InputAuthority
        );

        if (equippedWeapon == null)
        {
            Debug.LogError("Failed to spawn weapon!");
            return;
        }

        // Attach the weapon to the arm connection.
        equippedWeapon.transform.SetParent(transform, false);
        equippedWeapon.transform.localScale = new Vector3(0.7f, 0.7f, 0.7f);

        Transform weaponConnection =
            equippedWeapon.transform.Find("WeaponConnection");

        if (weaponConnection == null)
        {
            Debug.LogError("WeaponConnection not found in weapon prefab!");
            Runner.Despawn(equippedWeapon);
            equippedWeapon = null;
            return;
        }

        // Align WeaponConnection with ArmConnection.
        Transform weaponTransform = equippedWeapon.transform;

        weaponTransform.localRotation =
            Quaternion.Inverse(weaponConnection.localRotation);

        weaponTransform.localPosition =
            -(weaponTransform.localRotation * weaponConnection.localPosition);

        Debug.Log("Equipped weapon: " + weaponPrefab.name);
    }
}
