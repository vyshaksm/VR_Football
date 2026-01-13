using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using Unity.Mathematics;

public class PassingChapter1 : MonoBehaviour
{
    // ... (Enums and Headers remain the same) ...
    public enum ChapterState { WaitingToStart, PassingSequence, WaitingForTurn, Decision, Complete }

    [Header("Goal & Highlighting")]
    public Transform goalTarget;
    public Outline goalHighlight;

    [Header("Component Dependencies")]
    public ChapterScoringManager scoreManager;
    public Transform playerRig;
    public OVRPlayerController playerController;
    public Transform playerCamera;

    [Header("Participants")]
    public GameObject goalkeeper;
    public GameObject teamPlayer2;
    public GameObject teamPlayer5;
    public GameObject oppoGoalkeeper;
    public GameObject ball;

    [Header("Team Management")]
    public GameObject[] allTeammates;
    public GameObject[] allOpponents;
    public float rotationSpeed = 4.0f;

    [Header("Ball Physics")]
    public float passHeight = 0.8f;
    public float passDuration = 1.8f;
    public float ballFloorOffset = 0.15f;

    [Header("Decision Phase Settings")]
    public GameObject decisionUI;
    public TextMeshProUGUI timerText;
    public Image timeBar;
    public float decisionTimeLimit = 6.0f;
    public GameObject correctTeammate;

    [Header("VR Player Gaze Settings")]
    public float lookSensitivity = 0.45f;
    public float gazeSphereRadius = 2.0f;

    [Header("UI Panel References")]
    public GameObject chapterStartUI;
    public GameObject resultsUI;
    public TMP_Text resultText;

    [Header("Stage Parameters")]
    public string chapterName = "Chapter 4: Tactical Decision";
    public Vector3 playerStartPosition = Vector3.zero;

    private ChapterState currentState = ChapterState.WaitingToStart;
    private Dictionary<GameObject, Vector3> startPositions = new Dictionary<GameObject, Vector3>();
    private Dictionary<GameObject, Quaternion> startRotations = new Dictionary<GameObject, Quaternion>();
    private MoveToTarget lastHighlightedTeammate;
    private bool isInitialized = false;
    private bool gazeFailed = false; // ? TRACKS GAZE FAILURE

    void Start() { scoreManager.chapterName = this.chapterName; ResetChapter(); }

    // ... (InitializePositions, RecordPosition, ResetChapter, ResetPlayerObject, StartChapter remain the same) ...
    private void InitializePositions()
    {
        if (isInitialized) return;
        RecordPosition(goalkeeper); RecordPosition(teamPlayer2); RecordPosition(teamPlayer5);
        RecordPosition(ball);
        if (allTeammates != null) foreach (GameObject go in allTeammates) RecordPosition(go);
        if (allOpponents != null) foreach (GameObject go in allOpponents) RecordPosition(go);
        isInitialized = true;
    }

    private void RecordPosition(GameObject go) { if (go != null && !startPositions.ContainsKey(go)) { startPositions[go] = go.transform.position; startRotations[go] = go.transform.rotation; } }

    public void ResetChapter()
    {
        // 1. Kill all active passing/movement logic immediately
        StopAllCoroutines();

        InitializePositions();
        gazeFailed = false;

        if (ball != null)
        {
            Rigidbody rb = ball.GetComponent<Rigidbody>();
            if (rb != null)
            {
                // Fully neutralize physics
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true; // Stop physics from moving it during reset
            }

            if (startPositions.ContainsKey(ball))
            {
                ball.transform.position = startPositions[ball];
                ball.transform.rotation = startRotations[ball];
            }
        }

        // Reset Players
        foreach (var entry in startPositions)
        {
            if (entry.Key != null && entry.Key != ball)
                ResetPlayerObject(entry.Key);
        }

        if (VRRecenter.Instance != null) VRRecenter.Instance.Recenter(playerStartPosition);

        if (decisionUI != null) decisionUI.SetActive(false);
        if (goalHighlight != null) goalHighlight.enabled = false;

        currentState = ChapterState.WaitingToStart;
        SetUIVisibility(chapterStartUI);
        scoreManager.ResetTotalScore();
    }

