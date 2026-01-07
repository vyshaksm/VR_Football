// FootballChapter1Manager.cs
using System;
using System.Collections;
using System.ComponentModel;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DefenceChapter1 : MonoBehaviour
{
    [Header("Component Dependencies")]
    public ChapterScoringManager scoreManager;
    public Transform playerRig;
    // ⭐ Add reference to the VR Controller
    public OVRPlayerController playerController;

    [Header("Player Settings")]
    public float reducedSpeedMultiplier = 0.33f; // One third speed
    public Vector3 playerStartPosition = Vector3.zero;

    [Header("3D Opponent Setup")]
    [Tooltip("Assign the opponent GameObject already placed in the scene.")]
    public GameObject currentOpponent;
    public Vector3 spawnPosition = new Vector3(0, 0, 5);
    public float approachSpeed = 1.0f;

    [Header("UI Panel References")]
    public GameObject chapterStartUI;
    public GameObject decisionUI1;
    public GameObject decisionUI2;
    public GameObject resultsUI;
    public TMP_Text resultText;

    [Header("Decision UI 1 Components")]
    public TextMeshProUGUI timerText1;
    public Image timeBar1;

    [Header("Decision UI 2 Components")]
    public TextMeshProUGUI timerText2;
    public Image timeBar2;

    [Header("Blink Settings")]
    public float blinkDuration = 0.5f;
    public Color correctBlinkColor = Color.green;
    public Color wrongBlinkColor = Color.red;
    public Color normalColor = new Color32(255, 255, 255, 255);
    public int blinkCount = 2;

    [Header("Stage Parameters")]
    public string chapterName = "Chapter 1: Take the Ball";
    public float stage1StopDistance = 2.0f;
    public float stage2StopDistance = 1.0f;
    public float holdTimeRequired = 5.0f;

    [Header("Hold Position Check")]
    public GameObject circle1;
    public GameObject circle2;
    public float holdCheckInterval = 0.1f;
    public float[] angleOffsets;
    private Animator opponentAnimator;
    private string lastWrongAnimationTrigger = "";

    public enum ChapterState { WaitingToStart, Approaching, Decision1, Decision2, Holding, LateralMove, Complete }
    private ChapterState currentState = ChapterState.WaitingToStart;

    void Awake()
    {
        if (currentOpponent != null)
        {
            opponentAnimator = currentOpponent.GetComponent<Animator>();
        }
        if (circle1 != null) circle1.SetActive(false);
        if (circle2 != null) circle2.SetActive(false);
    }

    void Start()
    {
        scoreManager.chapterName = this.chapterName;
        ResetChapter();
    }

    public void ResetChapter()
    {
        StopAllCoroutines();
        if (playerRig != null) playerRig.position = playerStartPosition;
        if (VRRecenter.Instance != null) VRRecenter.Instance.Recenter(playerStartPosition);

        currentState = ChapterState.WaitingToStart;

        if (playerController != null)
        {
            playerController.SetMoveScaleMultiplier(1.0f);
            playerController.enabled = true;
        }     

        if (currentOpponent != null)
        {
            currentOpponent.SetActive(true);

            opponentAnimator = currentOpponent.GetComponent<Animator>();

            if (opponentAnimator != null)
            {
                opponentAnimator.ResetTrigger(lastWrongAnimationTrigger);
                // 1. Force the Animator back to the "Idle" state immediately
                opponentAnimator.Play("Idle", 0, 0f);

                // 2. Turn off the "Move" boolean
                opponentAnimator.SetBool("Move", false);
            }

            currentOpponent.transform.position = spawnPosition;
            RotateOpponentToPlayer();
        }

        if (circle1 != null) circle1.SetActive(false);
        if (circle2 != null) circle2.SetActive(false);

        SetUIVisibility(chapterStartUI);
        scoreManager.ResetTotalScore();
        lastWrongAnimationTrigger = ""; // Clear the reference string
    }

    private void RotateOpponentToPlayer()
    {
        if (currentOpponent != null)
        {
            currentOpponent.transform.LookAt(playerRig.position);
            currentOpponent.transform.localEulerAngles = new Vector3(0, currentOpponent.transform.localEulerAngles.y, 0);
        }
    }

    public void StartChapter()
    {
        // ⭐ Reduce Player Speed when starting
        if (playerController != null)
        {
            playerController.SetMoveScaleMultiplier(reducedSpeedMultiplier);
        }

        SetUIVisibility(null);
        SetupOpponent();
        StartCoroutine(ApproachRoutine(stage1StopDistance, StartDecision1, true));
        VRRecenter.Instance.Recenter(playerStartPosition);
    }

    private void SetupOpponent()
    {
        if (currentOpponent == null) return;

        currentOpponent.SetActive(true);
        currentOpponent.transform.position = spawnPosition;

        if (playerRig != null)
        {
            currentOpponent.transform.LookAt(playerRig.position);
            currentOpponent.transform.localEulerAngles = new Vector3(0, currentOpponent.transform.localEulerAngles.y, 0);
        }

        if (opponentAnimator != null) opponentAnimator.SetBool("Move", false);
        if (circle1 != null) circle1.SetActive(false);
        if (circle2 != null) circle2.SetActive(false);
    }

    IEnumerator ApproachRoutine(float stoppingDistance, Action onCompletionAction, bool isInitialApproach)
    {
        currentState = ChapterState.Approaching;

        if (opponentAnimator != null) opponentAnimator.SetBool("Move", true);

        // Keep moving as long as we haven't reached the distance
        while (currentOpponent != null && Vector3.Distance(currentOpponent.transform.position, playerRig.position) > stoppingDistance)
        {
            // Smoothly move towards the target
            currentOpponent.transform.position = Vector3.MoveTowards(
                currentOpponent.transform.position,
                playerRig.position,
                approachSpeed * Time.deltaTime
            );

            // Update rotation
            currentOpponent.transform.LookAt(playerRig.position);
            currentOpponent.transform.localEulerAngles = new Vector3(0, currentOpponent.transform.localEulerAngles.y, 0);

            yield return null;
        }

        // Loop ended because we reached the stoppingDistance. 
        // Do NOT snap position here; let the natural loop end be the final position.

        if (opponentAnimator != null) opponentAnimator.SetBool("Move", false);

        // Stop Player movement control
        if (playerController != null)
        {
            playerController.enabled = false;
        }

        yield return new WaitForSeconds(0.2f);
        onCompletionAction?.Invoke();
    }

    private void StartDecision1()
    {
        currentState = ChapterState.Decision1;
        scoreManager.SetCurrentTimerUI(timerText1, timeBar1);
        SetUIVisibility(decisionUI1);
        scoreManager.StartExerciseTimer();
        StartCoroutine(MonitorTimerTimeoutRoutine(scoreManager.maxTimeAllowed, isLastExercise: false));
    }

    public void HandleDecision1(bool isCorrect, Image clickedImage, string animationTrigger)
    {
        // ⭐ Enable Player movement immediately after selection
        if (playerController != null) playerController.enabled = true;

        scoreManager.SubmitAnswer(isCorrect, isLastExercise: false);
        Color feedbackColor = isCorrect ? correctBlinkColor : wrongBlinkColor;
        lastWrongAnimationTrigger = animationTrigger;

        StartCoroutine(ButtonBlinkRoutine(clickedImage, feedbackColor, () =>
        {
            SetUIVisibility(null);
            if (isCorrect)
            {
                if (opponentAnimator != null && !string.IsNullOrEmpty(animationTrigger))
                    opponentAnimator.SetTrigger(animationTrigger);
                StartCoroutine(ApproachRoutine(stage2StopDistance, StartDecision2, false));
            }
            else StartCoroutine(WrongAnswerFeedbackRoutine());
        }));
    }

    private void StartDecision2()
    {
        currentState = ChapterState.Decision2;
        scoreManager.SetCurrentTimerUI(timerText2, timeBar2);
        SetUIVisibility(decisionUI2);
        scoreManager.StartExerciseTimer();
        StartCoroutine(MonitorTimerTimeoutRoutine(scoreManager.maxTimeAllowed, isLastExercise: true));
    }

    public void HandleDecision2(bool isCorrect, Image clickedImage, string animationTrigger)
    {
        // ⭐ Enable Player movement immediately after selection
        if (playerController != null) playerController.enabled = true;

        scoreManager.SubmitAnswer(isCorrect, isLastExercise: true);
        Color feedbackColor = isCorrect ? correctBlinkColor : wrongBlinkColor;
        lastWrongAnimationTrigger = animationTrigger;

        StartCoroutine(ButtonBlinkRoutine(clickedImage, feedbackColor, () =>
        {
            SetUIVisibility(null);
            if (isCorrect)
            {
                if (opponentAnimator != null && !string.IsNullOrEmpty(animationTrigger))
                    opponentAnimator.SetTrigger(animationTrigger);
                StartHoldStage();
            }
            else StartCoroutine(WrongAnswerFeedbackRoutine());
        }));
    }

    // --- FINAL STAGE: HOLD POSITION ---

    private void StartHoldStage()
    {
        currentState = ChapterState.Holding;

        // Ensure Player can move during the hold stage to find the position
        if (playerController != null) playerController.enabled = true;

        if (circle1 != null) circle1.SetActive(true);
        if (circle2 != null) circle2.SetActive(true);

        StartCoroutine(HoldPositionRoutine());
    }

    IEnumerator HoldPositionRoutine()
    {
        if (currentOpponent == null || circle1 == null || circle2 == null) yield break;

        float holdTimer = 0f;

        // Calculate the radii boundaries
        // circle1 is the "Too Close" inner boundary
        // circle2 is the "Too Far" outer boundary
        float innerRadius = circle1.transform.lossyScale.x / 2f;
        float outerRadius = circle2.transform.lossyScale.x / 2f;

        // Ensure we know which is which regardless of assignment order
        float minRadius = Mathf.Min(innerRadius, outerRadius);
        float maxRadius = Mathf.Max(innerRadius, outerRadius);

        while (holdTimer < holdTimeRequired)
        {
            Vector3 centerPosition = currentOpponent.transform.position;
            centerPosition.y = playerRig.position.y;
            float playerDistance = Vector3.Distance(playerRig.position, centerPosition);

            // Check if player is in the "Safe Zone" (Between circle1 and circle2)
            if (playerDistance >= minRadius && playerDistance <= maxRadius)
            {
                holdTimer += holdCheckInterval;
            }
            else
            {
                // ⭐ PLAYER LOST: Stepped out of the zone or into the opponent
                string failureReason = playerDistance < minRadius ?
                    "Too close to the opponent!" :
                    "You stepped out of the zone!";

                // Record current score (or zero for this stage) and show failure
                scoreManager.RecordFinalScore();
                ShowResults(false, $"{failureReason}\n\nChapter Failed!");
                yield break; // Exit the coroutine immediately
            }

            yield return new WaitForSeconds(holdCheckInterval);
        }

        // ⭐ PLAYER WON: Successfully held position for 5 seconds
        scoreManager.RecordFinalScore();
        ShowResults(true, $"Perfect Positioning!\n\nChapter Complete!\nTotal Score: {scoreManager.GetTotalScore()}");
    }

    IEnumerator MonitorTimerTimeoutRoutine(float maxTime, bool isLastExercise)
    {
        float timer = 0f;
        while (timer < maxTime)
        {
            yield return null;
            timer += Time.deltaTime;
            if (currentState != ChapterState.Decision1 && currentState != ChapterState.Decision2) yield break;
        }
        scoreManager.SubmitAnswer(false, isLastExercise);
        lastWrongAnimationTrigger = "GenericFailure";
        StartCoroutine(TimeoutFeedbackRoutine());
    }

    IEnumerator TimeoutFeedbackRoutine()
    {
        SetUIVisibility(null);
        if (opponentAnimator != null && !string.IsNullOrEmpty(lastWrongAnimationTrigger))
            opponentAnimator.SetTrigger(lastWrongAnimationTrigger);

        yield return new WaitForSeconds(2.0f);
        scoreManager.RecordFinalScore();
        ShowResults(false, $"Time Out! Try Again\n\nTotal Score: {scoreManager.GetTotalScore()}");
    }

    //IEnumerator WrongAnswerFeedbackRoutine()
    //{
    //    if (opponentAnimator != null && !string.IsNullOrEmpty(lastWrongAnimationTrigger))
    //        opponentAnimator.SetTrigger(lastWrongAnimationTrigger);

    //    yield return new WaitForSeconds(1.0f);
    //    scoreManager.RecordFinalScore();
    //    ShowResults(false, $"Wrong Answer! Try Again\n\nTotal Score: {scoreManager.GetTotalScore()}");
    //}

    IEnumerator WrongAnswerFeedbackRoutine()
    {
        currentState = ChapterState.LateralMove;

        if (opponentAnimator != null)
        {
            opponentAnimator.SetBool("Move", true);
        }
        float angle= angleOffsets[UnityEngine.Random.Range(0, angleOffsets.Length)];
        Vector3 movementDir = Quaternion.Euler(0, angle, 0) * Vector3.forward;

        // Force the opponent to look in the direction they are running
        currentOpponent.transform.rotation = Quaternion.LookRotation(movementDir);

        float duration = 1.0f; // How long they should run
        float elapsed = 0f;

        while (elapsed < duration)
        {
            // Move the opponent every frame
            currentOpponent.transform.position += movementDir * approachSpeed * Time.deltaTime;

            elapsed += Time.deltaTime;
            yield return null; // Wait for the next frame
        }
        scoreManager.RecordFinalScore();
        ShowResults(false, "Wrong Choice!");
    }

    IEnumerator ButtonBlinkRoutine(Image buttonImage, Color blinkColor, Action onComplete)
    {
        if (buttonImage == null) { onComplete?.Invoke(); yield break; }
        Color defaultColor = normalColor;
        float blinkInterval = blinkDuration / (blinkCount * 2);
        for (int i = 0; i < blinkCount; i++)
        {
            buttonImage.color = blinkColor;
            yield return new WaitForSeconds(blinkInterval);
            buttonImage.color = defaultColor;
            yield return new WaitForSeconds(blinkInterval);
        }
        onComplete?.Invoke();
    }

    private void ShowResults(bool chapterSuccess, string message)
    {
        currentState = ChapterState.Complete;
        SetUIVisibility(resultsUI);
        if (circle1 != null) circle1.SetActive(false);
        if (circle2 != null) circle2.SetActive(false);
        resultText.text = message;
    }

    private void SetUIVisibility(GameObject activeUI)
    {
        UIPositioner.Instance.PlaceBetweenPlayerAndOpponent(currentOpponent.transform);
        chapterStartUI.SetActive(false);
        decisionUI1.SetActive(false);
        decisionUI2.SetActive(false);
        resultsUI.SetActive(false);
        if (activeUI != null) activeUI.SetActive(true);
    }

    public void OnRestartChapterClicked() { ResetChapter(); }

    public void OnGoToChapterPanelClicked()
    {
        // ⭐ Reset Speed and Movement when leaving the chapter back to the main panel
        if (playerController != null)
        {
            playerController.SetMoveScaleMultiplier(1.0f);
            playerController.enabled = true;
        }

        VRGameManager.Instance.TransitionToPanel(VRGameManager.Instance.ChapterPanel);
        resultsUI.SetActive(false);
        VRRecenter.Instance.Recenter(Vector3.zero);
        currentOpponent.SetActive(false);
        VRGameManager.Instance.DeactivateAllChapterContent();
    }
}