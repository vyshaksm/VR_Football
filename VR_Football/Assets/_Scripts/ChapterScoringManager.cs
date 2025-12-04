// ChapterScoringManager.cs
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class ChapterScoringManager : MonoBehaviour
{
    [Header("Chapter Settings")]
    public string chapterName = "Default Chapter";
    public float maxTimeAllowed = 5.0f; // Max time for an exercise
    private const int MAX_EXERCISE_SCORE = 100;

    [Header("UI References (Assigned dynamically)")]
    // References are stored here but assigned by the Chapter Manager
    private TextMeshProUGUI timerText;
    private Image timeBarImage;

    [Header("Internal Tracking")]
    private float startTime;
    private int chapterTotalScore = 0;

    /// <summary>
    /// Public method to dynamically assign the timer UI components for the current exercise.
    /// This resolves the issue of having multiple timer displays across different panels.
    /// </summary>
    public void SetCurrentTimerUI(TextMeshProUGUI newTimerText, Image newTimeBarImage)
    {
        this.timerText = newTimerText;
        this.timeBarImage = newTimeBarImage;
    }

    /// <summary>
    /// Call this when a new exercise begins.
    /// </summary>
    public void StartExerciseTimer()
    {
        startTime = Time.time;

        // Reset bar to full when timer starts
        if (timeBarImage != null)
        {
            timeBarImage.fillAmount = 1f;
        }

        // Start the continuous update of the timer UI
        InvokeRepeating(nameof(UpdateTimerUI), 0f, 0.1f);
    }

    /// <summary>
    /// Update the timer UI and time bar every 0.1 seconds.
    /// </summary>
    private void UpdateTimerUI()
    {
        float elapsedTime = Time.time - startTime;
        float remainingTime = Mathf.Max(0, maxTimeAllowed - elapsedTime);

        float fillRatio = remainingTime / maxTimeAllowed;

        if (timeBarImage != null)
        {
            timeBarImage.fillAmount = fillRatio;
        }

        if (timerText != null)
        {
            timerText.text = remainingTime.ToString("F1");
        }

        // Check for timeout
        if (remainingTime <= 0)
        {
            CancelInvoke(nameof(UpdateTimerUI));

            // The Chapter Manager (FootballChapter1Manager) will monitor for this 
            // state (time > maxTimeAllowed) and handle the failure flow (showing results).

            // We still call SubmitAnswer to calculate the final 0 score and hide the timer UI cleanly.
            SubmitAnswer(false, false);
        }
    }

    /// <summary>
    /// Call this method when the player selects an option or when a timeout occurs.
    /// This calculates the score and manages the total accumulation.
    /// </summary>
    /// <param name="isCorrect">True if the player chose the correct option.</param>
    /// <param name="isLastExercise">True if this exercise is the final scoring event of the chapter.</param>
    public void SubmitAnswer(bool isCorrect, bool isLastExercise)
    {
        CancelInvoke(nameof(UpdateTimerUI));

        float elapsedTime = Time.time - startTime;
        float remainingTime = Mathf.Max(0, maxTimeAllowed - elapsedTime);

        // Final UI update
        if (timeBarImage != null)
        {
            timeBarImage.fillAmount = remainingTime / maxTimeAllowed;
        }
        if (timerText != null) timerText.text = "0.0";

        // 1. Calculate the score
        int score = CalculateExerciseScore(isCorrect, remainingTime);

        // 2. Add score to the chapter total
        chapterTotalScore += score;

        // 3. Check if the chapter is complete
        if (isLastExercise)
        {
            RecordFinalScore();
        }
    }

    /// <summary>
    /// Calculates the score based on remaining time if the answer is correct.
    /// </summary>
    private int CalculateExerciseScore(bool isCorrect, float remainingTime)
    {
        // Award 0 points if wrong answer or time ran out
        if (!isCorrect || remainingTime <= 0)
        {
            return 0;
        }

        // Score formula: (Remaining Time / Max Time) * Max Score per Exercise
        float scoreFraction = remainingTime / maxTimeAllowed;
        int score = Mathf.RoundToInt(scoreFraction * MAX_EXERCISE_SCORE);

        return score;
    }

    // --- Public Methods for Chapter Manager Interaction ---

    /// <summary>
    /// Resets the total score accumulator. Called when a chapter restarts.
    /// </summary>
    public void ResetTotalScore()
    {
        chapterTotalScore = 0;
    }

    /// <summary>
    /// Returns the current accumulated score for display purposes.
    /// </summary>
    public int GetTotalScore()
    {
        return chapterTotalScore;
    }

    /// <summary>
    /// Saves the accumulated total score to the VRGameManager.
    /// </summary>
    public void RecordFinalScore()
    {
        if (VRGameManager.Instance == null)
        {
            Debug.LogError("VRGameManager not found! Cannot save score.");
            return;
        }

        VRGameManager.Instance.RecordChapterScore(chapterName, chapterTotalScore);
    }
}