
using UnityEngine;

public class WeaponAim : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform arm;
    [SerializeField] private SpriteRenderer characterSprite;

    private Vector3 armRightPosition;

    private WeaponEquip weaponEquip;
    private SpriteRenderer weaponSprite;

    private Movement movement;

    private void Start()
    {
        armRightPosition = arm.localPosition;

        weaponEquip = GetComponentInChildren<WeaponEquip>(true);

        movement = GetComponent<Movement>();

        if (movement == null)
        {
            Debug.LogError("Movement component not found on player!");
        }
    }

    private void Update()
    {
        if (PauseMenu.IsPaused)
            return;

        if (arm == null || movement == null)
            return;

        // Read this player's synchronized aim direction.
        Vector2 direction = movement.NetworkAimDirection;

        if (direction.sqrMagnitude < 0.001f)
            return;

        float angle =
            Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        arm.rotation = Quaternion.Euler(0f, 0f, angle);

        bool facingLeft = direction.x > 0f;

        if (characterSprite != null)
        {
            characterSprite.flipX = facingLeft;
        }

        // Retrieve the currently equipped weapon's SpriteRenderer.
        if (weaponEquip != null)
        {
            weaponSprite = weaponEquip.EquippedWeaponSprite;
        }

        if (weaponSprite != null)
        {
            weaponSprite.flipY = facingLeft;
        }

        Vector3 armPosition = armRightPosition;

        if (facingLeft)
        {
            armPosition.x = -armRightPosition.x;
        }

        arm.localPosition = armPosition;
    }
}
