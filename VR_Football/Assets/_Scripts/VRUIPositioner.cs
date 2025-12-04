// VRUIPositioner.cs
using UnityEngine;

public class VRUIPositioner : MonoBehaviour
{
    [Header("UI Positioning Settings")]
    [Tooltip("The distance (in meters) the UI panel should sit in front of the camera.")]
    public float distanceFromCamera = 1.5f;

    [Tooltip("The height offset (Y-axis) to place the center of the UI relative to the camera.")]
    public float heightOffset = -0.1f;

    /// <summary>
    /// Repositions a target World Space Canvas directly in front of the camera, 
    /// inheriting the camera's horizontal direction and rotation.
    /// </summary>
    /// <param name="uiPanelTransform">The Transform of the parent Canvas to position.</param>
    public void PositionUIPanel(Transform uiPanelTransform)
    {
        if (uiPanelTransform == null)
        {
            Debug.LogError("UI Panel Transform is null. Cannot position UI.");
            return;
        }

        Transform cameraTransform = this.transform;

        // 1. Calculate the Target Position
        Vector3 targetPosition = cameraTransform.position;

        // Add the forward vector multiplied by the desired distance.
        targetPosition += cameraTransform.forward * distanceFromCamera;

        // Apply the height offset 
        targetPosition.y += heightOffset;

        // 2. Set the Position
        uiPanelTransform.position = targetPosition;

        // 3. Set the Rotation (FIXED LOGIC)

        // Option A: Inherit the camera's rotation directly (simplest)
        // uiPanelTransform.rotation = cameraTransform.rotation;

        // Option B: Keep the panel upright (no pitch/roll from head tilt) but face forward 
        // This is often better for stationary UI panels.
        Quaternion targetRotation = Quaternion.LookRotation(
            // Direction to face: Use the camera's forward vector projected onto the XZ plane
            new Vector3(cameraTransform.forward.x, 0, cameraTransform.forward.z),
            Vector3.up // Keep rotation upright
        );

        // Apply the rotation and ensure the canvas face is visible (180 degree flip)
        uiPanelTransform.rotation = targetRotation * Quaternion.Euler(0, 180f, 0);
    }
}