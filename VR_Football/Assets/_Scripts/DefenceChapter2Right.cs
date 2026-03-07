// DefenceChapter2Right.cs
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DefenceChapter2Right : MonoBehaviour
{
    [Header("Component Dependencies")]
    public ChapterScoringManager scoreManager;
    public Transform playerRig;
    public OVRPlayerController playerController;

    [Header("Player Settings")]
    public float reducedSpeedMultiplier = 0.33f;
    public Vector3 playerStartPosition = new Vector3(0, 0, 0);

    [Header("3D Opponent Setup")]
    public GameObject currentOpponent;
    public Vector3 spawnPosition = new Vector3(0, 0, 5);
    public float approachSpeed = 2.5f;

    [Header("Support Player Steal Sequence")]
    public GameObject supportPlayer;
    public GameObject supportPlayerBall;
    public GameObject opponentBall;
    public string stealAnimationTrigger = "Steal";
    public float supportApproachSpeed = 4.0f;
    public float stealDistance = 0.8f;
    public Transform supportStartPos;

    [Header("Chapter 2 Specifics")]
    public float rightAngleOffset = -45f;
    public float lateralMoveDistance = 4.0f;
    public float reactionTimeLimit = 1.0f;
    public float maxDiagonalMoveTime = 7.0f; // NEW: Maximum time allowed to block diagonally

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

    [Header("Blink Settings")]
    public float blinkDuration = 0.5f;
    public Color correctBlinkColor = Color.green;
    public Color wrongBlinkColor = Color.red;
    public Color normalColor = Color.white;
    public int blinkCount = 2;

    [Header("Stage Parameters")]
    public string chapterName = "Chapter 2: Lateral Defense Right";
    public float stage1StopDistance = 2.0f;
    public float stage2StopDistance = 1.5f;
    public float holdTimeRequired = 5.0f;

    [Header("Hold Position Check")]
    public GameObject circle1;
    public GameObject circle2;
    public float holdCheckInterval = 0.1f;
    public float outOfBoundsGracePeriod = 2.0f; // The 1-2 second delay
    public GameObject outOfBoundsWarningUI;

    public Transform stealTarget; // New target for the support player after stealing

    private Animator opponentAnimator;
    private ChapterState currentState = ChapterState.WaitingToStart;

    public enum ChapterState { WaitingToStart, Approaching, Decision1, LateralMove, Decision2, Holding, Complete }

    void Awake()
    {
        if (currentOpponent != null) opponentAnimator = currentOpponent.GetComponent<Animator>();
    }

    void Start()
    {
        scoreManager.chapterName = this.chapterName;
        ResetChapter();
    }

    public void ResetChapter()
    {
        StopAllCoroutines();
        VRRecenter.Instance.Recenter(playerStartPosition);
        currentState = ChapterState.WaitingToStart;

        if (playerController != null)
        {
            playerController.SetMoveScaleMultiplier(1.0f);
            playerController.enabled = true;
        }

        if (opponentAnimator != null)
        {
            opponentAnimator.SetBool("Move", false);
            opponentAnimator.Play("Idle");
        }

        if (currentOpponent != null) currentOpponent.SetActive(true);
        if (circle1 != null) circle1.SetActive(false);
        if (circle2 != null) circle2.SetActive(false);

        // Reset Support Sequence
        if (supportPlayer != null) supportPlayer.SetActive(false);
        if (supportPlayerBall != null) supportPlayerBall.SetActive(false);
        if (opponentBall != null) opponentBall.SetActive(true);

        currentOpponent.transform.position = spawnPosition;
        currentOpponent.transform.rotation = Quaternion.Euler(0, 180, 0);
        SetUIVisibility(chapterStartUI);
        scoreManager.ResetTotalScore();
    }

    public void StartChapter()
    {
        AudioManager.Instance.PlayAudio(AudioManager.Instance.startwhistle);
        if (playerController != null) playerController.SetMoveScaleMultiplier(reducedSpeedMultiplier);
        SetUIVisibility(null);
        SetupOpponent();
        StartCoroutine(ApproachRoutine(stage1StopDistance, StartDecision1));
        VRRecenter.Instance.Recenter(playerStartPosition);
        VRGameManager.Instance.StopTutorial();
    }

    private void SetupOpponent()
    {
        currentOpponent.SetActive(true);
        currentOpponent.transform.position = spawnPosition;
        RotateOpponentToPlayer();
    }

    private void RotateOpponentToPlayer()
    {
        if (playerRig != null && currentOpponent != null)
        {
            currentOpponent.transform.LookAt(playerRig.position);
            currentOpponent.transform.localEulerAngles = new Vector3(0, currentOpponent.transform.localEulerAngles.y, 0);
        }
    }

    IEnumerator ApproachRoutine(float stoppingDistance, Action onCompletionAction)
    {
        if (opponentAnimator != null) opponentAnimator.SetBool("Move", true);
        while (currentOpponent != null && Vector3.Distance(currentOpponent.transform.position, playerRig.position) > stoppingDistance)
        {
            currentOpponent.transform.position = Vector3.MoveTowards(currentOpponent.transform.position, playerRig.position, approachSpeed * Time.deltaTime);
            RotateOpponentToPlayer();
            yield return null;
        }
        if (opponentAnimator != null) opponentAnimator.SetBool("Move", false);
        if (playerController != null) playerController.enabled = false;
        yield return new WaitForSeconds(0.2f);
        onCompletionAction?.Invoke();
    }

    private void StartDecision1()
    {
        currentState = ChapterState.Decision1;
        AudioManager.Instance.PlayAudio(AudioManager.Instance.optionChoosing);
        scoreManager.SetCurrentTimerUI(timerText1, timeBar1);
        SetUIVisibility(decisionUI1);
        scoreManager.StartExerciseTimer();
        StartCoroutine(MonitorTimerTimeoutRoutine(scoreManager.maxTimeAllowed, false));
    }

    public void HandleDecision1(bool isCorrect, Image clickedImage, string animationTrigger)
    {
        if (playerController != null) playerController.enabled = true;
        scoreManager.SubmitAnswer(isCorrect, false);
        StartCoroutine(ButtonBlinkRoutine(clickedImage, isCorrect ? correctBlinkColor : wrongBlinkColor, () =>
        {
            SetUIVisibility(null);
            if (isCorrect)
            {
                AudioManager.Instance.PlayAudio(AudioManager.Instance.blockMovement);
                if (opponentAnimator != null && !string.IsNullOrEmpty(animationTrigger))
                    opponentAnimator.SetTrigger(animationTrigger);
                StartCoroutine(LateralMoveRoutine());
            }
            else StartCoroutine(WrongAnswerFeedbackRoutine());
        }));
    }

    IEnumerator LateralMoveRoutine()
    {
        currentState = ChapterState.LateralMove;
        if (opponentAnimator != null) opponentAnimator.SetBool("Move", true);

        Vector3 movementDir = Quaternion.Euler(0, rightAngleOffset, 0) * Vector3.forward;
        currentOpponent.transform.rotation = Quaternion.LookRotation(movementDir);

        float reactionTimer = 0f;
        float diagonalMoveTimer = 0f; // NEW: Track how long the diagonal chase takes
        bool hasMovedRight = false;

        while (currentOpponent != null)
        {
            diagonalMoveTimer += Time.deltaTime; // Increment our chase timer

            // NEW CHECK: If the player has been moving diagonally for more than 7 seconds
            if (diagonalMoveTimer > maxDiagonalMoveTime)
            {
                if (opponentAnimator != null) opponentAnimator.SetBool("Move", false);
                scoreManager.RecordFinalScore();
                ShowResults(false, "Took too much time to block!");
                yield break;
            }

            float distToPlayer = Vector3.Distance(currentOpponent.transform.position, playerRig.position);
            currentOpponent.transform.position += movementDir * approachSpeed * Time.deltaTime;

            // --- BYPASS CHECK ---
            if (currentOpponent.transform.position.z < playerRig.position.z - 0.5f)
            {
                if (opponentAnimator != null) opponentAnimator.SetBool("Move", false);
                scoreManager.RecordFinalScore();
                ShowResults(false, "Failed! The attacker bypassed your defense.");
                yield break;
            }

            if (!hasMovedRight)
            {
                reactionTimer += Time.deltaTime;
                Vector2 input = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick);
                if (input.x > 0.5f) hasMovedRight = true;

                bool isMovingWrongWay = (input.x < -0.5f || Mathf.Abs(input.y) > 0.5f);
                if ((reactionTimer > reactionTimeLimit && !hasMovedRight) || (isMovingWrongWay && !hasMovedRight))
                {
                    scoreManager.RecordFinalScore();
                    ShowResults(false, "Wrong Move!\nmust move right immediately.");
                    yield break;
                }
            }

            if (distToPlayer <= stage2StopDistance)
            {
                if (opponentAnimator != null) opponentAnimator.SetBool("Move", false);
                RotateOpponentToPlayer();
                break;
            }
            yield return null;
        }

        if (playerController != null) playerController.enabled = false;
        yield return new WaitForSeconds(0.2f);
        StartDecision2();
    }

    private void StartDecision2()
    {
        currentState = ChapterState.Decision2;
        scoreManager.SetCurrentTimerUI(timerText2, timeBar2);
        SetUIVisibility(decisionUI2);
        scoreManager.StartExerciseTimer();
        StartCoroutine(MonitorTimerTimeoutRoutine(scoreManager.maxTimeAllowed, true));
    }

    public void HandleDecision2(bool isCorrect, Image clickedImage, string animationTrigger)
    {
        if (playerController != null) playerController.enabled = true;
        scoreManager.SubmitAnswer(isCorrect, true);
        StartCoroutine(ButtonBlinkRoutine(clickedImage, isCorrect ? correctBlinkColor : wrongBlinkColor, () =>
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
    //    float minRadius = Mathf.Min(circle1.transform.lossyScale.x, circle2.transform.lossyScale.x) / 2f;
    //    float maxRadius = Mathf.Max(circle1.transform.lossyScale.x, circle2.transform.lossyScale.x) / 2f;

    //    while (holdTimer < holdTimeRequired)
    //    {
    //        float playerDistance = Vector3.Distance(playerRig.position, currentOpponent.transform.position);
    //        if (playerDistance >= minRadius && playerDistance <= maxRadius)
    //            holdTimer += holdCheckInterval;
    //        else
    //        {
    //            scoreManager.RecordFinalScore();
    //            ShowResults(false, "Out of position!");
    //            yield break;
    //        }
    //        yield return new WaitForSeconds(holdCheckInterval);
    //    }

    //    // --- SUPPORT STEAL SEQUENCE ---
    //    if (supportPlayer != null)
    //    {
    //        supportPlayer.SetActive(true);
    //        Animator supportAnimator = supportPlayer.GetComponent<Animator>();
    //        if (supportAnimator != null) supportAnimator.SetBool("Move", true);

    //        while (Vector3.Distance(supportPlayer.transform.position, currentOpponent.transform.position) > stealDistance)
    //        {
    //            supportPlayer.transform.position = Vector3.MoveTowards(supportPlayer.transform.position, currentOpponent.transform.position, supportApproachSpeed * Time.deltaTime);
    //            supportPlayer.transform.LookAt(currentOpponent.transform.position);
    //            yield return null;
    //        }

    //        if (supportAnimator != null)
    //        {
    //            supportAnimator.SetBool("Move", false);
    //            supportAnimator.SetTrigger(stealAnimationTrigger);
    //        }

    //        yield return new WaitForSeconds(0.5f);
    //        if (opponentBall != null) opponentBall.SetActive(false);
    //        if (supportPlayerBall != null) supportPlayerBall.SetActive(true);
    //        yield return new WaitForSeconds(1.0f);
    //    }

    //    scoreManager.RecordFinalScore();
    //    ShowResults(true, $"Perfect Positioning!\n\nChapter Complete!\nTotal Score: {scoreManager.GetTotalScore()}");
    //}

    //IEnumerator HoldPositionRoutine()
    //{
    //    float holdTimer = 0f;
    //    holdStartPosition = currentOpponent.transform.position;

    //    // 1. Trigger the Dribbling Animation
    //    if (opponentAnimator != null && !string.IsNullOrEmpty(dribbleAnimationTrigger))
    //    {
    //        opponentAnimator.SetTrigger(dribbleAnimationTrigger);
    //    }
    //    Coroutine movementCoroutine = StartCoroutine(DribbleMovementLogic());

    //    // 2. Monitoring Loop
    //    while (holdTimer < holdTimeRequired)
    //    {
    //        // Distance check between Player and the moving Opponent
    //        float playerDistance = Vector3.Distance(playerRig.position, currentOpponent.transform.position);
    //        float minRadius = Mathf.Min(circle1.transform.lossyScale.x, circle2.transform.lossyScale.x) / 2f;
    //        float maxRadius = Mathf.Max(circle1.transform.lossyScale.x, circle2.transform.lossyScale.x) / 2f;

    //        if (playerDistance >= minRadius && playerDistance <= maxRadius)
    //        {
    //            holdTimer += holdCheckInterval;
    //        }
    //        else
    //        {
    //            // Exit early if player fails
    //            StopDribblingAndReset();
    //            StopCoroutine(movementCoroutine);
    //            scoreManager.RecordFinalScore();
    //            ShowResults(false, "Out of position!");
    //            AudioManager.Instance.StopAudio();
    //            yield break;
    //        }
    //        yield return new WaitForSeconds(holdCheckInterval);
    //    }

    //    // 3. Success - Stop movement before the next sequence
    //    StopDribblingAndReset();
    //    StopCoroutine(movementCoroutine);

    //    // --- SUPPORT STEAL SEQUENCE ---
    //    if (supportPlayer != null)
    //    {
    //        supportPlayer.SetActive(true);
    //        Animator supportAnimator = supportPlayer.GetComponent<Animator>();
    //        if (supportAnimator != null) supportAnimator.SetBool("Move", true);

    //        while (Vector3.Distance(supportPlayer.transform.position, currentOpponent.transform.position) > stealDistance)
    //        {
    //            supportPlayer.transform.position = Vector3.MoveTowards(supportPlayer.transform.position, currentOpponent.transform.position, supportApproachSpeed * Time.deltaTime);
    //            supportPlayer.transform.LookAt(currentOpponent.transform.position);
    //            yield return null;
    //        }

    //        if (supportAnimator != null)
    //        {
    //            supportAnimator.SetBool("Move", false);
    //            supportAnimator.SetTrigger(stealAnimationTrigger);
    //        }

    //        yield return new WaitForSeconds(0.5f);
    //        if (opponentBall != null) opponentBall.SetActive(false);
    //        if (supportPlayerBall != null) supportPlayerBall.SetActive(true);
    //        if (stealTarget != null)
    //        {
    //            // Trigger the Run animation (Ensure "IsRunning" or similar matches your Animator param)
    //            if (supportAnimator != null) supportAnimator.SetBool("Run", true);

    //            while (Vector3.Distance(supportPlayer.transform.position, stealTarget.position) > 0.1f)
    //            {
    //                supportPlayer.transform.position = Vector3.MoveTowards(
    //                    supportPlayer.transform.position,
    //                    stealTarget.position,
    //                    supportApproachSpeed * Time.deltaTime
    //                );

    //                // Smoothly rotate towards the target
    //                supportPlayer.transform.LookAt(stealTarget.position);

    //                yield return null;
    //            }

    //            // Stop running once reached
    //            if (supportAnimator != null) supportAnimator.SetBool("Run", false);
    //        }
    //        yield return new WaitForSeconds(1.0f);
    //    }

    //    scoreManager.RecordFinalScore();
    //    ShowResults(true, $"Perfect Positioning!\n\nChapter Complete!\nTotal Score: {scoreManager.GetTotalScore()}");
    //    AudioManager.Instance.PlayAudio(AudioManager.Instance.nextSessionDefending);
    //}

    IEnumerator HoldPositionRoutine()
    {
        float holdTimer = 0f;
        float outOfBoundsTimer = 0f; // Tracks how long the player has been outside the zone
        holdStartPosition = currentOpponent.transform.position;

        // 1. Trigger the Dribbling Animation
        if (opponentAnimator != null && !string.IsNullOrEmpty(dribbleAnimationTrigger))
        {
            opponentAnimator.SetTrigger(dribbleAnimationTrigger);
        }
        Coroutine movementCoroutine = StartCoroutine(DribbleMovementLogic());

        // 2. Monitoring Loop
        while (holdTimer < holdTimeRequired)
        {
            // Distance check between Player and the moving Opponent
            float playerDistance = Vector3.Distance(playerRig.position, currentOpponent.transform.position);
            float minRadius = Mathf.Min(circle1.transform.lossyScale.x, circle2.transform.lossyScale.x) / 2f;
            float maxRadius = Mathf.Max(circle1.transform.lossyScale.x, circle2.transform.lossyScale.x) / 2f;

            if (playerDistance >= minRadius && playerDistance <= maxRadius)
            {
                // Player is inside the correct zone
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

                    StopDribblingAndReset();
                    StopCoroutine(movementCoroutine);
                    scoreManager.RecordFinalScore();
                    ShowResults(false, "Out of position!");
                    AudioManager.Instance.StopAudio();
                    yield break;
                }
            }
            yield return new WaitForSeconds(holdCheckInterval);
        }

        // Hide warning UI in case they complete the hold exactly as they step out
        if (outOfBoundsWarningUI != null) outOfBoundsWarningUI.SetActive(false);

        // 3. Success - Stop movement before the next sequence
        StopDribblingAndReset();
        StopCoroutine(movementCoroutine);

        // --- SUPPORT STEAL SEQUENCE ---
        if (supportPlayer != null)
        {
            supportPlayer.SetActive(true);
            supportPlayer.transform.position = supportStartPos.position;
            Animator supportAnimator = supportPlayer.GetComponent<Animator>();
            if (supportAnimator != null) supportAnimator.SetBool("Move", true);

            while (Vector3.Distance(supportPlayer.transform.position, currentOpponent.transform.position) > stealDistance)
            {
                supportPlayer.transform.position = Vector3.MoveTowards(supportPlayer.transform.position, currentOpponent.transform.position, supportApproachSpeed * Time.deltaTime);
                supportPlayer.transform.LookAt(currentOpponent.transform.position);
                yield return null;
            }

            if (supportAnimator != null)
            {
                supportAnimator.SetBool("Move", false);
                supportAnimator.SetTrigger(stealAnimationTrigger);
            }

            yield return new WaitForSeconds(0.5f);
            if (opponentBall != null) opponentBall.SetActive(false);
            if (supportPlayerBall != null) supportPlayerBall.SetActive(true);
            if (stealTarget != null)
            {
                // Trigger the Run animation (Ensure "IsRunning" or similar matches your Animator param)
                if (supportAnimator != null) supportAnimator.SetBool("Run", true);

                while (Vector3.Distance(supportPlayer.transform.position, stealTarget.position) > 0.1f)
                {
                    supportPlayer.transform.position = Vector3.MoveTowards(
                        supportPlayer.transform.position,
                        stealTarget.position,
                        supportApproachSpeed * Time.deltaTime
                    );

                    // Smoothly rotate towards the target
                    supportPlayer.transform.LookAt(stealTarget.position);

                    yield return null;
                }

                // Stop running once reached
                if (supportAnimator != null) supportAnimator.SetBool("Run", false);
            }
            yield return new WaitForSeconds(1.0f);
        }

        scoreManager.RecordFinalScore();
        ShowResults(true, $"Perfect Positioning!\n\nChapter Complete!\nTotal Score: {scoreManager.GetTotalScore()}");
        AudioManager.Instance.PlayAudio(AudioManager.Instance.cheering);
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
        StartCoroutine(TimeoutFeedbackRoutine());
    }

    IEnumerator TimeoutFeedbackRoutine()
    {
        SetUIVisibility(null);
        yield return new WaitForSeconds(1.5f);
        scoreManager.RecordFinalScore();
        ShowResults(false, "Time Out!");
    }

    IEnumerator WrongAnswerFeedbackRoutine()
    {
        currentState = ChapterState.LateralMove;
        if (opponentAnimator != null) opponentAnimator.SetBool("Move", true);

        Vector3 movementDir = Quaternion.Euler(0, rightAngleOffset, 0) * Vector3.forward;
        currentOpponent.transform.rotation = Quaternion.LookRotation(movementDir);

        float duration = 1.0f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            currentOpponent.transform.position += movementDir * approachSpeed * Time.deltaTime;
            elapsed += Time.deltaTime;
            yield return null;
        }
        scoreManager.RecordFinalScore();
        ShowResults(false, "Wrong Choice!");
    }

    IEnumerator ButtonBlinkRoutine(Image img, Color col, Action cb)
    {
        if (img == null) { cb?.Invoke(); yield break; }
        for (int i = 0; i < blinkCount; i++)
        {
            img.color = col; yield return new WaitForSeconds(0.12f);
            img.color = normalColor; yield return new WaitForSeconds(0.12f);
        }
        cb?.Invoke();
    }

    private void SetUIVisibility(GameObject activeUI)
    {
        chapterStartUI.SetActive(false);
        decisionUI1.SetActive(false);
        decisionUI2.SetActive(false);
        resultsUI.SetActive(false);
        if (activeUI != null) activeUI.SetActive(true);
        UIPositioner.Instance.PlaceBetweenPlayerAndOpponent(currentOpponent.transform);
    }

    private void ShowResults(bool chapterSuccess, string message)
    {
        currentState = ChapterState.Complete;
        SetUIVisibility(resultsUI);
        circle1.SetActive(false);
        circle2.SetActive(false);
        resultText.text = message;
        if (!chapterSuccess) { AudioManager.Instance.PlayAudio(AudioManager.Instance.wrongAnswer); }
    }

    public void OnRestartChapterClicked() => ResetChapter();

    public void OnGoToChapterPanelClicked()
    {
        if (playerController != null)
        {
            playerController.SetMoveScaleMultiplier(1.0f);
            playerController.enabled = true;
        }
        VRGameManager.Instance.TransitionToPanel(VRGameManager.Instance.ChapterPanel);
        resultsUI.SetActive(false);
        currentOpponent.SetActive(false);
        VRRecenter.Instance.Recenter(Vector3.zero);
        if (UIPositioner.Instance != null) UIPositioner.Instance.PlaceInFrontOfPlayer();
        VRGameManager.Instance.DeactivateAllChapterContent();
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