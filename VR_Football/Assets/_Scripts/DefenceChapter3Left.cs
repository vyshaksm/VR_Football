using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DefenceChapter3Left : MonoBehaviour
{
    public enum ChapterState { WaitingToStart, InitialMove, Decision1, LateralMove, Decision2, Holding, Complete }

    [Header("Component Dependencies")]
    public ChapterScoringManager scoreManager;
    public Transform playerRig;
    public OVRPlayerController playerController;
    public Transform rightOffsetPoint;

    [Header("Player Settings")]
    public float reducedSpeedMultiplier = 0.33f;
    public Vector3 playerStartPosition = Vector3.zero;

    [Header("Supporting Player Setup")]
    public Transform supportingPlayer;
    public float supportMoveSpeed = 5.0f;
    public float stealTriggerDistance = 1.2f;

    [Header("3D Opponent Setup")]
    public GameObject currentOpponent;
    public Vector3 spawnPosition = new Vector3(0, 0, 5);
    public float approachSpeed = 2.5f;

    [Header("Chapter 3 Specifics")]
    public float leftAngleOffset = -45f; // Ensures movement is 45 degrees to the left
    public float reactionTimeLimit = 1.0f;

    [Header("UI Panel References")]
    public GameObject chapterStartUI;
    public GameObject decisionUI1;
    public GameObject decisionUI2;
    public GameObject resultsUI;
    public TMP_Text resultText;

    [Header("Decision UI Components")]
    public TextMeshProUGUI timerText1;
    public Image timeBar1;
    public TextMeshProUGUI timerText2;
    public Image timeBar2;

    [Header("Stage Parameters")]
    public string chapterName = "Chapter 3: Cover Defense Left";
    public float stage1StopDistance = 2.0f;
    public float stage2StopDistance = 1.5f;
    public float holdTimeRequired = 5.0f;

    [Header("Hold Position Check")]
    public GameObject circle1;
    public GameObject circle2;
    public float holdCheckInterval = 0.1f;

    private Animator opponentAnimator;
    private Animator supportAnimator;
    private ChapterState currentState = ChapterState.WaitingToStart;
    private Coroutine timerCoroutine;
    private Vector3 supportWorldStartPosition;

    void Awake()
    {
        if (currentOpponent != null) opponentAnimator = currentOpponent.GetComponent<Animator>();
        if (supportingPlayer != null)
        {
            supportAnimator = supportingPlayer.GetComponent<Animator>();
            supportWorldStartPosition = supportingPlayer.position;
        }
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

        if (opponentAnimator != null) { opponentAnimator.SetBool("Move", false); opponentAnimator.Play("Idle"); }

        if (supportingPlayer != null)
        {
            supportingPlayer.gameObject.SetActive(true);
            supportingPlayer.position = supportWorldStartPosition;
            if (supportAnimator != null) { supportAnimator.SetBool("Move", false); supportAnimator.Play("Idle"); }
            supportingPlayer.LookAt(currentOpponent.transform);
        }

        if (currentOpponent != null)
        {
            currentOpponent.SetActive(true);
            currentOpponent.transform.position = spawnPosition;
            RotateOpponentToPlayer();
        }

        if (circle1 != null) circle1.SetActive(false);
        if (circle2 != null) circle2.SetActive(false);

        SetUIVisibility(chapterStartUI);
        scoreManager.ResetTotalScore();
    }

    public void StartChapter()
    {
        if (playerController != null) playerController.SetMoveScaleMultiplier(reducedSpeedMultiplier);
        SetUIVisibility(null);
        SetupOpponent();
        StartCoroutine(InitialApproachWithSupport());
    }

    private void SetupOpponent()
    {
        currentOpponent.SetActive(true);
        currentOpponent.transform.position = spawnPosition;
        RotateOpponentToPlayer();
    }

    // --- STAGE 1 ---
    IEnumerator InitialApproachWithSupport()
    {
        currentState = ChapterState.InitialMove;
        opponentAnimator.SetBool("Move", true);
        if (supportAnimator != null) supportAnimator.SetBool("Move", true);

        // Vector calculation for diagonal left
        Vector3 diagonalDir = Quaternion.Euler(0, leftAngleOffset, 0) * Vector3.forward;

        float reactionTimer = 0f;
        bool hasMovedCorrectly = false;

        while (currentOpponent != null)
        {
            float distToPlayer = Vector3.Distance(currentOpponent.transform.position, playerRig.position);

            // Move Opponent Diagonally Left
            currentOpponent.transform.position += diagonalDir * approachSpeed * Time.deltaTime;
            currentOpponent.transform.rotation = Quaternion.LookRotation(diagonalDir);

            // Support runs to child point
            supportingPlayer.position = Vector3.MoveTowards(supportingPlayer.position, rightOffsetPoint.position, supportMoveSpeed * Time.deltaTime);
            supportingPlayer.LookAt(currentOpponent.transform);

            // Check Input: Must push stick LEFT (negative X)
            Vector2 input = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick);
            if (input.x < -0.3f) hasMovedCorrectly = true;

            reactionTimer += Time.deltaTime;
            if (reactionTimer > reactionTimeLimit && !hasMovedCorrectly)
            {
                ShowResults(false, "Failed! You didn't track the opponent's move left.");
                yield break;
            }

            if (distToPlayer <= stage1StopDistance) break;
            yield return null;
        }

        StopMovement();
        RotateOpponentToPlayer();
        StartDecision1();
    }

    // --- STAGE 2: LATERAL MOVE (Diagonal Left) ---
    IEnumerator LateralMoveWithSupport()
    {
        currentState = ChapterState.LateralMove;
        opponentAnimator.SetBool("Move", true);
        if (supportAnimator != null) supportAnimator.SetBool("Move", true);

        // Re-calculating the diagonal vector to ensure it's applied here too
        Vector3 diagonalDir = Quaternion.Euler(0, leftAngleOffset, 0) * Vector3.forward;

        while (currentOpponent != null)
        {
            float distToPlayer = Vector3.Distance(currentOpponent.transform.position, playerRig.position);

            // Move Opponent Diagonally Left
            currentOpponent.transform.position += diagonalDir * approachSpeed * Time.deltaTime;
            currentOpponent.transform.rotation = Quaternion.LookRotation(diagonalDir);

            // Support follows child point exactly
            supportingPlayer.position = Vector3.MoveTowards(supportingPlayer.position, rightOffsetPoint.position, approachSpeed * Time.deltaTime);
            supportingPlayer.LookAt(currentOpponent.transform);

            // ? STAGE 2 INPUT CHECK: Ensure player is actually moving left
            Vector2 input = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick);
            if (input.magnitude > 0.1f && input.x > -0.1f) // If moving but not moving left
            {
                ShowResults(false, "Failed! You are not tracking the attacker correctly.");
                yield break;
            }

            if (distToPlayer <= stage2StopDistance) break;
            yield return null;
        }

        StopMovement();
        RotateOpponentToPlayer();
        StartDecision2();
    }

    IEnumerator SupportStealRoutine()
    {
        bool animationTriggered = false;

        // Ensure the move animation is active at the start of the sprint
        if (supportAnimator != null)
        {
            supportAnimator.SetBool("Move", true);
        }

        while (Vector3.Distance(supportingPlayer.position, currentOpponent.transform.position) > 0.4f)
        {
            float distanceToOpponent = Vector3.Distance(supportingPlayer.position, currentOpponent.transform.position);

            // ? TRIGGER STEAL: Switch from Move to Steal
            if (!animationTriggered && distanceToOpponent <= stealTriggerDistance)
            {
                if (supportAnimator != null)
                {
                    supportAnimator.SetBool("Move", false); // Stop the run legs
                    supportAnimator.SetTrigger("Steal");    // Play the tackle
                }
                animationTriggered = true;
            }

            // Move the transform
            // If triggered, we slow down slightly for the "lunge" effect
            float currentSpeed = animationTriggered ? approachSpeed : supportMoveSpeed;

            supportingPlayer.position = Vector3.MoveTowards(supportingPlayer.position, currentOpponent.transform.position, currentSpeed * Time.deltaTime);
            supportingPlayer.LookAt(currentOpponent.transform);

            // Break the loop early if we are close enough after triggering
            if (animationTriggered && distanceToOpponent < 0.5f) break;

            yield return null;
        }

        // Allow the animation to finish before showing results
        yield return new WaitForSeconds(1.2f);

        scoreManager.RecordFinalScore();
        ShowResults(true, "Great Work! Support player stole the ball.");
    }

    // --- Standard Helper Methods ---

    private void StartDecision1()
    {
        currentState = ChapterState.Decision1;
        scoreManager.SetCurrentTimerUI(timerText1, timeBar1);
        SetUIVisibility(decisionUI1);
        scoreManager.StartExerciseTimer();
        timerCoroutine = StartCoroutine(MonitorTimerTimeoutRoutine(scoreManager.maxTimeAllowed, false));
    }

    public void HandleDecision1(bool isCorrect, Image clickedImage, string animationTrigger)
    {
        if (timerCoroutine != null) StopCoroutine(timerCoroutine);
        if (playerController != null) playerController.enabled = true;
        scoreManager.SubmitAnswer(isCorrect, false);

        StartCoroutine(ButtonBlinkRoutine(clickedImage, isCorrect ? Color.green : Color.red, () => {
            SetUIVisibility(null);
            if (isCorrect)
            {
                if (opponentAnimator != null) opponentAnimator.SetTrigger(animationTrigger);
                StartCoroutine(LateralMoveWithSupport());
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
        timerCoroutine = StartCoroutine(MonitorTimerTimeoutRoutine(scoreManager.maxTimeAllowed, true));
    }

    public void HandleDecision2(bool isCorrect, Image clickedImage, string animationTrigger)
    {
        if (timerCoroutine != null) StopCoroutine(timerCoroutine);
        if (playerController != null) playerController.enabled = true;
        scoreManager.SubmitAnswer(isCorrect, true);

        StartCoroutine(ButtonBlinkRoutine(clickedImage, isCorrect ? Color.green : Color.red, () => {
            SetUIVisibility(null);
            if (isCorrect) StartHoldStage();
            else StartCoroutine(WrongAnswerFeedbackRoutine());
        }));
    }

    private void StartHoldStage()
    {
        currentState = ChapterState.Holding;
        circle1.SetActive(true);
        circle2.SetActive(true);
        StartCoroutine(HoldPositionRoutine());
    }

    IEnumerator HoldPositionRoutine()
    {
        float holdTimer = 0f;
        while (holdTimer < holdTimeRequired)
        {
            float dist = Vector3.Distance(playerRig.position, currentOpponent.transform.position);
            if (dist >= 1.0f && dist <= 3.0f) holdTimer += holdCheckInterval;
            else { ShowResults(false, "Out of position!"); yield break; }
            yield return new WaitForSeconds(holdCheckInterval);
        }
        StartCoroutine(SupportStealRoutine());
    }

    IEnumerator MonitorTimerTimeoutRoutine(float maxTime, bool isLast)
    {
        float timer = 0f;
        while (timer < maxTime)
        {
            yield return null;
            timer += Time.deltaTime;
            if (currentState != ChapterState.Decision1 && currentState != ChapterState.Decision2) yield break;
        }
        scoreManager.SubmitAnswer(false, isLast);
        scoreManager.RecordFinalScore();
        ShowResults(false, "Time Out! You were too slow.");
    }

    IEnumerator WrongAnswerFeedbackRoutine()
    {
        currentState = ChapterState.LateralMove;

        if (opponentAnimator != null)
        {
            opponentAnimator.SetBool("Move", true);
        }

        // --- 1. CALCULATE DIRECTION ---
        // This moves the opponent diagonally based on your offset
        Vector3 movementDir = Quaternion.Euler(0, leftAngleOffset, 0) * Vector3.forward;

        // Force the opponent to look in the direction they are running
        currentOpponent.transform.rotation = Quaternion.LookRotation(movementDir);

        currentOpponent.transform.position += movementDir * approachSpeed * Time.deltaTime;
        yield return new WaitForSeconds(1f);
        scoreManager.RecordFinalScore();
        ShowResults(false, "Wrong Choice!");
    }

    private void StopMovement()
    {
        if (opponentAnimator != null) opponentAnimator.SetBool("Move", false);
        if (supportAnimator != null) supportAnimator.SetBool("Move", false);
        if (playerController != null) playerController.enabled = false;
    }

    private void RotateOpponentToPlayer()
    {
        if (currentOpponent != null)
        {
            currentOpponent.transform.LookAt(playerRig.position);
            currentOpponent.transform.localEulerAngles = new Vector3(0, currentOpponent.transform.localEulerAngles.y, 0);
        }
    }

    private void SetUIVisibility(GameObject activeUI)
    {
        chapterStartUI.SetActive(false); decisionUI1.SetActive(false);
        decisionUI2.SetActive(false); resultsUI.SetActive(false);
        if (activeUI != null) activeUI.SetActive(true);
        UIPositioner.Instance.PlaceBetweenPlayerAndOpponent(currentOpponent.transform);
    }

    private void ShowResults(bool success, string msg)
    {
        currentState = ChapterState.Complete;
        SetUIVisibility(resultsUI);
        resultText.text = success ? "SUCCESS!\n" + msg : "FAILED!\n" + msg;
        if (circle1 != null) circle1.SetActive(false);
        if (circle2 != null) circle2.SetActive(false);
    }

    public void OnRestartChapterClicked() => ResetChapter();

    public void OnGoToChapterPanelClicked()
    {
        if (playerController != null) { playerController.SetMoveScaleMultiplier(1.0f); playerController.enabled = true; }
        VRGameManager.Instance.TransitionToPanel(VRGameManager.Instance.ChapterPanel);
        resultsUI.SetActive(false);
        currentOpponent.SetActive(false);
        supportingPlayer.gameObject.SetActive(false);
        if (VRRecenter.Instance != null) VRRecenter.Instance.Recenter(Vector3.zero);
        VRGameManager.Instance.DeactivateAllChapterContent();
    }

    IEnumerator ButtonBlinkRoutine(Image img, Color col, Action cb)
    {
        if (img == null) { cb?.Invoke(); yield break; }
        for (int i = 0; i < 2; i++)
        {
            img.color = col; yield return new WaitForSeconds(0.12f);
            img.color = Color.white; yield return new WaitForSeconds(0.12f);
        }
        cb?.Invoke();
    }
}