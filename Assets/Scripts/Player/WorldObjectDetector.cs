
using System.Collections.Generic;
using UnityEngine;

public class CameraCampgroundDetector : MonoBehaviour
{
    [Header("Camera Settings")]
    [SerializeField] private Camera targetCamera;

    [Header("Visibility Settings")]
    [SerializeField] private float visibilityPadding = 0.1f;

    private PlayerSlot playerSlot;

    private Dictionary<WorldObject, bool> visibilityStates =
        new Dictionary<WorldObject, bool>();

    private void Awake()
    {
        if (targetCamera == null)
            targetCamera = GetComponent<Camera>();

        playerSlot = GetComponentInParent<PlayerSlot>();
    }

    private void Update()
    {
        // Only the locally owned player's camera can report visibility.
        if (playerSlot == null ||
            playerSlot.Object == null ||
            !playerSlot.Object.HasInputAuthority)
        {
            return;
        }

        if (targetCamera == null)
            return;

        // A disabled camera should no longer report visible objects.
        if (!targetCamera.enabled ||
            !targetCamera.gameObject.activeInHierarchy)
        {
            ClearVisibilityReports();
            return;
        }

        Physics2D.SyncTransforms();

        WorldObject[] worldObjects =
            FindObjectsByType<WorldObject>(FindObjectsSortMode.None);

        foreach (WorldObject worldObject in worldObjects)
        {
            if (worldObject == null || worldObject.Object == null)
                continue;

            bool isVisible = IsInsideCamera(worldObject);

            if (!visibilityStates.TryGetValue(
                worldObject,
                out bool previousVisibility) ||
                previousVisibility != isVisible)
            {
                visibilityStates[worldObject] = isVisible;
                worldObject.ReportCameraVisibility(isVisible);
            }
        }

        List<WorldObject> toRemove = new List<WorldObject>();

        foreach (WorldObject worldObject in visibilityStates.Keys)
        {
            if (worldObject == null)
                toRemove.Add(worldObject);
        }

        foreach (WorldObject worldObject in toRemove)
            visibilityStates.Remove(worldObject);
    }

    private bool IsInsideCamera(WorldObject worldObject)
    {
        Collider2D[] colliders =
            worldObject.GetComponentsInChildren<Collider2D>();

        if (colliders.Length == 0)
            return IsPointInsideCamera(worldObject.transform.position);

        Plane[] cameraPlanes =
            GeometryUtility.CalculateFrustumPlanes(targetCamera);

        foreach (Collider2D collider in colliders)
        {
            if (collider == null || !collider.enabled)
                continue;

            Bounds bounds = collider.bounds;

            if (GeometryUtility.TestPlanesAABB(cameraPlanes, bounds))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsPointInsideCamera(Vector3 position)
    {
        Vector3 viewportPosition =
            targetCamera.WorldToViewportPoint(position);

        return viewportPosition.z > 0f &&
               viewportPosition.x >= -visibilityPadding &&
               viewportPosition.x <= 1f + visibilityPadding &&
               viewportPosition.y >= -visibilityPadding &&
               viewportPosition.y <= 1f + visibilityPadding;
    }

    private void ClearVisibilityReports()
    {
        foreach (WorldObject worldObject in visibilityStates.Keys)
        {
            if (worldObject != null && worldObject.Object != null)
                worldObject.ReportCameraVisibility(false);
        }

        visibilityStates.Clear();
    }

    private void OnDisable()
    {
        if (playerSlot != null &&
            playerSlot.Object != null &&
            playerSlot.Object.HasInputAuthority)
        {
            ClearVisibilityReports();
        }
    }
}
