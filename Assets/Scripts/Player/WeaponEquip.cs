
using Fusion;
using UnityEngine;

public class WeaponEquip : NetworkBehaviour
{
    [Header("Weapon Settings")]
    [SerializeField] private NetworkObject startingWeaponPrefab;

    [Header("Weapon Attachment")]
    [SerializeField] private float weaponYOffset = -0.12f;
    [SerializeField] private Vector3 weaponScale = new Vector3(0.7f, 0.7f, 0.7f);

    private NetworkObject equippedWeapon;
    private Transform weaponConnection;
    private bool monitorWeaponParent;

    public override void Spawned()
    {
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
        if (equippedWeapon == null || !equippedWeapon.IsValid)
            return;

        if (monitorWeaponParent && equippedWeapon.transform.parent != transform)
        {
            Debug.LogError("WEAPON DETACHED FROM ARM CONNECTION!");

            monitorWeaponParent = false;
            return;
        }

        if (weaponConnection == null)
            return;

        UpdateWeaponAttachment();
    }

    private void UpdateWeaponAttachment()
    {
        Transform weaponTransform = equippedWeapon.transform;

        // Keep the weapon at the configured scale.
        weaponTransform.localScale = weaponScale;

        // Invert the connection's rotation to align it with the arm.
        weaponTransform.localRotation =
            Quaternion.Inverse(weaponConnection.localRotation);

        // Position the weapon so its connection aligns with the arm.
        Vector3 connectionOffset =
            Vector3.Scale(weaponScale, weaponConnection.localPosition);

        Vector3 alignedPosition =
            -(weaponTransform.localRotation * connectionOffset);

        // Allow vertical adjustment through the Inspector.
        alignedPosition.y += weaponYOffset;

        weaponTransform.localPosition = alignedPosition;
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

        if (equippedWeapon != null && equippedWeapon.IsValid)
        {
            Runner.Despawn(equippedWeapon);
            equippedWeapon = null;
        }

        weaponConnection = null;
        monitorWeaponParent = false;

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

        if (equippedWeapon == null)
        {
            Debug.LogError("Failed to spawn weapon!");
            return;
        }

        weaponConnection =
            equippedWeapon.transform.Find("WeaponConnection");

        if (weaponConnection == null)
        {
            Debug.LogError("WeaponConnection not found in weapon prefab!");

            Runner.Despawn(equippedWeapon);
            equippedWeapon = null;
            return;
        }

        UpdateWeaponAttachment();

        monitorWeaponParent = true;

        Debug.Log(
            "WEAPON EQUIPPED: " + weaponPrefab.name +
            " | CONNECTION POSITION: " + weaponConnection.localPosition +
            " | CONNECTION ROTATION: " + weaponConnection.localEulerAngles +
            " | WEAPON POSITION: " + equippedWeapon.transform.localPosition +
            " | WEAPON ROTATION: " + equippedWeapon.transform.localEulerAngles
        );
    }
}
