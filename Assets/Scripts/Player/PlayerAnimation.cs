using UnityEngine;

public class PlayerAnimation : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform visualTransform;
    [SerializeField] private Rigidbody2D playerRb;

    [Header("Idle Squish")]
    [SerializeField] private float idleInterval = 3f;
    [SerializeField] private float idleSquishDuration = 0.25f;
    [SerializeField] private float idleSquishAmount = 0.12f;

    [Header("Movement Wobble")]
    [SerializeField] private float bounceHeight = 0.06f;
    [SerializeField] private float wobbleAngle = 10f;
    [SerializeField] private float wobbleSpeed = 10f;
    [SerializeField] private float movementThreshold = 0.1f;

    private Transform playerRoot;
    private Vector3 lastRootPosition;
    private Vector3 originalScale;
    private Vector3 originalPosition;
    private Quaternion originalRotation;

    private float idleTimer;
    private float animationTime;

    private void Awake()
    {
        // Find Rigidbody2D if it wasn't assigned in Inspector.
        if (playerRb == null)
            playerRb = GetComponentInParent<Rigidbody2D>();

        // Get the player's root transform.
        if (playerRb != null)
        {
            playerRoot = playerRb.transform;
            lastRootPosition = playerRoot.position;
        }
        else
        {
            Debug.LogError("PlayerAnimation: Rigidbody2D not found!");
        }

        if (visualTransform == null)
            visualTransform = transform;

        originalScale = visualTransform.localScale;
        originalPosition = visualTransform.localPosition;
        originalRotation = visualTransform.localRotation;

        idleTimer = Random.Range(1f, idleInterval);
    }

    private void Update()
    {
        if (visualTransform == null || playerRoot == null)
            return;

        // Detect actual player movement.
        Vector3 currentPosition = playerRoot.position;

        float distanceMoved =
            Vector3.Distance(currentPosition, lastRootPosition);

        float movementSpeed = distanceMoved / Mathf.Max(Time.deltaTime, 0.001f);

        lastRootPosition = currentPosition;

        bool isMoving = movementSpeed > movementThreshold;

        if (isMoving)
        {
            AnimateMovement();
        }
        else
        {
            AnimateIdle();
        }
    }

    private void AnimateMovement()
    {
        animationTime += Time.deltaTime * wobbleSpeed;

        float wave = Mathf.Sin(animationTime);

        // Bounce twice per full wobble cycle.
        float bounce = Mathf.Abs(Mathf.Sin(animationTime));

        float squash = bounce * 0.08f;

        visualTransform.localPosition =
            originalPosition + Vector3.up * bounce * bounceHeight;

        visualTransform.localRotation =
            originalRotation * Quaternion.Euler(0f, 0f, wave * wobbleAngle);

        visualTransform.localScale = new Vector3(
            originalScale.x * (1f + squash),
            originalScale.y * (1f - squash),
            originalScale.z
        );
    }

    private void AnimateIdle()
    {
        idleTimer -= Time.deltaTime;

        if (idleTimer <= 0f)
        {
            animationTime += Time.deltaTime;

            float progress = animationTime / idleSquishDuration;

            if (progress >= 1f)
            {
                animationTime = 0f;
                idleTimer = idleInterval;
            }

            float squish = Mathf.Sin(progress * Mathf.PI);

            visualTransform.localScale = new Vector3(
                originalScale.x * (1f + squish * idleSquishAmount),
                originalScale.y * (1f - squish * idleSquishAmount),
                originalScale.z
            );
        }
        else
        {
            visualTransform.localScale = Vector3.Lerp(
                visualTransform.localScale,
                originalScale,
                Time.deltaTime * 8f
            );
        }

        visualTransform.localPosition = Vector3.Lerp(
            visualTransform.localPosition,
            originalPosition,
            Time.deltaTime * 8f
        );

        visualTransform.localRotation = Quaternion.Slerp(
            visualTransform.localRotation,
            originalRotation,
            Time.deltaTime * 8f
        );
    }
}
