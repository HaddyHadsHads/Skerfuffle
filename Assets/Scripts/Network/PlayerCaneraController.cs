
using UnityEngine;

public class PlayerCameraController : MonoBehaviour
{
    public Camera PlayerCamera => playerCamera;

    [Header("Camera Settings")]
    [SerializeField]
    private Vector3 cameraOffset =
        new Vector3(0f, 0f, -10f);

    [SerializeField] private float followSpeed = 10f;

    private Transform target;

    private Camera playerCamera;
    private Camera lobbyCamera;
    private LobbyManager lobbyManager;

    private bool cameraStateInitialized;

    private void Awake()
    {
        playerCamera = GetComponent<Camera>();
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;

        // Remember the fixed lobby camera before disabling it.
        lobbyCamera = Camera.main;

        if (lobbyCamera == null)
        {
            Debug.LogError("Could not find the Main Camera!");
        }
    }

    private void Update()
    {
        if (target == null)
            return;

        // Find the LobbyManager if it hasn't spawned yet.
        if (lobbyManager == null)
            lobbyManager = FindObjectOfType<LobbyManager>();

        if (lobbyManager == null)
            return;

        bool shouldUsePlayerCamera =
            lobbyManager.CurrentState == LobbyGameState.Playing;

        if (!cameraStateInitialized ||
            playerCamera.enabled != shouldUsePlayerCamera)
        {
            playerCamera.enabled = shouldUsePlayerCamera;

            if (lobbyCamera != null)
                lobbyCamera.enabled = !shouldUsePlayerCamera;

            cameraStateInitialized = true;

            Debug.Log(
                "Camera switched. Gameplay: " + shouldUsePlayerCamera
            );
        }
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        Vector3 targetPosition = target.position + cameraOffset;

        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            followSpeed * Time.deltaTime
        );
    }
}
