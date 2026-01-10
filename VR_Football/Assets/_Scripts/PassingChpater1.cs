using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class PassingChapter1 : MonoBehaviour
{
    public enum ChapterState { WaitingToStart, PassingSequence, GazeCheck, MovingField, Complete }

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
    public float moveSpeed = 3.5f;
    public float rotationSpeed = 4.0f; // Human-like reaction speed

    [Header("Ball Physics & Movement")]
    public float passHeight = 0.8f;
    public float passDuration = 1.8f;
    public float ballFloorOffset = 0.15f;

    [Header("VR Player Gaze Settings")]
    public float lookSensitivity = 0.45f;
    public float gazeSphereRadius = 2.0f;

    [Header("UI Panel References")]
    public GameObject chapterStartUI;
    public GameObject resultsUI;
    public TMP_Text resultText;

    [Header("Stage Parameters")]
    public string chapterName = "Chapter 4: Passing Basics";
    public Vector3 playerStartPosition = Vector3.zero;

    private ChapterState currentState = ChapterState.WaitingToStart;
    private Dictionary<GameObject, Vector3> startPositions = new Dictionary<GameObject, Vector3>();
    private Dictionary<GameObject, Quaternion> startRotations = new Dictionary<GameObject, Quaternion>();
    private bool isInitialized = false;

    void Start()
    {
        scoreManager.chapterName = this.chapterName;
        ResetChapter();
    }

    private void InitializePositions()
    {
        if (isInitialized) return;
        RecordPosition(goalkeeper);
        RecordPosition(teamPlayer2);
        RecordPosition(teamPlayer5);
        if (allTeammates != null) foreach (GameObject go in allTeammates) RecordPosition(go);
        if (allOpponents != null) foreach (GameObject go in allOpponents) RecordPosition(go);
        isInitialized = true;
    }

    private void RecordPosition(GameObject go)
    {
        if (go != null && !startPositions.ContainsKey(go))
        {
            startPositions[go] = go.transform.position;
            startRotations[go] = go.transform.rotation;
        }
    }

    public void ResetChapter()
    {
        InitializePositions();
        StopAllCoroutines();

        if (VRRecenter.Instance != null) VRRecenter.Instance.Recenter(playerStartPosition);
        if (playerController != null)
        {
            playerController.SetMoveScaleMultiplier(1.0f);
            playerController.enabled = true;
        }

        foreach (var entry in startPositions) if (entry.Key != null) ResetPlayerObject(entry.Key);

        if (ball != null && goalkeeper != null && startPositions.ContainsKey(goalkeeper))
            ball.transform.position = startPositions[goalkeeper] + (Vector3.up * ballFloorOffset);

        currentState = ChapterState.WaitingToStart;
        SetUIVisibility(chapterStartUI);
        scoreManager.ResetTotalScore();
    }

    private void ResetPlayerObject(GameObject player)
    {
        player.transform.position = startPositions[player];
        player.transform.rotation = startRotations[player];
        Animator anim = player.GetComponent<Animator>();
        if (anim != null) { anim.Play("Idle", 0, 0f); anim.SetBool("Move", false); }
    }

    // --- CHAPTER FLOW ---

    public void StartChapter()
    {
        InitializePositions();
        SetUIVisibility(null);
        currentState = ChapterState.PassingSequence;

        // ? THE FIX: Start the global tracking loop as soon as the chapter begins
        StartCoroutine(GlobalBallTrackingRoutine());

        StartCoroutine(ExecutePassingSequence());
    }

    /// <summary>
    /// ? GLOBAL TRACKING LOOP: Every frame, every player on the pitch 
    /// adjusts their body to face the ball.
    /// </summary>
    IEnumerator GlobalBallTrackingRoutine()
    {
        while (currentState != ChapterState.WaitingToStart)
        {
            if (ball != null)
            {
                foreach (GameObject player in allTeammates)
                {
                    // Don't rotate the VR player's head automatically
                    if (player != null && player != playerRig.gameObject)
                        RotateTowards(player, ball.transform.position);
                }

                foreach (GameObject player in allOpponents)
                {
                    if (player != null) RotateTowards(player, ball.transform.position);
                }
            }
            yield return null;
        }
    }

    IEnumerator ExecutePassingSequence()
    {
        yield return StartCoroutine(PassBallRoutine(goalkeeper, teamPlayer2));
        yield return StartCoroutine(PassBallRoutine(teamPlayer2, teamPlayer5));

        if (!IsTargetInView(teamPlayer5.transform) && !IsTargetInView(ball.transform))
        {
            ShowResults(false, "Failed! You weren't watching the play.");
            yield break;
        }

        yield return StartCoroutine(PassBallRoutine(teamPlayer5, playerRig.gameObject));

        currentState = ChapterState.MovingField;
        TriggerFieldMovement();

        yield return new WaitForSeconds(3.0f);
        scoreManager.RecordFinalScore();
        ShowResults(true, "Great Job! You received the ball.");
    }

    IEnumerator PassBallRoutine(GameObject passer, GameObject receiver)
    {
        if (passer == null || receiver == null) yield break;

        Animator passerAnim = passer.GetComponent<Animator>();
        if (passerAnim != null) passerAnim.SetTrigger("Pass");

        yield return new WaitForSeconds(0.15f);

        float elapsed = 0;
        Vector3 startPos = ball.transform.position;

        while (elapsed < passDuration)
        {
            float t = elapsed / passDuration;
            float smoothT = Mathf.SmoothStep(0, 1, t);

            Vector3 targetPos = receiver.transform.position;
            targetPos.y += ballFloorOffset;

            Vector3 currentPos = Vector3.Lerp(startPos, targetPos, smoothT);
            currentPos.y += Mathf.Sin(smoothT * Mathf.PI) * passHeight;
            ball.transform.position = currentPos;

            elapsed += Time.deltaTime;
            yield return null;
        }

        ball.transform.position = receiver.transform.position + (Vector3.up * ballFloorOffset);
        if (passerAnim != null) passerAnim.Play("Idle");
        yield return new WaitForSeconds(0.4f); // Natural pause between passes
    }

    private void RotateTowards(GameObject actor, Vector3 targetPos)
    {
        if (actor == null) return;
        Vector3 direction = (targetPos - actor.transform.position).normalized;
        direction.y = 0; // Prevent tilting or jumping artifacts

        if (direction != Vector3.zero)
        {
            Quaternion targetRot = Quaternion.LookRotation(direction);
            // Slerp creates a human-like turning motion
            actor.transform.rotation = Quaternion.Slerp(actor.transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }
    }

    // --- VIEW DETECTION & MOVEMENT ---

    bool IsTargetInView(Transform target)
    {
        if (target == null) return false;
        Vector3 dirToTarget = (target.position - playerCamera.position).normalized;
        float alignment = Vector3.Dot(playerCamera.forward, dirToTarget);
        if (alignment > lookSensitivity) return true;

        Ray ray = new Ray(playerCamera.position, playerCamera.forward);
        if (Physics.SphereCast(ray, gazeSphereRadius, out RaycastHit hit, 20f))
        {
            if (hit.transform == target || hit.transform.IsChildOf(target)) return true;
        }
        return false;
    }

    void TriggerFieldMovement()
    {
        foreach (GameObject player in allTeammates) if (player != null && player != playerRig.gameObject) StartCoroutine(MovePlayerToTarget(player));
        foreach (GameObject player in allOpponents) if (player != null) StartCoroutine(MovePlayerToTarget(player));
    }

    IEnumerator MovePlayerToTarget(GameObject player)
    {
        Transform target = player.transform.Find("targetposition");
        if (target == null) yield break;

        Animator anim = player.GetComponent<Animator>();
        if (anim != null) anim.SetBool("Move", true);

        while (Vector3.Distance(player.transform.position, target.position) > 0.25f)
        {
            player.transform.position = Vector3.MoveTowards(player.transform.position, target.position, moveSpeed * Time.deltaTime);
            // Note: GlobalBallTrackingRoutine handles the rotation while they move
            yield return null;
        }

        if (anim != null) anim.SetBool("Move", false);
    }

    // --- UI & UTILITY ---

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
        SetUIVisibility(resultsUI);
        resultText.text = success ? "SUCCESS!\n" + msg : "FAILED!\n" + msg;
    }

    public void OnRestartChapterClicked() => ResetChapter();

    public void OnGoToChapterPanelClicked()
    {
        VRGameManager.Instance.TransitionToPanel(VRGameManager.Instance.ChapterPanel);
        VRRecenter.Instance.Recenter(Vector3.zero);
        VRGameManager.Instance.DeactivateAllChapterContent();
    }
}