
using Fusion;
using UnityEngine;
using UnityEngine.UI;

public class EngineerBuildController : NetworkBehaviour
{
    [Header("Build Menu")]
    private GameObject buildMenuPanel;

    private Button dispenserButton;
    private Button sentryButton;

    [Header("Dispenser")]
    [SerializeField] private NetworkObject dispenserPrefab;
    [SerializeField] private int dispenserCost = 10;
    [SerializeField] private float placementDistance = 1.5f;

    private Movement movement;
    private PlayerHealth playerHealth;

    [Networked]
    public NetworkBool IsBuildMenuOpen { get; private set; }

    public override void Spawned()
    {
        movement = GetComponent<Movement>();
        playerHealth = GetComponent<PlayerHealth>();

        if (HasStateAuthority)
            IsBuildMenuOpen = false;

        // Only the local player's character connects to the local UI.
        if (!Object.HasInputAuthority)
            return;

        FindBuildMenu();
    }

    private void FindBuildMenu()
    {
        // Find the active Canvas in the scene.
        GameObject canvas = GameObject.Find("Canvas");

        if (canvas == null)
        {
            Debug.LogError("EngineerBuildController: Canvas was not found!");
            return;
        }

        // Search all Canvas descendants, including inactive objects.
        Transform[] children =
            canvas.GetComponentsInChildren<Transform>(true);

        foreach (Transform child in children)
        {
            if (child.name == "EngineerPanel")
            {
                buildMenuPanel = child.gameObject;
                break;
            }
        }

        if (buildMenuPanel == null)
        {
            Debug.LogError(
                "EngineerBuildController: EngineerPanel was not found under Canvas!"
            );
            return;
        }

        // Find the buttons, including those inside the inactive panel.
        Button[] buttons =
            buildMenuPanel.GetComponentsInChildren<Button>(true);

        foreach (Button button in buttons)
        {
            if (button.name == "Dispenser")
            {
                dispenserButton = button;
            }
            else if (button.name == "Sentry")
            {
                sentryButton = button;
            }
        }

        // Connect the buttons exactly once.
        if (dispenserButton != null)
        {
            dispenserButton.onClick.RemoveListener(RequestBuildDispenser);
            dispenserButton.onClick.AddListener(RequestBuildDispenser);
        }
        else
        {
            Debug.LogError("DispenserButton was not found!");
        }

        if (sentryButton != null)
        {
            sentryButton.onClick.RemoveListener(RequestBuildSentry);
            sentryButton.onClick.AddListener(RequestBuildSentry);
        }
        else
        {
            Debug.LogWarning("SentryButton was not found!");
        }

        // Hide the menu when the player spawns.
        buildMenuPanel.SetActive(false);

        Debug.Log("Engineer build menu successfully connected!");
    }

    private void Update()
    {
        // Only the local player's character handles menu input.
        if (Object == null || !Object.HasInputAuthority)
            return;

        if (buildMenuPanel == null || movement == null)
            return;

        // Close the menu if the player is no longer an Engineer.
        if (movement.SelectedClass != PlayerClass.Engineer)
        {
            if (buildMenuPanel.activeSelf)
                CloseBuildMenu();

            return;
        }

        // Close the menu if the player becomes downed.
        if (playerHealth != null && playerHealth.IsDowned)
        {
            if (buildMenuPanel.activeSelf)
                CloseBuildMenu();

            return;
        }

        if (Input.GetKeyDown(KeyCode.Z))
        {
            if (buildMenuPanel.activeSelf)
                CloseBuildMenu();
            else
                OpenBuildMenu();
        }
    }

    private void OpenBuildMenu()
    {
        if (buildMenuPanel == null)
            return;

        buildMenuPanel.SetActive(true);
        RPC_SetBuildMenuOpen(true);
    }

    private void CloseBuildMenu()
    {
        if (buildMenuPanel == null)
            return;

        buildMenuPanel.SetActive(false);
        RPC_SetBuildMenuOpen(false);
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RPC_SetBuildMenuOpen(NetworkBool isOpen)
    {
        IsBuildMenuOpen = isOpen;
    }

    // Dispenser button callback.
    public void RequestBuildDispenser()
    {
        if (Object == null || !Object.HasInputAuthority)
            return;

        if (movement == null ||
            movement.SelectedClass != PlayerClass.Engineer)
            return;

        if (buildMenuPanel == null || !buildMenuPanel.activeSelf)
            return;

        RPC_RequestBuildDispenser();
    }

    // Sentry button placeholder.
    public void RequestBuildSentry()
    {
        Debug.Log("Sentry building is not implemented yet!");
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RPC_RequestBuildDispenser()
    {
        if (!IsBuildMenuOpen)
            return;

        if (movement == null ||
            movement.SelectedClass != PlayerClass.Engineer)
            return;

        if (playerHealth != null && playerHealth.IsDowned)
            return;

        if (dispenserPrefab == null)
        {
            Debug.LogError(
                "EngineerBuildController: Dispenser prefab is missing!"
            );
            return;
        }

        EngineerResourceManager resources =
            EngineerResourceManager.Instance;

        if (resources == null)
        {
            Debug.LogError(
                "EngineerBuildController: Resource Manager not found!"
            );
            return;
        }

        // Spend shared team Mats.
        if (!resources.TrySpendMats(dispenserCost))
            return;

        // Get the Engineer's aim direction.
        Vector2 aimDirection = movement.NetworkAimDirection;

        if (aimDirection.sqrMagnitude < 0.01f)
            aimDirection = Vector2.right;

        aimDirection.Normalize();

        Vector3 spawnPosition =
            transform.position +
            (Vector3)(aimDirection * placementDistance);

        // Spawn the Dispenser for everyone.
        NetworkObject spawnedDispenser = Runner.Spawn(
            dispenserPrefab,
            spawnPosition,
            Quaternion.identity
        );

        // Refund Mats if spawning fails.
        if (spawnedDispenser == null)
        {
            resources.AddMats(dispenserCost);

            Debug.LogWarning(
                "Dispenser spawning failed. Mats refunded."
            );
        }
    }
}
