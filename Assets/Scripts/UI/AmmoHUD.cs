
using Fusion;
using TMPro;
using UnityEngine;

public class AmmoHUD : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text ammoText;

    [Header("Colors")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color reloadingColor = Color.gray;

    private WeaponEquip localWeaponEquip;

    private void Update()
    {
        FindLocalPlayer();

        if (localWeaponEquip == null)
        {
            ammoText.text = "-- / --";
            ammoText.color = normalColor;
            return;
        }

        Shooting shooting = localWeaponEquip.EquippedShooting;

        if (shooting == null)
        {
            ammoText.text = "-- / --";
            ammoText.color = normalColor;
            return;
        }

        ammoText.text =
            shooting.Ammo.ToString("00") +
            " / " +
            shooting.MaxAmmo.ToString("00");

        ammoText.color = shooting.IsReloading
            ? reloadingColor
            : normalColor;
    }

    private void FindLocalPlayer()
    {
        if (localWeaponEquip != null &&
            localWeaponEquip.Object != null &&
            localWeaponEquip.Object.IsValid)
            return;

        localWeaponEquip = null;

        WeaponEquip[] weapons =
            FindObjectsByType<WeaponEquip>(
                FindObjectsSortMode.None
            );

        foreach (WeaponEquip weapon in weapons)
        {
            if (weapon.Object == null ||
                !weapon.Object.IsValid)
                continue;

            if (!weapon.Object.HasInputAuthority)
                continue;

            localWeaponEquip = weapon;
            break;
        }
    }
}
