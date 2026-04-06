using System.Collections;
using UnityEngine;

public class MoveToTarget : MonoBehaviour
{
    [Header("Highlight Settings")]
    public Outline highlightVisual;

    [Header("UI Settings")]
    public GameObject playerText; // Drag your Text GameObject here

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
        if (highlightVisual != null) highlightVisual.enabled = active;
    }

    public void StartMovement(Transform carrier)
    {
        if (targetDestination == null) return;

        // Ensure text is off when movement starts
        if (playerText != null) playerText.SetActive(false);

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
        if (rb != null) rb.isKinematic = true;

        Vector3 dir = (goal.position - transform.position).normalized;
        dir.y = 0;
        transform.rotation = Quaternion.LookRotation(dir);

        if (animator != null) animator.SetTrigger("Shoot");
        yield return new WaitForSeconds(0.25f);

        float elapsed = 0;
        Vector3 startPos = ball.transform.position;
        Vector3 targetPos = goal.position;

        while (elapsed < duration)
        {
            ball.transform.position = Vector3.Lerp(startPos, targetPos, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        ball.transform.position = targetPos;
        if (rb != null) rb.isKinematic = false;
        onGoalScored?.Invoke();
    }

    void Update()
    {
        if (!isMoving || targetDestination == null) return;

        float distance = Vector3.Distance(transform.position, targetDestination.position);

        if (distance > 0.3f)
        {
            Vector3 dir = (targetDestination.position - transform.position).normalized;
            dir.y = 0;

            if (dir != Vector3.zero)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }

            transform.position = Vector3.MoveTowards(transform.position, targetDestination.position, moveSpeed * Time.deltaTime);
        }
        else
        {
            isMoving = false;
            if (animator != null) animator.SetBool("Move", false);

            // NEW: Activate text when target is reached
            if (playerText != null) playerText.SetActive(true);
        }
    }

    private void RotateTowards(Vector3 position)
    {
        Vector3 dir = (position - transform.position).normalized; dir.y = 0;
        if (dir != Vector3.zero) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), rotationSpeed * Time.deltaTime);
    }

    public bool IsMoving() => isMoving;

    public void StopAndReset()
    {
        StopAllCoroutines();
        isMoving = false;
        SetHighlight(false);
        if (animator != null) animator.SetBool("Move", false);

        // NEW: Deactivate text when restarting/resetting
        if (playerText != null) playerText.SetActive(false);
    }
}
