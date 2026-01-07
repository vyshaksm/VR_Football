using UnityEngine;

public class UIPositioner : MonoBehaviour
{
    public static UIPositioner Instance;

    [Header("UI Reference")]
    public GameObject uiParent;      // Assign your UI Panel/Canvas here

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
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        if (playerCamera == null && Camera.main != null)
            playerCamera = Camera.main.transform;
    }

    void Update()
    {
        // Detect "M" button (Menu/Primary Button on Left Controller)
        // Using OVRInput for Meta/Oculus Quest
        if (OVRInput.GetDown(OVRInput.Button.Two, OVRInput.Controller.LTouch))
        {
            ToggleUIPanel();
        }

        // Alternative for standard Unity Input (if not using OVRInput)
        // if (Input.GetKeyDown(KeyCode.M)) { ToggleUIPanel(); }
    }

    public void ToggleUIPanel()
    {
        if (uiParent == null) return;
        PlaceInFrontOfPlayer();
        // Toggle Active State
        bool isActive = !uiParent.activeSelf;
        uiParent.SetActive(isActive);

        // If we just turned it on, reposition i
    }

    // In UIPositioner.cs
    public void PlaceInFrontOfPlayer()
    {
        // Find the actual tracked eye if the reference is lost or generic
        Transform headTransform = playerCamera;

        // Better: If using OVR, try to find the CenterEyeAnchor specifically
        // as it represents the true headset position in world space.

        Vector3 targetPos = headTransform.position + headTransform.forward * distance;

        if (useFixedY)
            targetPos.y = fixedY;

        uiParent.transform.position = targetPos;

        if (facePlayer)
        {
            Vector3 lookDir = uiParent.transform.position - headTransform.position;
            lookDir.y = 0;
            uiParent.transform.rotation = Quaternion.LookRotation(lookDir);
        }
    }

    public void PlaceBetweenPlayerAndOpponent(Transform opponent)
    {
        if (playerCamera == null || opponent == null)
        {
            Debug.LogWarning("UIPositioner: Missing player camera or opponent parameter.");
            return;
        }

        Vector3 playerToOpponent = opponent.position - playerCamera.position;
        playerToOpponent.y = 0;

        Vector3 flatDirection = playerToOpponent.normalized;
        Vector3 targetPos = playerCamera.position + flatDirection * distance;

        if (useFixedY)
            targetPos.y = fixedY;
        else
            targetPos.y = playerCamera.position.y;

        uiParent.transform.position = targetPos;

        if (facePlayer)
        {
            uiParent.transform.rotation = Quaternion.LookRotation(flatDirection);
        }
    }
}