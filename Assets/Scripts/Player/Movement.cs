
using Fusion;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Movement : NetworkBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;

    private Rigidbody2D rb;
    private LobbyManager lobbyManager;

    private Vector2 moveInput;

    // The aim direction is synchronized to every player.
    [Networked]
    public Vector2 NetworkAimDirection { get; private set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public override void Spawned()
    {
        lobbyManager = FindObjectOfType<LobbyManager>();
    }

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority)
            return;

        if (GetInput(out NetworkInputData inputData))
        {
            // Receive and synchronize this player's aim direction.
            NetworkAimDirection = inputData.AimDirection;

            moveInput = inputData.MoveDirection.normalized;
        }
        else
        {
            moveInput = Vector2.zero;
        }

        if (lobbyManager == null)
            return;

        // Prevent movement while waiting or counting down.
        if (lobbyManager.CurrentState != LobbyGameState.Playing)
        {
            moveInput = Vector2.zero;
        }
    }

    private void FixedUpdate()
    {
        if (Object == null || !Object.HasStateAuthority)
            return;

        if (lobbyManager == null ||
            lobbyManager.CurrentState != LobbyGameState.Playing)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        rb.linearVelocity = moveInput * moveSpeed;

        // Handle map wrapping.
        HandleMapWrapping();
    }

    private void HandleMapWrapping()
    {
        MapWrapManager map = MapWrapManager.Instance;

        if (map == null)
            return;

        Vector2 position = rb.position;

        // Right -> Left
        if (position.x > map.Right)
        {
            position.x = map.Left + (position.x - map.Right);
        }
        // Left -> Right
        else if (position.x < map.Left)
        {
            position.x = map.Right - (map.Left - position.x);
        }

        // Top -> Bottom
        if (position.y > map.Top)
        {
            position.y = map.Bottom + (position.y - map.Top);
        }
        // Bottom -> Top
        else if (position.y < map.Bottom)
        {
            position.y = map.Top - (map.Bottom - position.y);
        }

        rb.position = position;
    }

    public float MoveSpeed
    {
        set { moveSpeed = value; }
        get { return moveSpeed; }
    }
}
