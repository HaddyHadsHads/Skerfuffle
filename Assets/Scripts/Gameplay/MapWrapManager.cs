
using UnityEngine;

public class MapWrapManager : MonoBehaviour
{
    public static MapWrapManager Instance { get; private set; }

    [Header("Map Boundaries")]
    [SerializeField] private Transform leftBoundary;
    [SerializeField] private Transform rightBoundary;
    [SerializeField] private Transform topBoundary;
    [SerializeField] private Transform bottomBoundary;

    public float Left => leftBoundary.position.x;
    public float Right => rightBoundary.position.x;
    public float Top => topBoundary.position.y;
    public float Bottom => bottomBoundary.position.y;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
