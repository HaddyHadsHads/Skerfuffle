
using UnityEngine;

public class WeaponAim : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform arm;
    [SerializeField] private SpriteRenderer characterSprite;

    private Camera playerCamera;
    private Vector3 armRightPosition;

    private WeaponEquip weaponEquip;
    private SpriteRenderer weaponSprite;

    private void Start()
    {
        armRightPosition = arm.localPosition;

        weaponEquip = GetComponentInChildren<WeaponEquip>(true);

        // Find the local player's camera.
        PlayerCameraController cameraController =
            GetComponentInChildren<PlayerCameraController>(true);

        if (cameraController != null)
        {
            playerCamera = cameraController.GetComponent<Camera>();
        }
        else
        {
            Debug.LogError("PlayerCameraController not found!");
        }
    }

    private void Update()
    {
        if (playerCamera == null || arm == null)
            return;

        Vector3 mouseWorldPosition =
            playerCamera.ScreenToWorldPoint(Input.mousePosition);

        mouseWorldPosition.z = arm.position.z;

        Vector2 direction =
            mouseWorldPosition - arm.position;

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
