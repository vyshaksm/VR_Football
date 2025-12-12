using UnityEngine;

public class UIPositioner : MonoBehaviour
{
    public static UIPositioner Instance;

    [Header("Player Camera")]
    public Transform playerCamera;   // Assign XR camera here

    [Header("Position Settings")]
    public float distance = 2f;      // Distance in front of player
    public bool useFixedY = false;   // If true, enforce fixed Y height
    public float fixedY = 1.6f;      // Chosen height

    [Header("Rotation")]
    public bool facePlayer = true;   // Rotate UI to face player (no tilt)

    void Awake()
    {
        // Singleton pattern
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        if (playerCamera == null && Camera.main != null)
            playerCamera = Camera.main.transform;
    }

    public void PlaceInFrontOfPlayer()
    {
        if (playerCamera == null)
        {
            Debug.LogWarning("UIPositioner: No player camera assigned.");
            return;
        }

        // Target position directly in front of head camera
        Vector3 targetPos =
            playerCamera.position + playerCamera.forward.normalized * distance;

        // Optional: enforce a fixed height
        if (useFixedY)
            targetPos.y = fixedY;

        // Apply to this GameObject (the UI parent)
        transform.position = targetPos;

        // Optional: rotate only around Y axis to face player
        if (facePlayer)
        {
            Vector3 lookDir = transform.position - playerCamera.position;
            lookDir.y = 0; // keep upright, remove tilt
            transform.rotation = Quaternion.LookRotation(lookDir);
        }
    }
}
