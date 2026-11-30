
using Fusion;
using UnityEngine;

[System.Serializable]
public class CacheWeaponData
{
    [Header("Weapon Information")]
    public string weaponName;

    public NetworkObject weaponPrefab;

    public Sprite weaponThumbnail;

    [Header("Rarity")]
    [Min(0)]
    public float rarityWeight = 1f;
}
