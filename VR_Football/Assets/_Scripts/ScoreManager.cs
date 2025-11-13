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

    // UPDATED signature: added lessonName and chapterId
    public void ProcessAnswer(ExerciseData exercise, float timeRemaining, bool correct, string lessonName, string chapterId)
    {
        int gained = 0;
        if (correct)
        {
            float fraction = exercise.timeLimit > 0f ? (timeRemaining / exercise.timeLimit) : 0f;
            gained = Mathf.RoundToInt(exercise.basePoints * (0.5f + 0.5f * fraction));
            totalScore += gained;
            if (UIController.Instance != null)
                UIController.Instance.ShowScoreGain(gained);
        }
        else
        {
            if (UIController.Instance != null)
                UIController.Instance.ShowWrong();
        }

        if (DataPersistence.Instance != null)
            DataPersistence.Instance.RecordAttempt(lessonName, chapterId, exercise.id, correct, gained, timeRemaining);
    }
}
