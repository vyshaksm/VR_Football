using System.Collections;
using UnityEngine;

public class MoveToTarget : MonoBehaviour
{
    [Header("Highlight Settings")]
    public Outline highlightVisual; // Drag a 3D icon/glow child object here

    [Header("Movement Settings")]
    public Transform targetDestination;
    public float moveSpeed = 3.5f;
    public float rotationSpeed = 5.0f;

    private Animator animator;
    private bool isMoving = false;
    private Transform ballCarrier;

    void Awake() => animator = GetComponent<Animator>();

    public void SetHighlight(bool active)
    {
        if (highlightVisual != null) highlightVisual.enabled=active;
    }

    public void StartMovement(Transform carrier)
    {
        if (targetDestination == null) return;
        ballCarrier = carrier;
        isMoving = true;
        if (animator != null) animator.SetBool("Move", true);
    }

    public void ShootAtGoal(GameObject ball, Transform goal, float duration, System.Action onGoalScored)
    {
        StartCoroutine(ShootRoutine(ball, goal, duration, onGoalScored));
    }

    IEnumerator ShootRoutine(GameObject ball, Transform goal, float duration, System.Action onGoalScored)
    {
        Rigidbody rb = ball.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true; // Lock physics for the shot path

        Vector3 dir = (goal.position - transform.position).normalized;
        dir.y = 0;
        transform.rotation = Quaternion.LookRotation(dir);

        if (animator != null) animator.SetTrigger("Shoot");
        yield return new WaitForSeconds(0.25f);

        float elapsed = 0;
        Vector3 startPos = ball.transform.position;
        // We target the center of the goal post
        Vector3 targetPos = goal.position;

        while (elapsed < duration)
        {
            ball.transform.position = Vector3.Lerp(startPos, targetPos, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        ball.transform.position = targetPos;
        if (rb != null) rb.isKinematic = false; // Release for gravity/physics
        onGoalScored?.Invoke();
    }

    void Update()
    {
        if (!isMoving || targetDestination == null) return;

        float distance = Vector3.Distance(transform.position, targetDestination.position);

        if (distance > 0.3f)
        {
            // 1. Calculate direction to destination
            Vector3 dir = (targetDestination.position - transform.position).normalized;
            dir.y = 0; // Keep the player upright

            // 2. Rotate to face destination FIRST
            if (dir != Vector3.zero)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }

            // 3. Move forward
            transform.position = Vector3.MoveTowards(transform.position, targetDestination.position, moveSpeed * Time.deltaTime);
        }
        else
        {
            isMoving = false;
            if (animator != null) animator.SetBool("Move", false);
        }
    }

    private void RotateTowards(Vector3 position)
    {
        Vector3 dir = (position - transform.position).normalized; dir.y = 0;
        if (dir != Vector3.zero) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), rotationSpeed * Time.deltaTime);
    }

    // Add this to MoveToTarget.cs
    public bool IsMoving() => isMoving;

    public void StopAndReset()
    {
        isMoving = false;
        SetHighlight(false);
        if (animator != null) animator.SetBool("Move", false);
    }
}