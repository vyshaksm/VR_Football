// DefenceChapter2Left.cs
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DefenceChapter2Left : MonoBehaviour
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

    [Header("Chapter 2 Specifics")]
    public float leftAngleOffset = -45f;
    public float lateralMoveDistance = 4.0f;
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

    [Header("Blink Settings")]
    public float blinkDuration = 0.5f;
    public Color correctBlinkColor = Color.green;
    public Color wrongBlinkColor = Color.red;
    public Color normalColor = Color.white;
    public int blinkCount = 2;

    [Header("Stage Parameters")]
    public string chapterName = "Chapter 2: Lateral Defense Left";
    public float stage1StopDistance = 2.0f;
    public float stage2StopDistance = 1.5f;
    public float holdTimeRequired = 5.0f;

    [Header("Hold Position Check")]
    public GameObject circle1;
    public GameObject circle2;
    public float holdCheckInterval = 0.1f;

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

        Vector3 movementDir = Quaternion.Euler(0, leftAngleOffset, 0) * Vector3.forward;
        currentOpponent.transform.rotation = Quaternion.LookRotation(movementDir);

        float reactionTimer = 0f;
        bool hasMovedLeft = false;

        while (currentOpponent != null)
        {
            float distToPlayer = Vector3.Distance(currentOpponent.transform.position, playerRig.position);
            currentOpponent.transform.position += movementDir * approachSpeed * Time.deltaTime;

            // --- BYPASS CHECK ---
            // If the opponent moves behind the player's Z position
            if (currentOpponent.transform.position.z < playerRig.position.z - 0.5f)
            {
                if (opponentAnimator != null) opponentAnimator.SetBool("Move", false);
                scoreManager.RecordFinalScore();
                ShowResults(false, "Failed! The attacker bypassed your defense.");
                yield break;
            }

            if (!hasMovedLeft)
            {
                reactionTimer += Time.deltaTime;
                Vector2 input = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick);
                if (input.x < -0.5f) hasMovedLeft = true;

                bool isMovingWrongWay = (input.x > 0.5f || Mathf.Abs(input.y) > 0.5f);
                if ((reactionTimer > reactionTimeLimit && !hasMovedLeft) || (isMovingWrongWay && !hasMovedLeft))
                {
                    scoreManager.RecordFinalScore();
                    ShowResults(false, "Wrong Move!\nmust move left immediately.");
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
        circle1.SetActive(true);
        circle2.SetActive(true);
        StartCoroutine(HoldPositionRoutine());
    }

    IEnumerator HoldPositionRoutine()
    {
        float holdTimer = 0f;
        float minRadius = Mathf.Min(circle1.transform.lossyScale.x, circle2.transform.lossyScale.x) / 2f;
        float maxRadius = Mathf.Max(circle1.transform.lossyScale.x, circle2.transform.lossyScale.x) / 2f;

        while (holdTimer < holdTimeRequired)
        {
            float playerDistance = Vector3.Distance(playerRig.position, currentOpponent.transform.position);
            if (playerDistance >= minRadius && playerDistance <= maxRadius)
                holdTimer += holdCheckInterval;
            else
            {
                scoreManager.RecordFinalScore();
                ShowResults(false, "Out of position!");
                yield break;
            }
            yield return new WaitForSeconds(holdCheckInterval);
        }

        // --- SUPPORT STEAL SEQUENCE ---
        if (supportPlayer != null)
        {
            supportPlayer.SetActive(true);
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
            yield return new WaitForSeconds(1.0f);
        }

        scoreManager.RecordFinalScore();
        ShowResults(true, $"Perfect Positioning!\n\nChapter Complete!\nTotal Score: {scoreManager.GetTotalScore()}");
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

        Vector3 movementDir = Quaternion.Euler(0, leftAngleOffset, 0) * Vector3.forward;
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
    }

    public void OnRestartChapterClicked() => ResetChapter();

    public void OnGoToChapterPanelClicked()
    {
        if (playerController != null)
        {
            playerController.SetMoveScaleMultiplier(1.0f);
            playerController.enabled = true;
        }
        if (VRRecenter.Instance != null) VRRecenter.Instance.Recenter(Vector3.zero);
        VRGameManager.Instance.TransitionToPanel(VRGameManager.Instance.ChapterPanel);
        resultsUI.SetActive(false);
        currentOpponent.SetActive(false);
        if (UIPositioner.Instance != null) UIPositioner.Instance.PlaceInFrontOfPlayer();
        VRGameManager.Instance.DeactivateAllChapterContent();
    }
}