    private void ResetPlayerObject(GameObject player)
    {
        player.transform.position = startPositions[player];
        player.transform.rotation = startRotations[player];
        MoveToTarget mtt = player.GetComponent<MoveToTarget>();
        if (mtt != null) mtt.StopAndReset();
        Animator anim = player.GetComponent<Animator>();
        if (anim != null) { anim.Play("Idle", 0, 0f); anim.SetBool("Move", false); }
    }

    public void StartChapter()
    {
        InitializePositions();
        SetUIVisibility(null);
        currentState = ChapterState.PassingSequence;
        StartCoroutine(GlobalBallTrackingRoutine());
        StartCoroutine(ExecutePassingSequence());
    }

    IEnumerator GlobalBallTrackingRoutine()
    {
        while (currentState != ChapterState.Complete)
        {
            if (ball != null)
            {
                // 1. Handle Teammates
                if (allTeammates != null)
                {
                    foreach (GameObject p in allTeammates)
                    {
                        if (p == null || p == playerRig.gameObject) continue;

                        // If the player is moving to a target, skip ball tracking 
                        // so they can face their destination.
                        MoveToTarget mtt = p.GetComponent<MoveToTarget>();
                        if (mtt != null && mtt.IsMoving())
                        {
                            continue;
                        }

                        RotateTowards(p, ball.transform.position);
                    }
                }

                // 2. Handle Opponents
                if (allOpponents != null)
                {
                    foreach (GameObject p in allOpponents)
                    {
                        if (p == null) continue;

                        // Opponents also need to face where they are running
                        MoveToTarget mtt = p.GetComponent<MoveToTarget>();
                        if (mtt != null && mtt.IsMoving())
                        {
                            continue;
                        }

                        RotateTowards(p, ball.transform.position);
                    }
                }
            }

            // Wait for the next frame
            yield return null;
        }
    }

