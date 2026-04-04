using UnityEngine;

public class IntroBallCameraLock : MonoBehaviour
{
    [SerializeField] private Transform rigRoot;
    [SerializeField] private Transform headTransform;
    [SerializeField] private Transform target;
    [SerializeField] private bool lockPositionTracking = true;
    [SerializeField] private bool lockRotationTracking = true;

    private OVRManager ovrManager;
    private bool originalUsePositionTracking;
    private bool originalUseRotationTracking;

    private void Awake()
    {
        if (rigRoot == null) rigRoot = transform;
        ovrManager = GetComponent<OVRManager>();

        if (ovrManager != null)
        {
            originalUsePositionTracking = ovrManager.usePositionTracking;
            originalUseRotationTracking = ovrManager.useRotationTracking;

            if (lockPositionTracking) ovrManager.usePositionTracking = false;
            if (lockRotationTracking) ovrManager.useRotationTracking = false;
        }
    }

    private void LateUpdate()
    {
        if (rigRoot == null || headTransform == null || target == null) return;

        Vector3 focusPoint = GetFocusPoint();
        Vector3 lookDirection = focusPoint - headTransform.position;
        if (lookDirection.sqrMagnitude <= 0.0001f) return;

        Quaternion targetRotation = Quaternion.LookRotation(lookDirection.normalized, Vector3.up);
        rigRoot.rotation = targetRotation;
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

    private Vector3 GetFocusPoint()
    {
        Renderer targetRenderer = target.GetComponentInChildren<Renderer>();
        if (targetRenderer != null) return targetRenderer.bounds.center;

        Collider targetCollider = target.GetComponentInChildren<Collider>();
        if (targetCollider != null) return targetCollider.bounds.center;

        return target.position;
    }
}
