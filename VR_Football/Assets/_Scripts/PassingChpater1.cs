using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class PassingChapter1 : MonoBehaviour
{
    // ... (Enums and Headers remain the same) ...
    public enum ChapterState { WaitingToStart, PassingSequence, WaitingForTurn, Decision, Complete }

    [Header("Goal & Highlighting")]
    public Transform goalTarget;
    public GameObject goalHighlight;

    [Header("Component Dependencies")]
    public ChapterScoringManager scoreManager;
    public Transform playerRig;
    public OVRPlayerController playerController;
    public Transform playerCamera;

    [Header("Participants")]
    public GameObject goalkeeper;
    public GameObject teamPlayer2;
    public GameObject teamPlayer5;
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
        if (allTeammates != null) foreach (GameObject go in allTeammates) RecordPosition(go);
        if (allOpponents != null) foreach (GameObject go in allOpponents) RecordPosition(go);
        isInitialized = true;
    }

    private void RecordPosition(GameObject go) { if (go != null && !startPositions.ContainsKey(go)) { startPositions[go] = go.transform.position; startRotations[go] = go.transform.rotation; } }

    public void ResetChapter()
    {
        InitializePositions();
        StopAllCoroutines();
        gazeFailed = false; // Reset failure flag
        if (VRRecenter.Instance != null) VRRecenter.Instance.Recenter(playerStartPosition);
        foreach (var entry in startPositions) if (entry.Key != null) ResetPlayerObject(entry.Key);
        if (ball != null && goalkeeper != null) ball.transform.position = startPositions[goalkeeper] + (Vector3.up * ballFloorOffset);
        if (decisionUI != null) decisionUI.SetActive(false);
        if (goalHighlight != null) goalHighlight.SetActive(false);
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
                foreach (GameObject p in allTeammates) if (p != null && p != playerRig.gameObject) RotateTowards(p, ball.transform.position);
                foreach (GameObject p in allOpponents) if (p != null) RotateTowards(p, ball.transform.position);
            }
            yield return null;
        }
    }

    IEnumerator ExecutePassingSequence()
    {
        // ? PASS 1: GK to P2 (Chapter fails if player looks away)
        yield return StartCoroutine(PassBallRoutine(goalkeeper, teamPlayer2, true));
        if (gazeFailed) { ShowResults(false, "Failed! You weren't watching the play."); yield break; }

        // ? PASS 2: P2 to P5
        yield return StartCoroutine(PassBallRoutine(teamPlayer2, teamPlayer5, true));
        if (gazeFailed) { ShowResults(false, "Failed! You lost track of the ball."); yield break; }

        // ? PASS 3: P5 to VR Player
        yield return StartCoroutine(PassBallRoutine(teamPlayer5, playerRig.gameObject, true));
        if (gazeFailed) { ShowResults(false, "Failed! You weren't ready for the pass."); yield break; }

        currentState = ChapterState.WaitingForTurn;
        float initialY = playerCamera.eulerAngles.y;
        while (currentState == ChapterState.WaitingForTurn)
        {
            if (Mathf.Abs(Mathf.DeltaAngle(initialY, playerCamera.eulerAngles.y)) >= 145f) break;
            yield return null;
        }

        TriggerFieldMovement();
        yield return StartCoroutine(DecisionPhaseRoutine());
    }

    // ? MODIFIED: Includes a 'requireGaze' check inside the movement loop
    IEnumerator PassBallRoutine(GameObject passer, GameObject receiver, bool requireGaze)
    {
        if (passer == null || receiver == null) yield break;
        if (passer != playerRig.gameObject)
        {
            Animator anim = passer.GetComponent<Animator>();
            if (anim != null) anim.SetTrigger("Pass");
        }

        yield return new WaitForSeconds(0.15f);
        float elapsed = 0;
        Vector3 startPos = ball.transform.position;

        while (elapsed < passDuration)
        {
            float t = Mathf.SmoothStep(0, 1, elapsed / passDuration);
            Vector3 targetPos = receiver.transform.position + (Vector3.up * ballFloorOffset);
            Vector3 currentPos = Vector3.Lerp(startPos, targetPos, t);
            currentPos.y += Mathf.Sin(t * Mathf.PI) * passHeight;
            ball.transform.position = currentPos;

            // ? CONTINUOUS GAZE CHECK
            if (requireGaze && !IsTargetInView(ball.transform) && !IsTargetInView(passer.transform) && !IsTargetInView(receiver.transform))
            {
                gazeFailed = true; // Mark as failed if player looks away from the action
            }

            elapsed += Time.deltaTime;
            yield return null;
        }
        ball.transform.position = receiver.transform.position + (Vector3.up * ballFloorOffset);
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
                    yield return StartCoroutine(PassBallRoutine(playerRig.gameObject, goalkeeper, false));
                    ShowResults(false, "FAILED! You shot at the goal; the keeper saved it.");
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
        if (goalHighlight != null) goalHighlight.SetActive(IsLookingAtGoal());

        GameObject teammateGo = GetTeammateUnderGaze();
        MoveToTarget currentMtt = teammateGo?.GetComponent<MoveToTarget>();

        if (lastHighlightedTeammate != null && lastHighlightedTeammate != currentMtt)
            lastHighlightedTeammate.SetHighlight(false);

        if (currentMtt != null)
        {
            currentMtt.SetHighlight(true);
            lastHighlightedTeammate = currentMtt;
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
        if (Vector3.Dot(playerCamera.forward, (target.position - playerCamera.position).normalized) > lookSensitivity) return true;
        return Physics.SphereCast(new Ray(playerCamera.position, playerCamera.forward), gazeSphereRadius, out RaycastHit hit, 20f) && (hit.transform == target || hit.transform.IsChildOf(target));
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