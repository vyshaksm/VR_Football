using UnityEngine;

public class IntroBallCameraLock : MonoBehaviour
{
    [SerializeField] private bool lockPositionTracking = true;
    [SerializeField] private bool lockRotationTracking = true;

    private OVRManager ovrManager;
    private bool originalUsePositionTracking;
    private bool originalUseRotationTracking;

    private void Awake()
    {
        ovrManager = GetComponent<OVRManager>();

        if (ovrManager != null)
        {
            originalUsePositionTracking = ovrManager.usePositionTracking;
            originalUseRotationTracking = ovrManager.useRotationTracking;

            if (lockPositionTracking) ovrManager.usePositionTracking = false;
            if (lockRotationTracking) ovrManager.useRotationTracking = false;
        }
    }

    private void OnDisable()
    {
        RestoreTrackingSettings();
    }

    private void OnDestroy()
    {
        RestoreTrackingSettings();
    }

    private void RestoreTrackingSettings()
    {
        if (ovrManager == null) return;

        ovrManager.usePositionTracking = originalUsePositionTracking;
        ovrManager.useRotationTracking = originalUseRotationTracking;
    }
}
