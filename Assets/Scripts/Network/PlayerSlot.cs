
using Fusion;
using UnityEngine;

public class PlayerSlot : NetworkBehaviour
{
    [Networked]
    public int SlotNumber { get; set; }

    public override void Spawned()
    {
        // Only the owning player should initialize this camera.
        if (!Object.HasInputAuthority)
            return;

        PlayerCameraController cameraController =
            GetComponentInChildren<PlayerCameraController>(true);

        if (cameraController == null)
        {
            Debug.LogError("PlayerCameraController not found!");
            return;
        }

        // Tell the camera to follow this player's character.
        cameraController.SetTarget(transform);

        Debug.Log("Local player camera target assigned: " + SlotNumber);
    }
}
