
using TMPro;
using UnityEngine;

public class BuildingHealthUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BuildingHealth buildingHealth;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private Collider2D damageCollider;

    private Camera playerCamera;

    private void Awake()
    {
        if (buildingHealth == null)
            buildingHealth = GetComponent<BuildingHealth>();

        if (healthText == null)
            healthText = GetComponentInChildren<TMP_Text>();

        if (healthText != null)
            healthText.enabled = false;
    }

    private void Update()
    {
        if (buildingHealth == null ||
            healthText == null ||
            damageCollider == null)
            return;

        FindPlayerCamera();

        if (playerCamera == null || !playerCamera.enabled)
        {
            healthText.enabled = false;
            return;
        }

        Vector3 mousePosition = Input.mousePosition;
        mousePosition.z = -playerCamera.transform.position.z;

        Vector3 worldPosition =
            playerCamera.ScreenToWorldPoint(mousePosition);

        bool isHovering =
            damageCollider.OverlapPoint(worldPosition);

        healthText.enabled = isHovering;

        if (isHovering)
        {
            healthText.text =
                buildingHealth.CurrentHealth +
                "";
        }
    }

    private void FindPlayerCamera()
    {
        if (playerCamera != null && playerCamera.enabled)
            return;

        PlayerCameraController[] cameras =
            FindObjectsByType<PlayerCameraController>(
                FindObjectsSortMode.None
            );

        foreach (PlayerCameraController controller in cameras)
        {
            if (controller.PlayerCamera != null &&
                controller.PlayerCamera.enabled)
            {
                playerCamera = controller.PlayerCamera;
                return;
            }
        }
    }
}
