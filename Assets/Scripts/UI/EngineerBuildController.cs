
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

    [Header("Sentry")]
    [SerializeField] private NetworkObject sentryPrefab;
    [SerializeField] private int sentryCost = 10;

    [Header("Placement")]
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
        GameObject canvas = GameObject.Find("Canvas");

        if (canvas == null)
        {
            Debug.LogError("EngineerBuildController: Canvas was not found!");
            return;
        }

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
                "EngineerBuildController: EngineerPanel was not found!"
            );
            return;
        }

        Button[] buttons =
            buildMenuPanel.GetComponentsInChildren<Button>(true);

        foreach (Button button in buttons)
        {
            if (button.name == "Dispenser")
                dispenserButton = button;
            else if (button.name == "Sentry")
                sentryButton = button;
        }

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

        buildMenuPanel.SetActive(false);

        Debug.Log("Engineer build menu successfully connected!");
    }

    private void Update()
    {
        if (Object == null || !Object.HasInputAuthority)
            return;

        if (buildMenuPanel == null || movement == null)
            return;

        if (movement.SelectedClass != PlayerClass.Engineer)
        {
            if (buildMenuPanel.activeSelf)
                CloseBuildMenu();

            return;
        }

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

    // ==========================================
    // DISPENSER
    // ==========================================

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

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RPC_RequestBuildDispenser()
    {
        if (!CanBuild())
            return;

        if (dispenserPrefab == null)
        {
            Debug.LogError("Dispenser prefab is missing!");
            return;
        }

        EngineerResourceManager resources =
            EngineerResourceManager.Instance;

        if (resources == null)
        {
            Debug.LogError("Engineer Resource Manager not found!");
            return;
        }

        if (!resources.TrySpendMats(dispenserCost))
            return;

        Vector3 spawnPosition = GetPlacementPosition();

        NetworkObject spawnedDispenser = Runner.Spawn(
            dispenserPrefab,
            spawnPosition,
            Quaternion.identity
        );

        if (spawnedDispenser == null)
        {
            resources.AddMats(dispenserCost);
            Debug.LogWarning("Dispenser spawning failed. Mats refunded.");
            return;
        }

        Debug.Log("Engineer successfully built a Dispenser!");

        RPC_NotifyBuildSuccess();
    }

    // ==========================================
    // SENTRY
    // ==========================================

    public void RequestBuildSentry()
    {
        if (Object == null || !Object.HasInputAuthority)
            return;

        if (movement == null ||
            movement.SelectedClass != PlayerClass.Engineer)
            return;

        if (buildMenuPanel == null || !buildMenuPanel.activeSelf)
            return;

        RPC_RequestBuildSentry();
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RPC_RequestBuildSentry()
    {
        if (!CanBuild())
            return;

        if (sentryPrefab == null)
        {
            Debug.LogError("Sentry prefab is missing!");
            return;
        }

        EngineerResourceManager resources =
            EngineerResourceManager.Instance;

        if (resources == null)
        {
            Debug.LogError("Engineer Resource Manager not found!");
            return;
        }

        if (!resources.TrySpendMats(sentryCost))
            return;

        Vector3 spawnPosition = GetPlacementPosition();

        NetworkObject spawnedSentry = Runner.Spawn(
            sentryPrefab,
            spawnPosition,
            Quaternion.identity
        );

        if (spawnedSentry == null)
        {
            resources.AddMats(sentryCost);
            Debug.LogWarning("Sentry spawning failed. Mats refunded.");
            return;
        }

        Debug.Log("Engineer successfully built a Sentry!");

        RPC_NotifyBuildSuccess();
    }

    // ==========================================
    // SHARED BUILDING METHODS
    // ==========================================

    private bool CanBuild()
    {
        if (!HasStateAuthority || !IsBuildMenuOpen)
            return false;

        if (movement == null ||
            movement.SelectedClass != PlayerClass.Engineer)
            return false;

        if (playerHealth != null && playerHealth.IsDowned)
            return false;

        return Runner != null && Runner.IsRunning;
    }

    private Vector3 GetPlacementPosition()
    {
        Vector2 aimDirection = movement.NetworkAimDirection;

        if (aimDirection.sqrMagnitude < 0.01f)
            aimDirection = Vector2.right;

        aimDirection.Normalize();

        return transform.position +
               (Vector3)(aimDirection * placementDistance);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority)]
    private void RPC_NotifyBuildSuccess()
    {
        if (buildMenuPanel != null)
            CloseBuildMenu();
    }
}
