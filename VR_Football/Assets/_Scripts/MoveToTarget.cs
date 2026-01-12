using System.Collections;
using UnityEngine;

public class MoveToTarget : MonoBehaviour
{
    [Header("Highlight Settings")]
    public GameObject highlightVisual; // Drag a 3D icon/glow child object here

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
        if (highlightVisual != null) highlightVisual.SetActive(active);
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
        // Face Goal
        Vector3 dir = (goal.position - transform.position).normalized;
        dir.y = 0;
        transform.rotation = Quaternion.LookRotation(dir);

        if (animator != null) animator.SetTrigger("Shoot");
        yield return new WaitForSeconds(0.25f); // Sync with kick frame

        float elapsed = 0;
        Vector3 startPos = ball.transform.position;
        while (elapsed < duration)
        {
            ball.transform.position = Vector3.Lerp(startPos, goal.position, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }
        ball.transform.position = goal.position;
        onGoalScored?.Invoke();
    }

    void Update()
    {
        if (!isMoving) return;

        if (Vector3.Distance(transform.position, targetDestination.position) > 0.3f)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetDestination.position, moveSpeed * Time.deltaTime);
            RotateTowards(targetDestination.position);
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

    public void StopAndReset()
    {
        isMoving = false;
        SetHighlight(false);
        if (animator != null) animator.SetBool("Move", false);
    }
}