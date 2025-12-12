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
            // Removed DontDestroyOnLoad for typical in-scene UI manager usage.
            // Re-add if your UI manager should persist across scenes.
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        if (playerCamera == null && Camera.main != null)
            playerCamera = Camera.main.transform;
    }

    /// <summary>
    /// Positions the UI directly in front of the player's camera at the set distance.
    /// </summary>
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

    /// <summary>
    /// Positions the UI on the line connecting the player and the opponent, 
    /// maintaining the 'distance' from the player.
    /// </summary>
    /// <param name="opponent">The Transform of the opponent GameObject.</param>
    public void PlaceBetweenPlayerAndOpponent(Transform opponent)
    {
        if (playerCamera == null || opponent == null)
        {
            Debug.LogWarning("UIPositioner: Missing player camera or opponent parameter.");
            return;
        }

        // --- 1. Calculate Direction Vector ---

        // Direction from player (camera) to opponent, ignoring Y for horizontal alignment
        Vector3 playerToOpponent = opponent.position - playerCamera.position;
        playerToOpponent.y = 0; // Project onto the horizontal plane

        // Normalize the direction vector
        Vector3 flatDirection = playerToOpponent.normalized;

        // --- 2. Calculate Target Position ---

        // The UI position is the player's position + the flat direction * distance
        Vector3 targetPos = playerCamera.position + flatDirection * distance;

        // Optional: enforce a fixed height
        if (useFixedY)
            targetPos.y = fixedY;
        else
            targetPos.y = playerCamera.position.y; // Match camera's height if not fixed

        // Apply to this GameObject (the UI parent)
        transform.position = targetPos;

        // --- 3. Calculate Rotation ---

        // Rotation should face the player, but remain upright (only Y-axis rotation)
        if (facePlayer)
        {
            // The UI should look in the direction OPPOSITE of the flatDirection to face the player.
            // It will be perpendicular to the line connecting player and opponent.
            // No, the UI should look back along the line from the UI position to the camera position

            // To face the player, we look along the negative direction vector (-flatDirection).
            // This ensures the UI is flush with the line and facing the player's view.
            transform.rotation = Quaternion.LookRotation(flatDirection);
        }
    }
}