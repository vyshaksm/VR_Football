using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class PassingChapter2 : MonoBehaviour
{
    public enum ChapterState { WaitingToStart, PassingSequence, WaitingForTurn, Decision, TacticalFlow, Complete }

    [Header("Goal & Highlighting")]
    public Transform goalTarget;
    public Outline goalHighlight;
    public Outline footballHighlight;

    [Header("Dependencies")]
    public ChapterScoringManager scoreManager;
    public Transform playerRig;
    public Transform playerCamera;
    public GameObject ball;

    [Header("Participants")]
    public GameObject goalkeeper;
    public GameObject teamPlayer1, teamPlayer2, supportPlayer3, supportPlayer4, correctTeammate,oppGoalkeeper;

    [Header("Lists (Fixed)")]
    public GameObject[] allTeammates;
    public GameObject[] allOpponents;

    [Header("Ball Physics")]
    public float rotationSpeed = 400.0f;
    public float passHeight = 0.8f;
    public float passDuration = 1.2f;
    public float ballFloorOffset = 0.15f;

    [Header("Decision Phase Settings")]
    public GameObject decisionUI;
    public TextMeshProUGUI timerText;
    public Image timeBar;
    public float decisionTimeLimit = 6.0f;
    public float lookSensitivity = 0.45f;
    public float fallbackTargetFocusHeight = 1.2f;

    [Header("UI Panels")]
    public GameObject chapterStartUI, resultsUI;
    public TMP_Text resultText;
    public GameObject returnToStartUI;

    [Header("Stage Parameters")]
    public string chapterName = "Chapter 2: Tactical Sequence";
    public Vector3 playerStartPosition = Vector3.zero;

    [Header("Proximity Settings")]
    public float defenderProximityThreshold = 1.5f; // Distance in meters
    private bool isProximityFailed = false;

    public GameObject ballReciever;

    private ChapterState currentState = ChapterState.WaitingToStart;
    private Dictionary<GameObject, (Vector3 pos, Quaternion rot)> startTransforms = new Dictionary<GameObject, (Vector3, Quaternion)>();
    private bool gazeFailed = false;
    private GameObject currentPasser;
    private float timeTakenToDecide = 0f;

    void Start() { scoreManager.chapterName = this.chapterName; ResetChapter(); }

    IEnumerator GlobalBallTrackingRoutine()
    {
        while (currentState != ChapterState.Complete)
        {
            if (ball != null)
            {
                foreach (GameObject p in allTeammates)
                {
                    if (p == null || p == playerRig.gameObject || p == currentPasser) continue;
                    MoveToTarget2 mtt = p.GetComponent<MoveToTarget2>();
                    if (mtt != null && mtt.IsMoving()) continue;
                    RotateTowards(p, ball.transform.position);
                }

                foreach (GameObject p in allOpponents)
                {
                    if (p == null || p == currentPasser) continue;
                    MoveToTarget2 mtt = p.GetComponent<MoveToTarget2>();
                    if (mtt != null && mtt.IsMoving()) continue;
                    RotateTowards(p, ball.transform.position);
                }
            }
            yield return null;
        }
    }

    private void RotateTowards(GameObject actor, Vector3 targetPos)
    {
        Vector3 direction = (targetPos - actor.transform.position).normalized; direction.y = 0;
        if (direction != Vector3.zero) actor.transform.rotation = Quaternion.Slerp(actor.transform.rotation, Quaternion.LookRotation(direction), rotationSpeed * Time.deltaTime);
    }

    public void ResetChapter()
    {
        StopAllCoroutines();
        currentState = ChapterState.WaitingToStart;
        playerRig.GetComponent<OVRPlayerController>().EnableRotation = false;
        gazeFailed = false;

        if (ball != null) ball.transform.SetParent(null);

        if (startTransforms.Count == 0) RecordInitialState();

        foreach (var entry in startTransforms)
        {
            entry.Key.transform.position = entry.Value.pos;
            entry.Key.transform.rotation = entry.Value.rot;
            if (entry.Key.TryGetComponent(out MoveToTarget2 mtt)) mtt.StopAndReset();
            if (entry.Key.TryGetComponent(out Rigidbody rb)) { rb.linearVelocity = Vector3.zero; rb.isKinematic = true; }
        }

        if (VRRecenter.Instance != null) VRRecenter.Instance.Recenter(playerStartPosition);
        if (footballHighlight != null) footballHighlight.enabled = false;
        if (goalHighlight != null) goalHighlight.enabled = false;

        scoreManager.ResetTotalScore();
        decisionUI.SetActive(false);
        if (returnToStartUI != null) returnToStartUI.SetActive(false);
        resultsUI.SetActive(false);
        SetUIVisibility(chapterStartUI);
    }

    void RecordInitialState()
    {
        foreach (GameObject go in allTeammates) if (go != null) startTransforms[go] = (go.transform.position, go.transform.rotation);
        foreach (GameObject go in allOpponents) if (go != null) startTransforms[go] = (go.transform.position, go.transform.rotation);
        if (goalkeeper != null) startTransforms[goalkeeper] = (goalkeeper.transform.position, goalkeeper.transform.rotation);
        if (ball != null) startTransforms[ball] = (ball.transform.position, ball.transform.rotation);
    }

    public void StartChapter()
    {
        AudioManager.Instance.PlayAudio(AudioManager.Instance.tryNotToBeClose);
        SetUIVisibility(null);
        if (footballHighlight != null) footballHighlight.enabled = true;
        currentState = ChapterState.PassingSequence;
        StartCoroutine(GlobalBallTrackingRoutine());
        StartCoroutine(ExecutePassingSequence());
        VRGameManager.Instance.StopTutorial();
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
        yield return StartCoroutine(PassBallRoutine(goalkeeper, teamPlayer1, false));
        AudioManager.Instance.PlayAudio(AudioManager.Instance.locateTheBall);
        yield return StartCoroutine(PassBallRoutine(teamPlayer1, teamPlayer2, false));
        yield return StartCoroutine(PassBallRoutine(teamPlayer2, ballReciever, true));

        if (gazeFailed) { ShowResults("Failed: You looked away!"); yield break; }
        if (footballHighlight != null) footballHighlight.enabled = false;

        //AudioManager.Instance.PlayAudio(AudioManager.Instance.optionSelection);
        playerRig.GetComponent<OVRPlayerController>().EnableRotation=true;

        TriggerTeamMove(1);
        currentState = ChapterState.WaitingForTurn;

        while (currentState == ChapterState.WaitingForTurn)
        {
            // PROXIMITY CHECK while turning
            if (IsTooCloseToOpponent())
            {
                ShowResults("FAILED! Too close to defender");
                StopAllCoroutines();
                yield break;
            }

            if (AreAllPlayersAtTarget()) break;
            yield return null;
        }

        yield return StartCoroutine(DecisionPhaseRoutine());
    }

    // Add this variable at the top with your other private variables

    IEnumerator DecisionPhaseRoutine()
    {
        currentState = ChapterState.Decision;
        decisionUI.SetActive(true);
        AudioManager.Instance.PlayAudio(AudioManager.Instance.optionSelection);
        scoreManager.StartExerciseTimer();
        float timer = decisionTimeLimit;

        while (timer > 0)
        {
            if (IsTooCloseToOpponent())
            {
                scoreManager.SubmitAnswer(false, true);
                ShowResults("FAILED! Too close to defender");
                StopAllCoroutines();
                yield break;
            }

            timer -= Time.deltaTime;
            timerText.text = timer.ToString("F1");
            timeBar.fillAmount = timer / decisionTimeLimit;

            UpdateHighlights();

            if (OVRInput.GetDown(OVRInput.Button.One) || OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger))
            {
                if (IsLookingAtGoal())
                {
                    AudioManager.Instance.PlayAudio(AudioManager.Instance.passing);
                    timeTakenToDecide = decisionTimeLimit - timer;
                    decisionUI.SetActive(false);
                    scoreManager.SubmitAnswer(false, true); // Mark as incorrect because they should have passed

                    // Send the ball to the goalkeeper
                    yield return StartCoroutine(PassBallRoutine(playerRig.gameObject, oppGoalkeeper, false));
                    ShowResults("FAILED! You shot at the keeper instead of passing.");
                    yield break;
                }

                // 2. THEN CHECK FOR TEAMMATES
                GameObject target = GetTeammateUnderGaze();
                if (target != null)
                {
                    AudioManager.Instance.PlayAudio(AudioManager.Instance.passing);
                    timeTakenToDecide = decisionTimeLimit - timer;
                    decisionUI.SetActive(false);

                    if (target == correctTeammate)
                    {
                        scoreManager.SubmitAnswer(true, true);
                        yield return StartCoroutine(TacticalFlowRoutine(target));
                    }
                    else
                    {
                        scoreManager.SubmitAnswer(false, true);
                        yield return StartCoroutine(PassBallRoutine(playerRig.gameObject, target, false));
                        ShowResults("FAILED! Wrong teammate choice.");
                    }
                    yield break;
                }
            }
            yield return null;
        }
        scoreManager.SubmitAnswer(false, true);
        ShowResults("TIME OUT!");
    }

    IEnumerator TacticalFlowRoutine(GameObject target)
    {
        yield return StartCoroutine(PassBallRoutine(playerRig.gameObject, target, false));

        ball.transform.SetParent(target.transform);
        ball.transform.localPosition = new Vector3(0, ballFloorOffset, 0.5f);

        Rigidbody rb = ball.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;

        TriggerTeamMove(2);

        bool stillMoving = true;
        while (stillMoving)
        {
            stillMoving = false;
            foreach (GameObject go in allTeammates)
            {
                if (go != null && go.TryGetComponent(out MoveToTarget2 mtt))
                {
                    if (mtt.IsMoving())
                    {
                        stillMoving = true;
                        break;
                    }
                }
            }
            yield return null;
        }

        ball.transform.SetParent(null);
        yield return new WaitForSeconds(0.5f);

        yield return StartCoroutine(PassBallRoutine(target, supportPlayer3, false));

        TriggerTeamMove(3);
        yield return new WaitForSeconds(1.0f);

        if (goalHighlight != null) goalHighlight.enabled = true;
        yield return StartCoroutine(PassBallRoutine(supportPlayer3, supportPlayer4, false));

        yield return new WaitForSeconds(0.5f);
        MoveToTarget2 shooterMtt = supportPlayer4.GetComponent<MoveToTarget2>();
        if (shooterMtt != null)
        {
            shooterMtt.ShootAtGoal(ball, goalTarget, 0.7f, () => {
                scoreManager.RecordFinalScore();
                AudioManager.Instance.PlayAudio(AudioManager.Instance.cheering);
                string msg = $"GOAL!\nDecision Time: {timeTakenToDecide:F2}s\nTotal Score: {scoreManager.GetTotalScore()}";
                ShowResults(msg);
                if (goalHighlight != null) goalHighlight.enabled = false;
            });
        }
    }

    IEnumerator PassBallRoutine(GameObject passer, GameObject receiver, bool requireGaze)
    {
        if (passer == null || receiver == null) yield break;
        currentPasser = passer;

        if (passer != playerRig.gameObject)
        {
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
        float elapsed = 0; float gazeOffTargetTimer = 0f; Vector3 startPos = ball.transform.position;
        Rigidbody rb = ball.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;

        while (elapsed < passDuration)
        {
            if (IsTooCloseToOpponent())
            {
                // We set a flag or trigger results immediately
                ShowResults("FAILED! Too close to defender");
                StopAllCoroutines(); // Stop the sequence immediately
                yield break;
            }

            float t = Mathf.SmoothStep(0, 1, elapsed / passDuration);
            Vector3 currentTarget = receiver.transform.position + (Vector3.up * ballFloorOffset);
            Vector3 currentPos = Vector3.Lerp(startPos, currentTarget, t);
            currentPos.y += Mathf.Sin(t * Mathf.PI) * passHeight;
            ball.transform.position = currentPos;

            if (requireGaze)
            {
                bool isLookingAtAction = IsTargetInView(ball.transform) || IsTargetInView(passer.transform) || IsTargetInView(receiver.transform);
                if (!isLookingAtAction)
                {
                    gazeOffTargetTimer += Time.deltaTime;
                    if (gazeOffTargetTimer >= 1.0f) gazeFailed = true;
                }
                else gazeOffTargetTimer = 0f;
            }
            elapsed += Time.deltaTime; yield return null;
        }

        ball.transform.position = receiver.transform.position + (Vector3.up * ballFloorOffset);
        if (rb != null) { rb.isKinematic = false; rb.linearVelocity = Vector3.zero; }
        currentPasser = null;
    }

    bool IsTargetInView(Transform target) => Vector3.Dot(playerCamera.forward, (GetTargetFocusPoint(target) - playerCamera.position).normalized) > 0.85f;

    void TriggerTeamMove(int stage)
    {
        foreach (GameObject go in allTeammates) if (go != null) go.GetComponent<MoveToTarget2>()?.MoveToStage(stage);
        foreach (GameObject go in allOpponents) if (go != null) go.GetComponent<MoveToTarget2>()?.MoveToStage(stage);
    }

    bool AreAllPlayersAtTarget()
    {
        foreach (GameObject go in allTeammates)
        {
            if (go != null && go.TryGetComponent(out MoveToTarget2 teammateMover) && teammateMover.IsMoving()) return false;
        }

        foreach (GameObject go in allOpponents)
        {
            if (go != null && go.TryGetComponent(out MoveToTarget2 opponentMover) && opponentMover.IsMoving()) return false;
        }

        return true;
    }

    void UpdateHighlights()
    {
        bool lookingAtGoal = IsLookingAtGoal();
        if (goalHighlight != null) goalHighlight.enabled = lookingAtGoal;

        GameObject bestTeammate = lookingAtGoal ? null : GetTeammateUnderGaze();

        foreach (GameObject t in allTeammates)
        {
            if (t == null) continue;
            MoveToTarget2 mtt = t.GetComponent<MoveToTarget2>();
            if (mtt != null) mtt.SetHighlight(t == bestTeammate);
        }
    }

    bool IsLookingAtGoal() => Vector3.Dot(playerCamera.forward, (goalTarget.position - playerCamera.position).normalized) > 0.97f;

    private GameObject GetTeammateUnderGaze()
    {
        GameObject best = null; float maxDot = lookSensitivity;
        foreach (GameObject t in allTeammates)
        {
            if (t == null || t == playerRig.gameObject || t.GetComponent<MoveToTarget2>() == null) continue;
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

    private void SetUIVisibility(GameObject activeUI)
    {
        if (chapterStartUI != null) chapterStartUI.SetActive(false);
        if (resultsUI != null) resultsUI.SetActive(false);
        if (returnToStartUI != null) returnToStartUI.SetActive(false);
        if (activeUI != null) activeUI.SetActive(true);
        UIPositioner.Instance.PlaceInFrontOfPlayer();
    }

    void ShowResults(string msg)
    {
        currentState = ChapterState.Complete;
        if (decisionUI != null) decisionUI.SetActive(false);

        // Updated to match Chapter 1 logic
        SetUIVisibility(resultsUI);
        resultText.text = msg;
    }

    public void OnRestartChapterClicked() => ResetChapter();
    public void OnGoToChapterPanelClicked() { VRGameManager.Instance.TransitionToPanel(VRGameManager.Instance.ChapterPanel);
        VRGameManager.Instance.DeactivateAllChapterContent(); resultsUI.SetActive(false); playerRig.GetComponent<OVRPlayerController>().EnableRotation = false;
    }

    public void RetrunToStartingPosition()
    {
        SetUIVisibility(returnToStartUI);
    }
}
