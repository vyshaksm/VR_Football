// FootballChapter1Manager.cs
using System;
using System.Collections;
using System.ComponentModel;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FootballChapter1Manager : MonoBehaviour
{
    [Header("Component Dependencies")]
    public ChapterScoringManager scoreManager;
    public Transform playerRig;

    [Header("3D Opponent Setup")]
    public GameObject opponentPrefab;
    private GameObject currentOpponent;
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
    public GameObject circlePrefab1;
    public GameObject circlePrefab2;
    private GameObject currentCircle1;
    private GameObject currentCircle2;
    public float holdCheckInterval = 0.1f;

    private Animator opponentAnimator;
    private string lastWrongAnimationTrigger = "";

    public enum ChapterState { WaitingToStart, Approaching, Decision1, Decision2, Holding, Complete }
    private ChapterState currentState = ChapterState.WaitingToStart;

    void Start()
    {
        scoreManager.chapterName = this.chapterName;
        ResetChapter();
    }

    public void ResetChapter()
    {
        StopAllCoroutines();

        currentState = ChapterState.WaitingToStart;

        // ? Ensure the opponent animator is reset to its default state on chapter reset
        if (opponentAnimator != null)
        {
            opponentAnimator.SetBool("Move", false); // Default/Idle state
        }
        if (currentOpponent != null) Destroy(currentOpponent);

        if (currentCircle1 != null) Destroy(currentCircle1);
        if (currentCircle2 != null) Destroy(currentCircle2);

        SetUIVisibility(chapterStartUI);

        scoreManager.ResetTotalScore();
        lastWrongAnimationTrigger = "";
    }

    public void StartChapter()
    {
        SetUIVisibility(null);
        SpawnOpponent();

        // Start Stage 1 Approach: Opponent starts from default and transitions to run
        StartCoroutine(ApproachRoutine(stage1StopDistance, StartDecision1, true));
    }

    // FootballChapter1Manager.cs (Modified SpawnOpponent method)

    private void SpawnOpponent()
    {
        // 1. Instantiate the opponent at the fixed spawn position
        currentOpponent = Instantiate(opponentPrefab, spawnPosition, Quaternion.identity);
        opponentAnimator = currentOpponent.GetComponent<Animator>();

        // ? Rotation Fix: Make the opponent face the player's position (playerRig)
        if (playerRig != null)
        {
            // LookAt makes the opponent's Z-axis face the player
            currentOpponent.transform.LookAt(playerRig.position);

            // Apply a 180-degree correction on the Y-axis to turn the model's visual front toward the player
            //currentOpponent.transform.rotation *= Quaternion.Euler(0, 180f, 0);

            // Ensure the opponent's rotation doesn't tilt on the X axis (pitch/roll)
            currentOpponent.transform.localEulerAngles = new Vector3(
                0,
                currentOpponent.transform.localEulerAngles.y,
                0
            );
        }

        // Ensure the opponent is in the default idle state
        if (opponentAnimator != null)
        {
            opponentAnimator.SetBool("Move", false);
        }

        // 2. Instantiate and parent the circle prefabs to the opponent
        if (circlePrefab1 != null)
        {
            currentCircle1 = Instantiate(circlePrefab1, currentOpponent.transform);
            // Set local position to origin of opponent (0, 0, 0)
            currentCircle1.transform.localPosition = Vector3.zero;
            currentCircle1.SetActive(false); // Keep hidden until Hold Stage
        }
        if (circlePrefab2 != null)
        {
            currentCircle2 = Instantiate(circlePrefab2, currentOpponent.transform);
            currentCircle2.transform.localPosition = Vector3.zero;
            currentCircle2.SetActive(false); // Keep hidden until Hold Stage
        }
    }

    // ? UNIFIED APPROACH ROUTINE ?
    // FootballChapter1Manager.cs (Modified ApproachRoutine)

    IEnumerator ApproachRoutine(float stoppingDistance, Action onCompletionAction, bool isInitialApproach)
    {
        currentState = ChapterState.Approaching;

        if (isInitialApproach && opponentAnimator != null)
        {
            opponentAnimator.SetBool("Move", true);
        }

        // Loop runs until the player closes the distance
        while (Vector3.Distance(currentOpponent.transform.position, playerRig.position) > stoppingDistance)
        {
            // ⭐ CRITICAL FIX: Check if the opponent has been destroyed
            if (currentOpponent == null)
            {
                yield break; // Exit the coroutine immediately if the object is gone
            }

            // Opponent moves towards the player
            currentOpponent.transform.position = Vector3.MoveTowards(
                currentOpponent.transform.position, playerRig.position, approachSpeed * Time.deltaTime);

            yield return null;
        }

        // Stop opponent movement animation only if it was started
        if (opponentAnimator != null)
        {
            opponentAnimator.SetBool("Move", false);
        }

        yield return new WaitForSeconds(0.2f);

        onCompletionAction?.Invoke();
    }

    // --- DECISION 1 ---

    private void StartDecision1()
    {
        currentState = ChapterState.Decision1;

        scoreManager.SetCurrentTimerUI(timerText1, timeBar1);
        SetUIVisibility(decisionUI1);

        scoreManager.StartExerciseTimer();

        StartCoroutine(MonitorTimerTimeoutRoutine(scoreManager.maxTimeAllowed, isLastExercise: false));
    }

    /// <summary>
    /// Handles the selection from the first set of 3 options.
    /// </summary>
    public void HandleDecision1(bool isCorrect, Image clickedImage, string animationTrigger)
    {
        scoreManager.SubmitAnswer(isCorrect, isLastExercise: false);

        Color feedbackColor = isCorrect ? correctBlinkColor : wrongBlinkColor;
        lastWrongAnimationTrigger = animationTrigger;

        StartCoroutine(ButtonBlinkRoutine(clickedImage, feedbackColor, () =>
        {
            SetUIVisibility(null);

            if (isCorrect)
            {
                // Correct: Play success animation, then start Stage 2 approach
                if (opponentAnimator != null && !string.IsNullOrEmpty(animationTrigger))
                {
                    opponentAnimator.SetTrigger(animationTrigger); // Using the success animation trigger passed
                }
                // Stage 2 approach loop waits for player movement and ends in idle
                StartCoroutine(ApproachRoutine(stage2StopDistance, StartDecision2, false));
            }
            else
            {
                // Wrong: Play specific failure animation and show restart screen
                StartCoroutine(WrongAnswerFeedbackRoutine());
            }
        }));
    }

    // --- DECISION 2 ---

    private void StartDecision2()
    {
        currentState = ChapterState.Decision2;

        scoreManager.SetCurrentTimerUI(timerText2, timeBar2);
        SetUIVisibility(decisionUI2);

        scoreManager.StartExerciseTimer();

        StartCoroutine(MonitorTimerTimeoutRoutine(scoreManager.maxTimeAllowed, isLastExercise: true));
    }

    /// <summary>
    /// Handles the selection from the second set of 2 options.
    /// </summary>
    public void HandleDecision2(bool isCorrect, Image clickedImage, string animationTrigger)
    {
        scoreManager.SubmitAnswer(isCorrect, isLastExercise: true);

        Color feedbackColor = isCorrect ? correctBlinkColor : wrongBlinkColor;
        lastWrongAnimationTrigger = animationTrigger;

        StartCoroutine(ButtonBlinkRoutine(clickedImage, feedbackColor, () =>
        {
            SetUIVisibility(null);

            if (isCorrect)
            {
                // Correct: Play success animation, then move to Hold Stage
                if (opponentAnimator != null && !string.IsNullOrEmpty(animationTrigger))
                {
                    opponentAnimator.SetTrigger(animationTrigger);
                }
                StartHoldStage();
            }
            else
            {
                // Wrong: Play specific failure animation and show restart screen
                StartCoroutine(WrongAnswerFeedbackRoutine());
            }
        }));
    }


    // --- FINAL STAGE: HOLD POSITION ---

    private void StartHoldStage()
    {
        currentState = ChapterState.Holding;

        if (currentCircle1 != null) currentCircle1.SetActive(true);
        if (currentCircle2 != null) currentCircle2.SetActive(true);

        StartCoroutine(HoldPositionRoutine());
    }

    IEnumerator HoldPositionRoutine()
    {
        if (currentOpponent == null || currentCircle1 == null || currentCircle2 == null)
        {
            ShowResults(false, "System Error: Hold objects missing.");
            yield break;
        }

        float holdTimer = 0f;

        float innerRadius = currentCircle1.transform.lossyScale.x / 2f;
        float outerRadius = currentCircle2.transform.lossyScale.x / 2f;

        float minRadius = Mathf.Min(innerRadius, outerRadius);
        float maxRadius = Mathf.Max(innerRadius, outerRadius);

        Vector3 centerPosition = currentOpponent.transform.position;
        centerPosition.y = playerRig.position.y;

        while (holdTimer < holdTimeRequired)
        {
            float playerDistance = Vector3.Distance(playerRig.position, centerPosition);

            if (playerDistance >= minRadius && playerDistance <= maxRadius)
            {
                holdTimer += holdCheckInterval;
            }
            else
            {
                holdTimer = Mathf.Max(0, holdTimer - holdCheckInterval * 0.5f);
            }

            yield return new WaitForSeconds(holdCheckInterval);
        }

        scoreManager.RecordFinalScore();
        ShowResults(true, $"Chapter Complete!\n\nTotal Score: {scoreManager.GetTotalScore()}");
    }


    // --- MONITORING & FEEDBACK ROUTINES ---

    IEnumerator MonitorTimerTimeoutRoutine(float maxTime, bool isLastExercise)
    {
        float timer = 0f;
        while (timer < maxTime)
        {
            yield return null;
            timer += Time.deltaTime;

            if (currentState != ChapterState.Decision1 && currentState != ChapterState.Decision2)
            {
                yield break;
            }
        }

        // Time ran out.
        scoreManager.SubmitAnswer(false, isLastExercise);

        lastWrongAnimationTrigger = "GenericFailure";

        StartCoroutine(TimeoutFeedbackRoutine());
    }

    IEnumerator TimeoutFeedbackRoutine()
    {
        SetUIVisibility(null);

        if (opponentAnimator != null && !string.IsNullOrEmpty(lastWrongAnimationTrigger))
        {
            opponentAnimator.SetTrigger(lastWrongAnimationTrigger);
        }

        yield return new WaitForSeconds(2.0f);

        scoreManager.RecordFinalScore();
        ShowResults(false, $"Time Out! Try Agrain\n\nTotal Score: {scoreManager.GetTotalScore()}");
    }

    IEnumerator WrongAnswerFeedbackRoutine()
    {
        if (opponentAnimator != null && !string.IsNullOrEmpty(lastWrongAnimationTrigger))
        {
            opponentAnimator.SetTrigger(lastWrongAnimationTrigger);
        }

        yield return new WaitForSeconds(2.0f);

        scoreManager.RecordFinalScore();
        ShowResults(false, $"Wrong Answer! Try Agrain\n\nTotal Score: {scoreManager.GetTotalScore()}");
    }

    IEnumerator ButtonBlinkRoutine(Image buttonImage, Color blinkColor, Action onComplete)
    {
        if (buttonImage == null)
        {
            onComplete?.Invoke();
            yield break;
        }

        Color defaultColor = normalColor;
        float blinkInterval = blinkDuration / (blinkCount * 2);

        buttonImage.color = defaultColor;
        yield return null;

        for (int i = 0; i < blinkCount; i++)
        {
            buttonImage.color = blinkColor;
            yield return new WaitForSeconds(blinkInterval);

            buttonImage.color = defaultColor;
            yield return new WaitForSeconds(blinkInterval);
        }

        buttonImage.color = defaultColor;
        onComplete?.Invoke();
    }

    private void ShowResults(bool chapterSuccess, string message)
    {
        currentState = ChapterState.Complete;
        SetUIVisibility(resultsUI);

        if (currentCircle1 != null) currentCircle1.SetActive(false);
        if (currentCircle2 != null) currentCircle2.SetActive(false);

        resultText.text = message;
    }

    private void SetUIVisibility(GameObject activeUI)
    {
        chapterStartUI.SetActive(false);
        decisionUI1.SetActive(false);
        decisionUI2.SetActive(false);
        resultsUI.SetActive(false);

        if (activeUI != null)
        {
            activeUI.SetActive(true);
        }
    }

    // --- UI BUTTON HOOKS ---

    public void OnRestartChapterClicked()
    {
        ResetChapter();
    }

    public void OnGoToChapterPanelClicked()
    {
        VRGameManager.Instance.TransitionToPanel(VRGameManager.Instance.ChapterPanel);
        resultsUI.SetActive(false);
    }
}