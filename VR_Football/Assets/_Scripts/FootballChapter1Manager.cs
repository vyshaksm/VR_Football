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
    public Transform playerRig; // Used for distance checking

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
    // ⭐ MODIFIED: Static references to the circle GameObjects in the scene/hierarchy
    [Tooltip("Assign the inner circle (min distance) GameObject.")]
    public GameObject circle1;
    [Tooltip("Assign the outer circle (max distance) GameObject.")]
    public GameObject circle2;

    // Removed: currentCircle1 and currentCircle2 private fields
    // Removed: circlePrefab1 and circlePrefab2 fields

    public float holdCheckInterval = 0.1f;

    private Animator opponentAnimator;
    private string lastWrongAnimationTrigger = "";

    public enum ChapterState { WaitingToStart, Approaching, Decision1, Decision2, Holding, Complete }
    private ChapterState currentState = ChapterState.WaitingToStart;

    void Awake()
    {
        if (currentOpponent != null)
        {
            opponentAnimator = currentOpponent.GetComponent<Animator>();
        }
        // Ensure static circles start inactive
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

        currentState = ChapterState.WaitingToStart;

        if (opponentAnimator != null)
        {
            opponentAnimator.SetBool("Move", false);
        }

        // Deactivate opponent and circles
        if (currentOpponent != null) currentOpponent.SetActive(true);
        if (circle1 != null) circle1.SetActive(false);
        if (circle2 != null) circle2.SetActive(false);

        currentOpponent.transform.position = spawnPosition;

        SetUIVisibility(chapterStartUI);

        scoreManager.ResetTotalScore();
        lastWrongAnimationTrigger = "";
    }

    public void StartChapter()
    {
        SetUIVisibility(null);
        SetupOpponent();

        StartCoroutine(ApproachRoutine(stage1StopDistance, StartDecision1, true));
    }

    private void SetupOpponent()
    {
        if (currentOpponent == null)
        {
            Debug.LogError("Current Opponent GameObject is not assigned in the Inspector!");
            return;
        }

        currentOpponent.SetActive(true);
        currentOpponent.transform.position = spawnPosition;

        if (playerRig != null)
        {
            currentOpponent.transform.LookAt(playerRig.position);

            currentOpponent.transform.localEulerAngles = new Vector3(
                0,
                currentOpponent.transform.localEulerAngles.y,
                0
            );
        }

        if (opponentAnimator != null)
        {
            opponentAnimator.SetBool("Move", false);
        }

        // Ensure static circles start hidden
        if (circle1 != null) circle1.SetActive(false);
        if (circle2 != null) circle2.SetActive(false);
    }

    // UNIFIED APPROACH ROUTINE 
    // FootballChapter1Manager.cs (Modified ApproachRoutine)

    // FootballChapter1Manager.cs (Final ApproachRoutine with Position Snap)

    // FootballChapter1Manager.cs (ApproachRoutine - INSTANT SNAP VERSION)

    // FootballChapter1Manager.cs (Modified ApproachRoutine)

    // FootballChapter1Manager.cs (Final ApproachRoutine with Corrected Snapping)

    IEnumerator ApproachRoutine(float stoppingDistance, Action onCompletionAction, bool isInitialApproach)
    {
        currentState = ChapterState.Approaching;

        if (opponentAnimator != null)
        {
            opponentAnimator.SetBool("Move", true);
        }

        // --- MOVEMENT LOOP ---
        while (currentOpponent != null && Vector3.Distance(currentOpponent.transform.position, playerRig.position) > stoppingDistance)
        {
            if (currentOpponent == null)
            {
                yield break;
            }

            // Opponent moves toward the player smoothly
            currentOpponent.transform.position = Vector3.MoveTowards(
                currentOpponent.transform.position, playerRig.position, approachSpeed * Time.deltaTime);

            // Keep opponent facing the player during movement
            currentOpponent.transform.LookAt(playerRig.position);
            currentOpponent.transform.localEulerAngles = new Vector3(0, currentOpponent.transform.localEulerAngles.y, 0);

            yield return null;
        }

        // --- CRITICAL SNAP EXECUTION (Guarantees exact stopping distance) ---

        // 1. Stop movement animation
        if (opponentAnimator != null)
        {
            opponentAnimator.SetBool("Move", false);
        }

        if (currentOpponent != null && playerRig != null)
        {
            // a) Calculate Direction Vector: Player -> Opponent (This is the vector we use to back away)
            // Vector pointing FROM the player TO the opponent's stop location.
            Vector3 directionFromPlayer = currentOpponent.transform.position - playerRig.position;
            directionFromPlayer.y = 0;
            directionFromPlayer.Normalize(); // This is the unit vector pointing away from the player.

            // b) Calculate the EXACT stopping position: Player pos PLUS the distance along the direction away from the player.
            Vector3 targetPosition = playerRig.position + directionFromPlayer * stoppingDistance;

            // c) Preserve the opponent's current Y height
            targetPosition.y = currentOpponent.transform.position.y;

            // d) SNAP: Force the opponent to this precise position
            currentOpponent.transform.position = targetPosition;

            // e) SNAP ROTATION: Ensure opponent faces the player after snapping
            currentOpponent.transform.LookAt(playerRig.position);
            currentOpponent.transform.localEulerAngles = new Vector3(0, currentOpponent.transform.localEulerAngles.y, 0);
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
                if (opponentAnimator != null && !string.IsNullOrEmpty(animationTrigger))
                {
                    opponentAnimator.SetTrigger(animationTrigger);
                }
                StartCoroutine(ApproachRoutine(stage2StopDistance, StartDecision2, false));
            }
            else
            {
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
                if (opponentAnimator != null && !string.IsNullOrEmpty(animationTrigger))
                {
                    opponentAnimator.SetTrigger(animationTrigger);
                }
                StartHoldStage();
            }
            else
            {
                StartCoroutine(WrongAnswerFeedbackRoutine());
            }
        }));
    }


    // --- FINAL STAGE: HOLD POSITION ---

    private void StartHoldStage()
    {
        currentState = ChapterState.Holding;

        // Activate the static circles
        if (circle1 != null) circle1.SetActive(true);
        if (circle2 != null) circle2.SetActive(true);

        StartCoroutine(HoldPositionRoutine());
    }

    IEnumerator HoldPositionRoutine()
    {
        // ⭐ Use static circle references for null check
        if (currentOpponent == null || circle1 == null || circle2 == null)
        {
            ShowResults(false, "System Error: Hold objects missing.");
            yield break;
        }

        float holdTimer = 0f;

        // ⭐ Calculate radii based on the static objects' world scale (lossyScale)
        // Note: Assumes circles are children of the opponent or placed at the opponent's position
        float innerRadius = circle1.transform.lossyScale.x / 2f;
        float outerRadius = circle2.transform.lossyScale.x / 2f;

        float minRadius = Mathf.Min(innerRadius, outerRadius);
        float maxRadius = Mathf.Max(innerRadius, outerRadius);

        // Get the center point (opponent's position)
        Vector3 centerPosition = currentOpponent.transform.position;
        centerPosition.y = playerRig.position.y; // Only check horizontal distance

        while (holdTimer < holdTimeRequired)
        {
            float playerDistance = Vector3.Distance(playerRig.position, centerPosition);

            // Check if the player is within the annulus (between min and max radius)
            if (playerDistance >= minRadius && playerDistance <= maxRadius)
            {
                holdTimer += holdCheckInterval;
            }
            else
            {
                // Penalize or reset timer if outside the zone
                holdTimer = Mathf.Max(0, holdTimer - holdCheckInterval * 0.5f);
            }

            yield return new WaitForSeconds(holdCheckInterval);
        }

        scoreManager.RecordFinalScore();
        ShowResults(true, $"Chapter Complete!\n\nTotal Score: {scoreManager.GetTotalScore()}");
    }


    // --- MONITORING & FEEDBACK ROUTINES (Unchanged) ---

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
        ShowResults(false, $"Time Out! Try Again\n\nTotal Score: {scoreManager.GetTotalScore()}");
    }

    IEnumerator WrongAnswerFeedbackRoutine()
    {
        if (opponentAnimator != null && !string.IsNullOrEmpty(lastWrongAnimationTrigger))
        {
            opponentAnimator.SetTrigger(lastWrongAnimationTrigger);
        }

        yield return new WaitForSeconds(2.0f);

        scoreManager.RecordFinalScore();
        ShowResults(false, $"Wrong Answer! Try Again\n\nTotal Score: {scoreManager.GetTotalScore()}");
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

        if (circle1 != null) circle1.SetActive(false); // ⭐ Use static circle references
        if (circle2 != null) circle2.SetActive(false); // ⭐ Use static circle references

        resultText.text = message;
    }

    private void SetUIVisibility(GameObject activeUI)
    {
        chapterStartUI.SetActive(false);
        decisionUI1.SetActive(false);
        decisionUI2.SetActive(false);
        resultsUI.SetActive(false);

        UIPositioner.Instance.PlaceBetweenPlayerAndOpponent(currentOpponent.transform);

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