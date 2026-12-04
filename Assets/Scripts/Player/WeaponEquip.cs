
using Fusion;
using UnityEngine;

public class WeaponEquip : NetworkBehaviour
{
    [Header("Weapon Settings")]
    [SerializeField] private NetworkObject startingWeaponPrefab;

    [Header("Weapon Attachment")]
    [SerializeField] private float weaponYOffset = -0.12f;
    [SerializeField]
    private Vector3 weaponScale =
        new Vector3(0.7f, 0.7f, 0.7f);

    private NetworkObject equippedWeapon;
    private Transform weaponConnection;

    private string equippedWeaponName;

    public string EquippedWeaponName => equippedWeaponName;
    public Transform ArmConnection => transform;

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
            if (equippedWeapon == null ||
                !equippedWeapon.IsValid)
                return null;

            return equippedWeapon.GetComponent<SpriteRenderer>();
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority)
            return;

        if (equippedWeapon == null ||
            !equippedWeapon.IsValid)
            return;

        if (equippedWeapon.transform.parent != transform)
        {
            Debug.LogError(
                "WEAPON DETACHED FROM ARM CONNECTION!"
            );

            return;
        }

        if (weaponConnection == null)
            return;

        UpdateWeaponAttachment();
    }

    private void UpdateWeaponAttachment()
    {
        Transform weaponTransform = equippedWeapon.transform;

        weaponTransform.localScale = weaponScale;

        weaponTransform.localRotation =
            Quaternion.Inverse(weaponConnection.localRotation);

        Vector3 connectionOffset =
            Vector3.Scale(
                weaponScale,
                weaponConnection.localPosition
            );

        Vector3 alignedPosition =
            -(weaponTransform.localRotation * connectionOffset);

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

        Debug.Log(
            "WEAPONEQUIP: Requested weapon: " +
            weaponPrefab.name
        );

        equippedWeaponName =
            weaponPrefab.name.Replace("(Clone)", "").Trim();

        if (equippedWeapon != null &&
            equippedWeapon.IsValid)
        {
            Runner.Despawn(equippedWeapon);
            equippedWeapon = null;
        }

        weaponConnection = null;

        equippedWeapon = Runner.Spawn(
            weaponPrefab,
            transform.position,
            transform.rotation,
            Object.InputAuthority,
            onBeforeSpawned: (runner, spawnedWeapon) =>
            {
                spawnedWeapon.transform.SetParent(
                    transform,
                    false
                );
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
            Debug.LogError(
                "WeaponConnection not found in weapon prefab!"
            );

            Runner.Despawn(equippedWeapon);
            equippedWeapon = null;
            return;
        }

        UpdateWeaponAttachment();
    }

    public Shooting EquippedShooting
    {
        get
        {
            if (equippedWeapon != null && equippedWeapon.IsValid)
                return equippedWeapon.GetComponent<Shooting>();

            return GetComponentInChildren<Shooting>(true);
        }
    }

}
