
using System.Collections.Generic;
using UnityEngine;

public class CameraCampgroundDetector : MonoBehaviour
{
    [Header("Camera Settings")]
    [SerializeField] private Camera targetCamera;

    private Dictionary<WorldObject, bool> visibilityStates =
        new Dictionary<WorldObject, bool>();

    private void Awake()
    {
        if (targetCamera == null)
        {
            targetCamera = GetComponent<Camera>();
        }
    }

    private void Update()
    {
        if (targetCamera == null)
            return;

        WorldObject[] worldObjects =
            FindObjectsByType<WorldObject>(FindObjectsSortMode.None);

        foreach (WorldObject worldObject in worldObjects)
        {
            if (worldObject == null || worldObject.Object == null)
                continue;

            bool isVisible = IsInsideCamera(worldObject.transform);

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
            {
                toRemove.Add(worldObject);
            }
        }

        foreach (WorldObject worldObject in toRemove)
        {
            visibilityStates.Remove(worldObject);
        }
    }

    private bool IsInsideCamera(Transform target)
    {
        Vector3 viewportPosition =
            targetCamera.WorldToViewportPoint(target.position);

        return viewportPosition.z > 0f &&
               viewportPosition.x >= 0f &&
               viewportPosition.x <= 1f &&
               viewportPosition.y >= 0f &&
               viewportPosition.y <= 1f;
    }

    private void OnDisable()
    {
        foreach (WorldObject worldObject in visibilityStates.Keys)
        {
            if (worldObject != null && worldObject.Object != null)
            {
                worldObject.ReportCameraVisibility(false);
            }
        }

        visibilityStates.Clear();
    }
}
