using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DefenceChapter3Right : MonoBehaviour
{
    public enum ChapterState { WaitingToStart, InitialMove, Decision1, LateralMove, Decision2, Holding, Complete }

    [Header("Component Dependencies")]
    public ChapterScoringManager scoreManager;
    public Transform playerRig;
    public OVRPlayerController playerController;
    public Transform leftOffsetPoint; // ? Changed to Left Offset for Right-side drill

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
    public float rightAngleOffset = 45f; // ? Changed to +45 degrees for Right movement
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
    public string chapterName = "Chapter 3: Cover Defense Right";
    public float stage1StopDistance = 2.0f;
    public float stage2StopDistance = 1.5f;
    public float holdTimeRequired = 5.0f;

    [Header("Hold Position Check")]
    public GameObject circle1;
    public GameObject circle2;
    public float holdCheckInterval = 0.1f;
    public float outOfBoundsGracePeriod = 2.0f; // The 1-2 second delay
    public GameObject outOfBoundsWarningUI;

    private Animator opponentAnimator;
    private Animator supportAnimator;
    private ChapterState currentState = ChapterState.WaitingToStart;
    private Coroutine timerCoroutine;
    private Vector3 supportWorldStartPosition;

    public GameObject supportPlayerBall;    // Ball attached to support player (disabled by default)
    public GameObject opponentBall;         // Ball attached to the opponent (enabled by default)
    public Transform stealTarget;           // Target position for support player to run to after stealing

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

        if (opponentAnimator != null)
        {
            opponentAnimator.SetBool("Move", false);
            opponentAnimator.Play("Idle", 0, 0f); // Reset to first frame
        }

        if (supportingPlayer != null)
        {
            supportingPlayer.gameObject.SetActive(true);

            // FIX: Reset to the captured start position
            supportingPlayer.position = supportWorldStartPosition;

            if (supportAnimator != null)
            {
                supportAnimator.SetBool("Move", false);
                supportAnimator.Play("Idle", 0, 0f); // Reset animation state
            }
            supportingPlayer.LookAt(currentOpponent.transform);
        }

        if (supportPlayerBall != null) supportPlayerBall.SetActive(false);
        if (opponentBall != null) opponentBall.SetActive(true);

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
        AudioManager.Instance.PlayAudio(AudioManager.Instance.startwhistle);
        if (playerController != null) playerController.SetMoveScaleMultiplier(reducedSpeedMultiplier);
        SetUIVisibility(null);
        SetupOpponent();
        StartCoroutine(InitialApproachWithSupport());
        VRGameManager.Instance.StopTutorial();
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

        // Diagonal Right Vector
        Vector3 diagonalDir = Quaternion.Euler(0, rightAngleOffset, 0) * Vector3.forward;

        float reactionTimer = 0f;
        bool hasMovedCorrectly = false;

        while (currentOpponent != null)
        {
            float distToPlayer = Vector3.Distance(currentOpponent.transform.position, playerRig.position);

            currentOpponent.transform.position += diagonalDir * approachSpeed * Time.deltaTime;
            currentOpponent.transform.rotation = Quaternion.LookRotation(diagonalDir);

            // Support runs to the LEFT offset point
            supportingPlayer.position = Vector3.MoveTowards(supportingPlayer.position, leftOffsetPoint.position, supportMoveSpeed * Time.deltaTime);
            supportingPlayer.LookAt(currentOpponent.transform);

            // ? BYPASS CHECK: If opponent Z is less than player Z, they have passed you
            if (currentOpponent.transform.position.z < playerRig.position.z)
            {
                StopMovement();
                ShowResults(false, "Failed! The attacker passed you on the right.");
                yield break;
            }

            // Check Input: Must push stick RIGHT (positive X)
            Vector2 input = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick);
            if (input.x > 0.3f) hasMovedCorrectly = true;

            reactionTimer += Time.deltaTime;
            if (reactionTimer > reactionTimeLimit && !hasMovedCorrectly)
            {
                ShowResults(false, "Failed! You didn't track the opponent's move right.");
                yield break;
            }

            if (distToPlayer <= stage1StopDistance) break;
            yield return null;
        }

        StopMovement();
        RotateOpponentToPlayer();
        StartDecision1();
    }

    // --- STAGE 2: LATERAL MOVE (Diagonal Right) ---
    IEnumerator LateralMoveWithSupport()
    {
        currentState = ChapterState.LateralMove;
        opponentAnimator.SetBool("Move", true);
        if (supportAnimator != null) supportAnimator.SetBool("Move", true);

        // Diagonal Right Vector
        Vector3 diagonalDir = Quaternion.Euler(0, rightAngleOffset, 0) * Vector3.forward;

        float trackingTimer = 0f;
        bool hasTrackedCorrectly = false;

        while (currentOpponent != null)
        {
            float distToPlayer = Vector3.Distance(currentOpponent.transform.position, playerRig.position);

            // Move Opponent Diagonally Right
            currentOpponent.transform.position += diagonalDir * approachSpeed * Time.deltaTime;
            currentOpponent.transform.rotation = Quaternion.LookRotation(diagonalDir);

            supportingPlayer.SetParent(playerRig); // Ensure support player moves with the player rig

            // Support follows the LEFT offset point
            supportingPlayer.position = Vector3.MoveTowards(supportingPlayer.position, leftOffsetPoint.position, supportMoveSpeed * Time.deltaTime);
            supportingPlayer.LookAt(currentOpponent.transform);

            // ? BYPASS CHECK: Failure if the opponent moves behind the player
            if (currentOpponent.transform.position.z < playerRig.position.z)
            {
                StopMovement();
                ShowResults(false, "Failed! The attacker bypassed your defense.");
                yield break;
            }

            // IMPROVED INPUT CHECK (Right Side)
            Vector2 input = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick);

            if (input.x > 0.3f)
            {
                hasTrackedCorrectly = true;
            }

            // Punish for standing still too long
            trackingTimer += Time.deltaTime;
            if (trackingTimer > reactionTimeLimit && !hasTrackedCorrectly)
            {
                StartCoroutine(WrongAnswerFeedbackRoutine());
                yield break;
            }

            // Punish for moving in the WRONG direction (Left or Forward/Back)
            if (input.magnitude > 0.2f && input.x < 0.1f)
            {
                StartCoroutine(WrongAnswerFeedbackRoutine());
                yield break;
            }

            if (distToPlayer <= stage2StopDistance) break;
            yield return null;
        }

        StopMovement();
        RotateOpponentToPlayer();
        StartDecision2();
    }

    //IEnumerator SupportStealRoutine()
    //{
    //    bool animationTriggered = false;
    //    supportingPlayer.SetParent(null); // Detach from any parent to move independently
    //    if (supportAnimator != null) supportAnimator.SetBool("Move", true);

    //    while (Vector3.Distance(supportingPlayer.position, currentOpponent.transform.position) > 0.4f)
    //    {
    //        float distanceToOpponent = Vector3.Distance(supportingPlayer.position, currentOpponent.transform.position);

    //        // Trigger steal when within distance
    //        if (!animationTriggered && distanceToOpponent <= stealTriggerDistance)
    //        {
    //            if (supportAnimator != null)
    //            {
    //                supportAnimator.SetBool("Move", false);
    //                supportAnimator.SetTrigger("Steal");
    //            }

    //            // --- BALL SWAP LOGIC ---
    //            if (opponentBall != null) opponentBall.SetActive(false);
    //            if (supportPlayerBall != null) supportPlayerBall.SetActive(true);

    //            animationTriggered = true;
    //        }

    //        float currentSpeed = animationTriggered ? approachSpeed : supportMoveSpeed;
    //        supportingPlayer.position = Vector3.MoveTowards(supportingPlayer.position, currentOpponent.transform.position, currentSpeed * Time.deltaTime);
    //        supportingPlayer.LookAt(currentOpponent.transform);

    //        if (animationTriggered && distanceToOpponent < stealTriggerDistance) break;
    //        yield return null;
    //    }

    //    yield return new WaitForSeconds(1f);
    //    scoreManager.RecordFinalScore();
    //    int finalScore = scoreManager.GetTotalScore();
    //    ShowResults(true, $"Great Work! Support player stole the ball.\nTotal Score: {finalScore}");
    //}

    IEnumerator SupportStealRoutine()
    {
        bool ballStolen = false;
        supportingPlayer.SetParent(null);

        // Start initial approach animation
        if (supportAnimator != null) supportAnimator.SetBool("Move", true);

        // --- PHASE 1: Move to Opponent to Steal Ball ---
        while (Vector3.Distance(supportingPlayer.position, currentOpponent.transform.position) > 0.4f)
        {
            float distanceToOpponent = Vector3.Distance(supportingPlayer.position, currentOpponent.transform.position);

            // Trigger ball swap when within range
            if (!ballStolen && distanceToOpponent <= stealTriggerDistance)
            {
                // --- BALL SWAP LOGIC ---
                if (opponentBall != null) opponentBall.SetActive(false);
                if (supportPlayerBall != null) { supportPlayerBall.SetActive(true); supportAnimator.SetBool("Move", false); }

                ballStolen = true;
                // Break this loop immediately once ball is taken to start moving to target
                break;
            }

            supportingPlayer.position = Vector3.MoveTowards(supportingPlayer.position, currentOpponent.transform.position, supportMoveSpeed * Time.deltaTime);
            supportingPlayer.LookAt(currentOpponent.transform);
            yield return null;
        }

        // --- PHASE 2: Move to Steal Target ---
        if (stealTarget != null)
        {
            // Update animation to your Running variable (ensure this matches your Animator parameter)
            if (supportAnimator != null) supportAnimator.SetBool("Run", true);

            while (Vector3.Distance(supportingPlayer.position, stealTarget.position) > 0.1f)
            {
                supportingPlayer.position = Vector3.MoveTowards(
                    supportingPlayer.position,
                    stealTarget.position,
                    approachSpeed * Time.deltaTime // Using approachSpeed for the run to target
                );

                // Look toward the final destination
                supportingPlayer.LookAt(stealTarget.position);

                yield return null;
            }

            // Stop movement animation once reached
            if (supportAnimator != null) supportAnimator.SetBool("Run", false);
        }

        // Finalize Sequence
        yield return new WaitForSeconds(1f);
        scoreManager.RecordFinalScore();
        int finalScore = scoreManager.GetTotalScore();
        ShowResults(true, $"Great Work! Support player stole the ball.\nTotal Score: {finalScore}");
        AudioManager.Instance.PlayAudio(AudioManager.Instance.cheering);
    }

    // --- Decision & Helper Methods ---

    private void StartDecision1()
    {
        currentState = ChapterState.Decision1;
        AudioManager.Instance.PlayAudio(AudioManager.Instance.optionChoosing);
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
                AudioManager.Instance.PlayAudio(AudioManager.Instance.blockMovement);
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
        AudioManager.Instance.PlayAudio(AudioManager.Instance.outerCircle);
        circle1.SetActive(true);
        circle2.SetActive(true);
        StartCoroutine(HoldPositionRoutine());
    }

    //IEnumerator HoldPositionRoutine()
    //{
    //    float holdTimer = 0f;
    //    while (holdTimer < holdTimeRequired)
    //    {
    //        float dist = Vector3.Distance(playerRig.position, currentOpponent.transform.position);
    //        if (dist >= 1.0f && dist <= 3.0f) holdTimer += holdCheckInterval;
    //        else { ShowResults(false, "Out of position!"); yield break; }
    //        yield return new WaitForSeconds(holdCheckInterval);
    //    }
    //    StartCoroutine(SupportStealRoutine());
    //}

    //IEnumerator HoldPositionRoutine()
    //{
    //    float holdTimer = 0f;
    //    if (opponentAnimator != null && !string.IsNullOrEmpty(dribbleAnimationTrigger))
    //    {
    //        opponentAnimator.SetTrigger(dribbleAnimationTrigger);
    //    }
    //    Coroutine movementCoroutine = StartCoroutine(DribbleMovementLogic());
    //    while (holdTimer < holdTimeRequired)
    //    {
    //        float dist = Vector3.Distance(playerRig.position, currentOpponent.transform.position);
    //        if (dist >= 1.0f && dist <= 3.0f)
    //        {
    //            holdTimer += holdCheckInterval;

    //        }
    //        else
    //        {
    //            ShowResults(false, "Out of position!");
    //            AudioManager.Instance.StopAudio();
    //            StopDribblingAndReset();
    //            StopCoroutine(movementCoroutine);
    //            yield break;
    //        }
    //        yield return new WaitForSeconds(holdCheckInterval);
    //    }
    //    StopDribblingAndReset();
    //    supportingPlayer.SetParent(null);
    //    StopCoroutine(movementCoroutine);
    //    StartCoroutine(SupportStealRoutine());
    //}

    IEnumerator HoldPositionRoutine()
    {
        float holdTimer = 0f;
        float outOfBoundsTimer = 0f; // Tracks time spent outside the zone

        // Ensure the starting position is set so the dribble logic doesn't teleport the opponent
        holdStartPosition = currentOpponent.transform.position;

        if (opponentAnimator != null && !string.IsNullOrEmpty(dribbleAnimationTrigger))
        {
            opponentAnimator.SetTrigger(dribbleAnimationTrigger);
        }
        Coroutine movementCoroutine = StartCoroutine(DribbleMovementLogic());

        while (holdTimer < holdTimeRequired)
        {
            float dist = Vector3.Distance(playerRig.position, currentOpponent.transform.position);

            // Player is inside the correct zone
            if (dist >= 1.0f && dist <= 3.0f)
            {
                holdTimer += holdCheckInterval;
                outOfBoundsTimer = 0f; // Reset grace period timer

                // Hide warning UI if they step back in
                if (outOfBoundsWarningUI != null && outOfBoundsWarningUI.activeSelf)
                    outOfBoundsWarningUI.SetActive(false);
            }
            else
            {
                // Player is OUTSIDE the zone
                outOfBoundsTimer += holdCheckInterval;

                // Show warning UI immediately
                if (outOfBoundsWarningUI != null && !outOfBoundsWarningUI.activeSelf)
                    outOfBoundsWarningUI.SetActive(true);

                // Check if grace period has expired
                if (outOfBoundsTimer >= outOfBoundsGracePeriod)
                {
                    if (outOfBoundsWarningUI != null) outOfBoundsWarningUI.SetActive(false); // Hide warning on fail

                    ShowResults(false, "Out of position!");
                    AudioManager.Instance.StopAudio();
                    StopDribblingAndReset();
                    StopCoroutine(movementCoroutine);
                    yield break;
                }
            }
            yield return new WaitForSeconds(holdCheckInterval);
        }

        // Hide warning UI in case they complete the hold exactly as they step out
        if (outOfBoundsWarningUI != null) outOfBoundsWarningUI.SetActive(false);

        supportingPlayer.SetParent(null);
        StopDribblingAndReset();
        StopCoroutine(movementCoroutine);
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

        // 1. Calculate direction once
        Vector3 movementDir = Quaternion.Euler(0, rightAngleOffset, 0) * Vector3.forward;
        currentOpponent.transform.rotation = Quaternion.LookRotation(movementDir);

        // 2. MOVE OVER TIME
        float duration = 1.0f; // How long they should run
        float elapsed = 0f;

        while (elapsed < duration)
        {
            // Move the opponent every frame
            currentOpponent.transform.position += movementDir * approachSpeed * Time.deltaTime;

            elapsed += Time.deltaTime;
            yield return null; // Wait for the next frame
        }

        // 3. Cleanup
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
        if (UIPositioner.Instance != null) UIPositioner.Instance.PlaceInFrontOfPlayer();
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

    [Header("Natural Dribble Settings")]
    public float maxLateralDistance = 2.0f;
    public float dribbleMoveSpeed = 2.0f; // Higher speed for "darting" feel
    private Vector3 currentTargetPos;
    private Vector3 holdStartPosition;
    public string dribbleAnimationTrigger = "Dribble";

    IEnumerator DribbleMovementLogic()
    {
        while (true) // Runs until the parent Coroutine stops it
        {
            // Pick a random side (Left or Right)
            float randomSide = UnityEngine.Random.Range(-maxLateralDistance, maxLateralDistance);
            currentTargetPos = holdStartPosition + (currentOpponent.transform.right * randomSide);

            // Move to the target
            while (Vector3.Distance(currentOpponent.transform.position, currentTargetPos) > 0.05f)
            {
                currentOpponent.transform.position = Vector3.MoveTowards(
                    currentOpponent.transform.position,
                    currentTargetPos,
                    dribbleMoveSpeed * Time.deltaTime
                );
                yield return null; // Move every frame
            }

            // Natural pause at the "cut" to fake out the defender
            yield return new WaitForSeconds(UnityEngine.Random.Range(0.2f, 0.5f));
        }
    }

    private void StopDribblingAndReset()
    {
        currentOpponent.transform.position = holdStartPosition; //
        if (opponentAnimator != null) opponentAnimator.Play("Idle"); //
    }
}