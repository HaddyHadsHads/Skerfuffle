
using Fusion;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Movement : NetworkBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;

    private Rigidbody2D rb;
    private Vector2 moveInput;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public override void FixedUpdateNetwork()
    {
        // Only the State Authority processes the player's input.
        if (!Object.HasStateAuthority)
            return;

        if (GetInput(out NetworkInputData inputData))
        {
            moveInput = inputData.MoveDirection.normalized;
        }
        else
        {
            moveInput = Vector2.zero;
        }
    }

    private void FixedUpdate()
    {
        if (Object == null || !Object.HasStateAuthority)
            return;

        rb.linearVelocity = moveInput * moveSpeed;

        transform.Translate(moveInput * (moveSpeed * Time.deltaTime), Space.World);

        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mouseWorldPos.z = 0f;

        Vector2 direction = (mouseWorldPos - transform.position).normalized;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);
    }
}
