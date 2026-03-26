using UnityEngine;

public class IntroBallCameraLock : MonoBehaviour
{
    [SerializeField] private Transform rigRoot;
    [SerializeField] private Transform headTransform;
    [SerializeField] private Transform target;
    [SerializeField] private float rotationSpeed = 240f;
    [SerializeField] private bool lockYaw = true;
    [SerializeField] private bool lockPitch = true;

    private void Reset()
    {
        if (rigRoot == null) rigRoot = transform;
    }

    private void LateUpdate()
    {
        if (rigRoot == null || headTransform == null || target == null) return;

        if (lockYaw)
        {
            Vector3 flatForward = Vector3.ProjectOnPlane(headTransform.forward, Vector3.up);
            Vector3 flatToTarget = Vector3.ProjectOnPlane(GetFocusPoint() - headTransform.position, Vector3.up);

            if (flatForward.sqrMagnitude > 0.0001f && flatToTarget.sqrMagnitude > 0.0001f)
            {
                float yawDelta = Vector3.SignedAngle(flatForward, flatToTarget, Vector3.up);
                float yawStep = Mathf.Clamp(yawDelta, -rotationSpeed * Time.deltaTime, rotationSpeed * Time.deltaTime);
                rigRoot.RotateAround(headTransform.position, Vector3.up, yawStep);
            }
        }

        if (lockPitch)
        {
            Vector3 toTarget = (GetFocusPoint() - headTransform.position).normalized;
            Vector3 projectedForward = Vector3.ProjectOnPlane(headTransform.forward, headTransform.right);
            Vector3 projectedTarget = Vector3.ProjectOnPlane(toTarget, headTransform.right);

            if (projectedForward.sqrMagnitude > 0.0001f && projectedTarget.sqrMagnitude > 0.0001f)
            {
                float pitchDelta = Vector3.SignedAngle(projectedForward, projectedTarget, headTransform.right);
                float pitchStep = Mathf.Clamp(pitchDelta, -rotationSpeed * Time.deltaTime, rotationSpeed * Time.deltaTime);
                rigRoot.RotateAround(headTransform.position, headTransform.right, pitchStep);
            }
        }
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
