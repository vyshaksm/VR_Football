using System.Collections;
using UnityEngine;

public class MoveToTarget2 : MonoBehaviour
{
    [Header("Highlight Settings")]
    public Outline highlightVisual;

    [Header("UI Settings")]
    public GameObject playerText;

    [Header("Movement Markers")]
    public Transform targetPosition;
    public Transform movePosition2;
    public Transform movePosition3;

    [Header("Movement Settings")]
    public float moveSpeed = 3.5f;
    public float rotationSpeed = 5.0f;

    private Animator animator;
    private bool isMoving = false;
    private Vector3 currentDestination;

    public bool IsMoving() => isMoving;

    void Awake()
    {
        animator = GetComponent<Animator>();
        if (playerText != null) playerText.SetActive(false);
    }

    public void SetHighlight(bool active)
    {
        if (highlightVisual != null) highlightVisual.enabled = active;
    }

    public void MoveToStage(int stageNumber)
    {
        Transform target = (stageNumber == 1) ? targetPosition : (stageNumber == 2 ? movePosition2 : movePosition3);

        if (target != null)
        {
            // Deactivate text when starting a new movement
            if (playerText != null) playerText.SetActive(false);

            currentDestination = target.position;
            isMoving = true;
            if (animator != null) animator.SetBool("Move", true);
        }
    }

    public void LookAtBall(Vector3 ballPos)
    {
        if (isMoving) return;

        Vector3 dir = (ballPos - transform.position).normalized;
        dir.y = 0;
        if (dir != Vector3.zero)
        {
            Quaternion targetRot = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }
    }

    void Update()
    {
        if (!isMoving) return;

        float distance = Vector3.Distance(transform.position, currentDestination);
        if (distance > 0.2f)
        {
            Vector3 dir = (currentDestination - transform.position).normalized;
            dir.y = 0;
            if (dir != Vector3.zero)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }
            transform.position = Vector3.MoveTowards(transform.position, currentDestination, moveSpeed * Time.deltaTime);
        }
        else
        {
            isMoving = false;
            if (animator != null) animator.SetBool("Move", false);

            // Activate text when target is reached
            if (playerText != null) playerText.SetActive(true);
        }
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
        while (elapsed < duration)
        {
            ball.transform.position = Vector3.Lerp(startPos, goal.position, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        ball.transform.position = goal.position;
        if (rb != null) rb.isKinematic = false;
        onGoalScored?.Invoke();
    }

    public void StopAndReset()
    {
        StopAllCoroutines();
        isMoving = false;
        SetHighlight(false);

        // Deactivate text on restart/reset
        if (playerText != null) playerText.SetActive(false);

        if (animator != null)
        {
            animator.SetBool("Move", false);
            animator.Play("Idle", 0, 0f);
        }
    }
}
