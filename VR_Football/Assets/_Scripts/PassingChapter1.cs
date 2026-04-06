using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class PassingChapter1 : MonoBehaviour
{
    public enum ChapterState { WaitingToStart, PassingSequence, WaitingForTurn, Decision, Complete }

    [Header("Goal & Highlighting")]
    public Transform goalTarget;
    public Outline goalHighlight;
    public Outline footballHighlight;

    [Header("Component Dependencies")]
    public ChapterScoringManager scoreManager;
    public Transform playerRig;
    public OVRPlayerController playerController;
    public Transform playerCamera;

    [Header("Participants")]
    public GameObject goalkeeper;
    public GameObject teamPlayer1;
    public GameObject teamPlayer2;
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
    public float fallbackTargetFocusHeight = 1.2f;

    [Header("UI Panel References")]
    public GameObject chapterStartUI;
    public GameObject resultsUI;
    public TMP_Text resultText;
    public GameObject returnToStartUI;

    [Header("Stage Parameters")]
    public string chapterName = "Chapter 4: Tactical Decision";
    public Vector3 playerStartPosition = Vector3.zero;

    [Header("Proximity Settings")]
    public float defenderProximityThreshold = 1.5f; // Distance in meters
    private bool isProximityFailed = false;

    public GameObject ballReciever;

    private ChapterState currentState = ChapterState.WaitingToStart;
    private Dictionary<GameObject, Vector3> startPositions = new Dictionary<GameObject, Vector3>();
    private Dictionary<GameObject, Quaternion> startRotations = new Dictionary<GameObject, Quaternion>();
    private bool isInitialized = false;
    private bool gazeFailed = false;
    private GameObject currentPasser;
    private float timeTakenToDecide = 0f;

    void Start() { scoreManager.chapterName = this.chapterName; ResetChapter(); }

    private void InitializePositions()
    {
        if (isInitialized) return;
        RecordPosition(goalkeeper); RecordPosition(teamPlayer1); RecordPosition(teamPlayer2);
        RecordPosition(ball);
        if (allTeammates != null) foreach (GameObject go in allTeammates) RecordPosition(go);
        if (allOpponents != null) foreach (GameObject go in allOpponents) RecordPosition(go);
        isInitialized = true;
    }

    private void RecordPosition(GameObject go) { if (go != null && !startPositions.ContainsKey(go)) { startPositions[go] = go.transform.position; startRotations[go] = go.transform.rotation; } }

    public void ResetChapter()
    {
        StopAllCoroutines();
        playerRig.GetComponent<OVRPlayerController>().EnableRotation = false;
        InitializePositions();
        gazeFailed = false;

        if (footballHighlight != null) footballHighlight.enabled = false;

        if (ball != null)
        {
            ball.transform.SetParent(null);

            Rigidbody rb = ball.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
            }

            if (startPositions.ContainsKey(ball))
            {
                ball.transform.position = startPositions[ball];
                ball.transform.rotation = startRotations[ball];
            }
        }

        foreach (var entry in startPositions)
        {
            if (entry.Key != null && entry.Key != ball)
                ResetPlayerObject(entry.Key);
        }

        if (VRRecenter.Instance != null) VRRecenter.Instance.Recenter(playerStartPosition);
        if (decisionUI != null) decisionUI.SetActive(false);
        if (returnToStartUI != null) returnToStartUI.SetActive(false);
        resultsUI.SetActive(false);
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
        AudioManager.Instance.PlayAudio(AudioManager.Instance.tryNotToBeClose);
        InitializePositions();
        SetUIVisibility(null);

        if (footballHighlight != null) footballHighlight.enabled = true;

        currentState = ChapterState.PassingSequence;
        StartCoroutine(GlobalBallTrackingRoutine());
        StartCoroutine(ExecutePassingSequence());
        VRGameManager.Instance.StopTutorial();
    }

    IEnumerator GlobalBallTrackingRoutine()
    {
        while (currentState != ChapterState.Complete)
        {
            if (ball != null)
            {
                foreach (GameObject p in allTeammates)
                {
                    if (p == null || p == playerRig.gameObject || p == currentPasser) continue;
                    MoveToTarget mtt = p.GetComponent<MoveToTarget>();
                    if (mtt != null && mtt.IsMoving()) continue;
                    RotateTowards(p, ball.transform.position);
                }

                foreach (GameObject p in allOpponents)
                {
                    if (p == null || p == currentPasser) continue;
                    MoveToTarget mtt = p.GetComponent<MoveToTarget>();
                    if (mtt != null && mtt.IsMoving()) continue;
                    RotateTowards(p, ball.transform.position);
                }
            }
            yield return null;
        }
    }

    private bool IsTooCloseToOpponent()
    {
        if (playerRig == null) return false;

        // Calculate the distance on the XZ plane (ignoring height) 
        // between the current position and the fixed playerStartPosition
        float distanceMoved = Vector3.Distance(
            new Vector3(playerRig.position.x, 0, playerRig.position.z),
            new Vector3(playerStartPosition.x, 0, playerStartPosition.z)
        );

        // If the player moves further than the threshold (e.g., 1.5m), return true
        return distanceMoved > defenderProximityThreshold;
    }

    IEnumerator ExecutePassingSequence()
    {
        AudioManager.Instance.PlayAudio(AudioManager.Instance.positionYourself);
        // Passes 1 and 2: requireGaze is FALSE so the player can scan the field
        yield return StartCoroutine(PassBallRoutine(goalkeeper, teamPlayer1, false));
        //if (gazeFailed) { ShowResults(false, "Failed!"); yield break; }

        AudioManager.Instance.PlayAudio(AudioManager.Instance.locateTheBall);
        yield return StartCoroutine(PassBallRoutine(teamPlayer1, teamPlayer2, false));
        //if (gazeFailed) { ShowResults(false, "Failed!"); yield break; }

        // Pass 3: requireGaze is TRUE. Player must watch the ball coming to them.
        yield return StartCoroutine(PassBallRoutine(teamPlayer2, ballReciever, true)); ;
        if (gazeFailed) { ShowResults(false, "Failed: You looked away!"); yield break; }

        //AudioManager.Instance.PlayAudio(AudioManager.Instance.optionSelection);
        playerRig.GetComponent<OVRPlayerController>().EnableRotation = true;

        if (footballHighlight != null) footballHighlight.enabled = false;

        TriggerFieldMovement();
        currentState = ChapterState.WaitingForTurn;

        while (currentState == ChapterState.WaitingForTurn)
        {
            if (IsTooCloseToOpponent())
            {
                scoreManager.SubmitAnswer(false, true);
                ShowResults(false, "Failed: Too close to defender!");
                StopAllCoroutines();
                yield break;
            }

            if (AreAllFieldMoversAtTarget()) break;
            yield return null;
        }

        yield return StartCoroutine(DecisionPhaseRoutine());
    }

    IEnumerator PassBallRoutine(GameObject passer, GameObject receiver, bool requireGaze)
    {
        if (passer == null || receiver == null) yield break;
        currentPasser = passer;

        if (passer != playerRig.gameObject)
        {
            // ... (Rotation logic remains identical) ...
            Vector3 targetDir = (receiver.transform.position - passer.transform.position).normalized;
            targetDir.y = 0;

            if (targetDir != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(targetDir);
                float timeout = 0f;
                while (Quaternion.Angle(passer.transform.rotation, targetRotation) > 0.1f && timeout < 0.5f)
                {
                    passer.transform.rotation = Quaternion.RotateTowards(passer.transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
                    timeout += Time.deltaTime;
                    yield return null;
                }
                passer.transform.rotation = targetRotation;
            }

            Animator anim = passer.GetComponent<Animator>();
            if (anim != null) { anim.SetTrigger("Pass"); anim.Update(0); }
        }

        yield return new WaitForSeconds(0.25f);

        float elapsed = 0;
        float gazeOffTargetTimer = 0f; // Track how long the player has looked away
        Vector3 startPos = ball.transform.position;
        Rigidbody rb = ball.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;

        while (elapsed < passDuration)
        {
            if (IsTooCloseToOpponent())
            {
                scoreManager.SubmitAnswer(false, true);
                ShowResults(false, "Failed: Too close to defender!");
                StopAllCoroutines();
                yield break;
            }

            float t = Mathf.SmoothStep(0, 1, elapsed / passDuration);
            Vector3 currentTarget = receiver.transform.position + (Vector3.up * ballFloorOffset);
            Vector3 currentPos = Vector3.Lerp(startPos, currentTarget, t);
            currentPos.y += Mathf.Sin(t * Mathf.PI) * passHeight;
            ball.transform.position = currentPos;

            // --- NEW GAZE GRACE PERIOD LOGIC ---
            if (requireGaze)
            {
                // Check if player is NOT looking at the ball, passer, or receiver
                bool isLookingAtAction = IsTargetInView(ball.transform) || IsTargetInView(passer.transform) || IsTargetInView(receiver.transform);

                if (!isLookingAtAction)
                {
                    gazeOffTargetTimer += Time.deltaTime;
                    // If they haven't looked back within 2 seconds, fail them
                    if (gazeOffTargetTimer >= 1.0f)
                    {
                        gazeFailed = true;
                    }
                }
                else
                {
                    // Reset the timer if they look back at the ball
                    gazeOffTargetTimer = 0f;
                }
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        ball.transform.position = receiver.transform.position + (Vector3.up * ballFloorOffset);
        if (rb != null) { rb.isKinematic = false; rb.linearVelocity = Vector3.zero; }
        currentPasser = null;
    }

    IEnumerator DecisionPhaseRoutine()
    {
        currentState = ChapterState.Decision;
        if (decisionUI != null) decisionUI.SetActive(true);
        AudioManager.Instance.PlayAudio(AudioManager.Instance.optionSelection);

        // 1. Start the timer for score calculation (Missing in your original code)
        scoreManager.StartExerciseTimer();

        float timer = decisionTimeLimit;

        while (timer > 0)
        {
            if (IsTooCloseToOpponent())
            {
                scoreManager.SubmitAnswer(false, true);
                ShowResults(false, "Failed: Too close to defender!");
                StopAllCoroutines();
                yield break;
            }

            timer -= Time.deltaTime;
            if (timerText != null) timerText.text = timer.ToString("F1");
            if (timeBar != null) timeBar.fillAmount = timer / decisionTimeLimit;

            UpdateHighlights();

            if (OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger))
            {
                timeTakenToDecide = decisionTimeLimit - timer;

                if (IsLookingAtGoal())
                {
                    AudioManager.Instance.PlayAudio(AudioManager.Instance.passing);
                    // 2. Submit wrong answer to finalize 0 points
                    scoreManager.SubmitAnswer(false, true);
                    decisionUI.SetActive(false);
                    yield return StartCoroutine(PassBallRoutine(playerRig.gameObject, oppoGoalkeeper, false));
                    ShowResults(false, "You shot at the keeper instead of passing.");
                    yield break;
                }

                GameObject targetGo = GetTeammateUnderGaze();
                if (targetGo != null)
                {
                    AudioManager.Instance.PlayAudio(AudioManager.Instance.passing);
                    decisionUI.SetActive(false);
                    yield return StartCoroutine(PassBallRoutine(playerRig.gameObject, targetGo, false));

                    if (targetGo == correctTeammate)
                    {
                        // 3. Submit correct answer to calculate speed-based points
                        scoreManager.SubmitAnswer(true, true);

                        MoveToTarget mtt = targetGo.GetComponent<MoveToTarget>();
                        mtt.ShootAtGoal(ball, goalTarget, 0.7f, () => {
                            scoreManager.RecordFinalScore();
                            AudioManager.Instance.PlayAudio(AudioManager.Instance.cheering);
                            string msg = $"GOAL!\nDecision Time: {timeTakenToDecide:F2}s\nTotal Score: {scoreManager.GetTotalScore()}";
                            ShowResults(true,msg);
                        });
                    }
                    else
                    {
                        // 4. Submit wrong answer for passing to wrong person
                        scoreManager.SubmitAnswer(false, true);
                        ShowResults(false, "FAILED! Wrong teammate choice.");
                    }
                    yield break;
                }
            }
            yield return null;
        }

        // 5. Submit failure for Time Out
        scoreManager.SubmitAnswer(false, true);
        ShowResults(false, "TIME OUT!");
    }

    void UpdateHighlights()
    {
        bool lookingAtGoal = IsLookingAtGoal();
        if (goalHighlight != null) goalHighlight.enabled = lookingAtGoal;

        GameObject bestTeammate = lookingAtGoal ? null : GetTeammateUnderGaze();

        foreach (GameObject t in allTeammates)
        {
            if (t == null) continue;
            MoveToTarget mtt = t.GetComponent<MoveToTarget>();
            if (mtt != null) mtt.SetHighlight(t == bestTeammate);
        }
    }

    bool IsLookingAtGoal() => Vector3.Dot(playerCamera.forward, (goalTarget.position - playerCamera.position).normalized) > 0.97f;

    private GameObject GetTeammateUnderGaze()
    {
        GameObject best = null; float maxDot = lookSensitivity;
        foreach (GameObject t in allTeammates)
        {
            if (t == null || t == playerRig.gameObject || t.GetComponent<MoveToTarget>() == null) continue;
            float dot = Vector3.Dot(playerCamera.forward, (GetTargetFocusPoint(t.transform) - playerCamera.position).normalized);
            if (dot > maxDot) { maxDot = dot; best = t; }
        }
        return best;
    }

    private Vector3 GetTargetFocusPoint(Transform target)
    {
        if (target == null) return Vector3.zero;

        Collider targetCollider = target.GetComponentInChildren<Collider>();
        if (targetCollider != null) return targetCollider.bounds.center;

        Renderer targetRenderer = target.GetComponentInChildren<Renderer>();
        if (targetRenderer != null) return targetRenderer.bounds.center;

        return target.position + Vector3.up * fallbackTargetFocusHeight;
    }

    private void RotateTowards(GameObject actor, Vector3 targetPos)
    {
        Vector3 direction = (targetPos - actor.transform.position).normalized; direction.y = 0;
        if (direction != Vector3.zero) actor.transform.rotation = Quaternion.Slerp(actor.transform.rotation, Quaternion.LookRotation(direction), rotationSpeed * Time.deltaTime);
    }

    bool IsTargetInView(Transform target)
    {
        if (target == null) return false;

        Vector3 focusPoint = GetTargetFocusPoint(target);
        Ray ray = new Ray(playerCamera.position, playerCamera.forward);
        if (Physics.SphereCast(ray, gazeSphereRadius, out RaycastHit hit, 50f))
        {
            if (hit.transform == target || hit.transform.IsChildOf(target)) return true;
        }
        Vector3 toTarget = (focusPoint - playerCamera.position).normalized;
        return Vector3.Dot(playerCamera.forward, toTarget) > 0.85f;
    }

    private void SetUIVisibility(GameObject activeUI)
    {
        if (chapterStartUI != null) chapterStartUI.SetActive(false);
        if (resultsUI != null) resultsUI.SetActive(false);
        if (returnToStartUI != null) returnToStartUI.SetActive(false);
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

    bool AreAllFieldMoversAtTarget()
    {
        MoveToTarget[] scripts = FindObjectsByType<MoveToTarget>(FindObjectsSortMode.None);
        foreach (MoveToTarget script in scripts)
        {
            if (script != null && script.IsMoving()) return false;
        }

        return true;
    }

    public void OnRestartChapterClicked() => ResetChapter();

    public void OnGoToChapterPanelClicked()
    {
        VRRecenter.Instance.Recenter(Vector3.zero);
        VRGameManager.Instance.TransitionToPanel(VRGameManager.Instance.ChapterPanel);
        if (UIPositioner.Instance != null) UIPositioner.Instance.PlaceInFrontOfPlayer();
        VRGameManager.Instance.DeactivateAllChapterContent();
        resultsUI.SetActive(false);
        playerRig.GetComponent<OVRPlayerController>().EnableRotation = false;
    }

    public void RetrunToStartingPosition()
    {
        SetUIVisibility(returnToStartUI);
    }
}
