using UnityEngine;

public class VRRecenter : MonoBehaviour
{
    public static VRRecenter Instance;
    public GameObject playerController; // Assign the Player Controller GO
    public Transform centerEye;

    private Vector3 initialPosition;    // Store the actual coordinates
    private Quaternion initialRotation; // Store the actual rotation
    private CharacterController characterController;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        // Cache the controller component
        characterController = playerController.GetComponent<CharacterController>();

        // Save the VALUES, not the reference
        //initialPosition = playerController.transform.position;
        //initialRotation = playerController.transform.rotation;
    }

    public void Recenter(Vector3 initialPosition)
    {
        // 1. Reset Oculus tracking orientation
        OVRManager.display.RecenterPose();

        // 2. Disable CharacterController to bypass physics "repelling"
        if (characterController != null) characterController.enabled = false;

        // 3. Move the player back to the saved coordinates
        playerController.transform.position = initialPosition;
        playerController.transform.rotation = initialRotation;

        // 4. Re-enable the controller so gravity/movement works again
        if (characterController != null) characterController.enabled = true;

        Debug.Log("Player Recentered to: " + initialPosition);
    }
}