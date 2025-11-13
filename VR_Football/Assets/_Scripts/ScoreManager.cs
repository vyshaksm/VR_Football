using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }
    public int totalScore;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    /// <summary>
    /// Process the answer and return points gained (0 if wrong).
    /// runId is forwarded to data persistence so attempts are grouped per lesson run.
    /// </summary>
    public int ProcessAnswer(ExerciseData exercise, float timeRemaining, bool correct, string lessonName = null, string chapterId = null, string runId = null)
    {
        int gained = 0;
        if (correct)
        {
            float fraction = exercise.timeLimit > 0f ? (timeRemaining / exercise.timeLimit) : 0f;
            gained = Mathf.RoundToInt(exercise.basePoints * (0.5f + 0.5f * fraction));
            totalScore += gained;
        }

        if (DataPersistence.Instance != null)
        {
            // use empty strings if null
            DataPersistence.Instance.RecordAttempt(runId ?? "", lessonName ?? "", chapterId ?? "", exercise.id, correct, gained, timeRemaining);
        }

        return gained;
    }
}
