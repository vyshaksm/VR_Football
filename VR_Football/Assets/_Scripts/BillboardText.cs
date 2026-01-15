using UnityEngine;

public class BillboardText : MonoBehaviour
{
    private Camera targetCamera;
    private float originalZRotation;

    void Start()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        // Store the initial Z rotation of the canvas
        originalZRotation = transform.eulerAngles.z;
    }

    void LateUpdate()
    {
        if (targetCamera != null)
        {
            // 1. Calculate the rotation to look at the camera
            // Using targetCamera.transform.forward ensures the UI is parallel to the camera lens
            Quaternion lookRotation = Quaternion.LookRotation(targetCamera.transform.forward, targetCamera.transform.up);

            // 2. Convert to Euler angles to manipulate specific axes
            Vector3 euler = lookRotation.eulerAngles;

            // 3. Keep the original Z rotation and update X and Y
            transform.rotation = Quaternion.Euler(euler.x, euler.y, originalZRotation);
        }
    }
}