    IEnumerator ExecutePassingSequence()
    {
        // Pass 1: GK to P2
        yield return StartCoroutine(PassBallRoutine(goalkeeper, teamPlayer2, true));
        if (gazeFailed) { ShowResults(false, "Failed!"); yield break; }

        // Pass 2: P2 to P5
        yield return StartCoroutine(PassBallRoutine(teamPlayer2, teamPlayer5, true));
        if (gazeFailed) { ShowResults(false, "Failed!"); yield break; }

        // Pass 3: P5 to VR Player
        yield return StartCoroutine(PassBallRoutine(teamPlayer5, playerRig.gameObject, true));
        if (gazeFailed) { ShowResults(false, "Failed!"); yield break; }

        // Start movement logic for other players
        TriggerFieldMovement();

        currentState = ChapterState.WaitingForTurn;

        // Capture the Y rotation the moment the player receives the ball
        float startYRotation = 0;
        float requiredTurnAngle = 90f; // Set this to the degrees you want (e.g., 90 for a shoulder check)

        while (currentState == ChapterState.WaitingForTurn)
        {
            // Calculate how far the player has turned from the start point
            float currentYRotation = playerCamera.eulerAngles.y;
            float degreesTurned = Mathf.Abs(Mathf.DeltaAngle(startYRotation, currentYRotation));

            // If turned more than the limit (either left or right), move to decision
            if (degreesTurned >= requiredTurnAngle)
            {
                break;
            }

            yield return null;
        }

        // Begin the Decision Phase (UI appears, timer starts)
        yield return StartCoroutine(DecisionPhaseRoutine());
    }
    // ? MODIFIED: Includes a 'requireGaze' check inside the movement loop
    IEnumerator PassBallRoutine(GameObject passer, GameObject receiver, bool requireGaze)
    {
        if (passer == null || receiver == null) yield break;

        if (passer != playerRig.gameObject)
        {
            Vector3 targetDir = (receiver.transform.position - passer.transform.position).normalized;
            targetDir.y = 0;
            Quaternion targetRotation = Quaternion.LookRotation(targetDir);

            // Add a 'timeout' so if it doesn't rotate perfectly in 1 second, it passes anyway
            float timeout = 0f;
            while (Quaternion.Angle(passer.transform.rotation, targetRotation) > 2.0f && timeout < 1.0f)
            {
                passer.transform.rotation = Quaternion.Slerp(
                    passer.transform.rotation,
                    targetRotation,
                    rotationSpeed * Time.deltaTime
                );
                timeout += Time.deltaTime;
                yield return null;
            }

            passer.transform.rotation = targetRotation;

            Animator anim = passer.GetComponent<Animator>();
            if (anim != null) anim.SetTrigger("Pass");
        }

        // Increase this slightly to ensure the animation "kick" frame is hit
        yield return new WaitForSeconds(0.25f);

        // Ball movement logic
        float elapsed = 0;
        Vector3 startPos = ball.transform.position;

        // Fix: Ensure the ball is kinematic DURING the flight so gravity doesn't fight the Lerp
        Rigidbody rb = ball.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;

        while (elapsed < passDuration)
        {
            float t = Mathf.SmoothStep(0, 1, elapsed / passDuration);
            Vector3 targetPos = receiver.transform.position + (Vector3.up * ballFloorOffset);
            Vector3 currentPos = Vector3.Lerp(startPos, targetPos, t);
            currentPos.y += Mathf.Sin(t * Mathf.PI) * passHeight;

            ball.transform.position = currentPos;

            if (requireGaze && !IsTargetInView(ball.transform) && !IsTargetInView(passer.transform) && !IsTargetInView(receiver.transform))
                gazeFailed = true;

            elapsed += Time.deltaTime;
            yield return null;
        }

        // End of pass: Set final position and turn physics back on
        ball.transform.position = receiver.transform.position + (Vector3.up * ballFloorOffset);
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
        }
    }

    // ... (DecisionPhaseRoutine, UpdateHighlights, IsLookingAtGoal, GetTeammateUnderGaze, RotateTowards remain the same) ...

    IEnumerator DecisionPhaseRoutine()
    {
        currentState = ChapterState.Decision;
        if (decisionUI != null) decisionUI.SetActive(true);
        float timer = decisionTimeLimit;

        while (timer > 0)
        {
            timer -= Time.deltaTime;
            if (timerText != null) timerText.text = timer.ToString("F1");
            if (timeBar != null) timeBar.fillAmount = timer / decisionTimeLimit;

            UpdateHighlights();

            if (OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger))
            {
                // FAIL: Shoot directly at goal
                if (IsLookingAtGoal())
                {
                    decisionUI.SetActive(false);
                    yield return StartCoroutine(PassBallRoutine(playerRig.gameObject, oppoGoalkeeper, false));
                    ShowResults(false, "You shot at the goal; the keeper saved it.");
                    yield break;
                }

                // CHECK: Pass to teammate
                GameObject targetGo = GetTeammateUnderGaze();
                if (targetGo != null)
                {
                    decisionUI.SetActive(false);
                    yield return StartCoroutine(PassBallRoutine(playerRig.gameObject, targetGo, false));

                    if (targetGo == correctTeammate)
                    {
                        MoveToTarget mtt = targetGo.GetComponent<MoveToTarget>();
                        mtt.ShootAtGoal(ball, goalTarget, 0.7f, () => {
                            scoreManager.RecordFinalScore();
                            ShowResults(true, "GOAL! Great vision and finish.");
                        });
                    }
                    else { ShowResults(false, "FAILED! Passed to a marked teammate."); }
                    yield break;
                }
            }
            yield return null;
        }
        ShowResults(false, "TIME OUT! You were tackled.");
    }

    void UpdateHighlights()
    {
        // 1. Check if the player is looking at the goal first
        bool lookingAtGoal = IsLookingAtGoal();

        // Toggle the goal highlight based on the check
        if (goalHighlight != null)
            goalHighlight.enabled = lookingAtGoal;

        // 2. Priority Logic: If looking at the goal, we DON'T look for teammates.
        // This prevents double-highlighting.
        GameObject bestTeammate = lookingAtGoal ? null : GetTeammateUnderGaze();

        // 3. Update teammate outlines
        foreach (GameObject t in allTeammates)
        {
            if (t == null) continue;
            MoveToTarget mtt = t.GetComponent<MoveToTarget>();
            if (mtt != null)
            {
                // If bestTeammate is null (because we are looking at the goal), 
                // all teammate highlights will turn off.
                mtt.SetHighlight(t == bestTeammate);
            }
        }
    }

    bool IsLookingAtGoal() => Vector3.Dot(playerCamera.forward, (goalTarget.position - playerCamera.position).normalized) > 0.97f;

    private GameObject GetTeammateUnderGaze()
    {
        GameObject best = null; float maxDot = lookSensitivity;
        foreach (GameObject t in allTeammates)
        {
            if (t == null || t == playerRig.gameObject || t.GetComponent<MoveToTarget>() == null) continue;
            float dot = Vector3.Dot(playerCamera.forward, (t.transform.position - playerCamera.position).normalized);
            if (dot > maxDot) { maxDot = dot; best = t; }
        }
        return best;
    }

    private void RotateTowards(GameObject actor, Vector3 targetPos)
    {
        Vector3 direction = (targetPos - actor.transform.position).normalized; direction.y = 0;
        if (direction != Vector3.zero) actor.transform.rotation = Quaternion.Slerp(actor.transform.rotation, Quaternion.LookRotation(direction), rotationSpeed * Time.deltaTime);
    }

    bool IsTargetInView(Transform target)
    {
        if (target == null) return false;

        // Use a SphereCast for tracking - it's okay if it "hits" more than one thing here
        // because we are only checking if it hits the SPECIFIC target we care about.
        Ray ray = new Ray(playerCamera.position, playerCamera.forward);
        if (Physics.SphereCast(ray, gazeSphereRadius, out RaycastHit hit, 50f))
        {
            if (hit.transform == target || hit.transform.IsChildOf(target)) return true;
        }

        // Fallback: Use a wider Dot Product for "Peripheral Vision"
        Vector3 toTarget = (target.position - playerCamera.position).normalized;
        return Vector3.Dot(playerCamera.forward, toTarget) > 0.85f; // Generous 30-degree cone
    }

    private void SetUIVisibility(GameObject activeUI)
    {
        if (chapterStartUI != null) chapterStartUI.SetActive(false);
        if (resultsUI != null) resultsUI.SetActive(false);
        if (activeUI != null) activeUI.SetActive(true);
        UIPositioner.Instance.PlaceInFrontOfPlayer();
    }

    private void ShowResults(bool success, string msg)
    {
        currentState = ChapterState.Complete;
        if (decisionUI != null) decisionUI.SetActive(false);
        SetUIVisibility(resultsUI);
        resultText.text = msg;
    }

    void TriggerFieldMovement()
    {
        MoveToTarget[] scripts = FindObjectsByType<MoveToTarget>(FindObjectsSortMode.None);
        foreach (MoveToTarget s in scripts) s.StartMovement(playerRig);
    }

    public void OnRestartChapterClicked() => ResetChapter();

    public void OnGoToChapterPanelClicked()
    {
        VRGameManager.Instance.TransitionToPanel(VRGameManager.Instance.ChapterPanel);
        VRRecenter.Instance.Recenter(Vector3.zero);
        VRGameManager.Instance.DeactivateAllChapterContent();
    }
}