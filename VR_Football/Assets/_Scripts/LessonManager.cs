using UnityEngine;
using System.Collections;

public class LessonManager : MonoBehaviour
{
    public static LessonManager Instance { get; private set; }
    public Transform uiRoot;
    public GameObject videoOptionPrefab;
    public TimerUI timerUI;

    ExerciseData currentExercise;

    // NEW: context fields
    public string currentLessonName { get; private set; }
    public string currentChapterId { get; private set; } // you can set this as you prefer

    void Awake() { Instance = this; }

    // Update LoadLesson to set context
    public void LoadLesson(LessonData lesson)
    {
        // Set current lesson context (chapter id = lesson index prefixed)
        currentLessonName = lesson.lessonName;
        int lessonIndex = GameManager.Instance != null ? GameManager.Instance.currentLessonIndex : 0;
        currentChapterId = $"L{lessonIndex + 1}"; // L1, L2... change format if you want a different id

        GameManager.Instance.currentExerciseIndex = 0;
        LoadExercise(lesson.exercises[0]);
    }

    public void LoadExercise(ExerciseData exercise)
    {
        currentExercise = exercise;
        if (UIController.Instance != null)
        {
            // show question and also optionally the current lesson name on UI
            UIController.Instance.ShowQuestion(exercise.questionText);
            UIController.Instance.ShowLessonHeader(currentLessonName, currentChapterId); // optional UI call, see UIController update below
            UIController.Instance.ClearOptions();
        }

        for (int i = 0; i < exercise.videoClips.Length; i++)
        {
            var go = Instantiate(videoOptionPrefab, uiRoot);
            var opt = go.GetComponent<VideoOptionUI>();
            if (opt != null)
                opt.Setup(i, exercise.videoClips[i], OnOptionSelected);
        }
        if (timerUI != null)
            timerUI.StartTimer(exercise.timeLimit, OnTimeUp);
    }

    void OnOptionSelected(int index)
    {
        if (timerUI != null)
        {
            timerUI.StopTimer();
            timerUI.ResetTimer(); // ensures display shows 0 or appropriate value
        }
        bool correct = index == currentExercise.correctIndex;
        // Pass lesson context to ScoreManager
        ScoreManager.Instance.ProcessAnswer(currentExercise, timerUI != null ? timerUI.TimeRemaining : 0f, correct, currentLessonName, currentChapterId);
        StartCoroutine(PlayFeedbackAndContinue(correct));
    }

    void OnTimeUp()
    {
        // timed out
        ScoreManager.Instance.ProcessAnswer(currentExercise, 0f, false, currentLessonName, currentChapterId);
        StartCoroutine(PlayFeedbackAndContinue(false));
    }

    System.Collections.IEnumerator PlayFeedbackAndContinue(bool correct)
    {
        if (correct)
        {
            if (FeedbackManager.Instance != null)
                yield return FeedbackManager.Instance.PlayCorrect(currentExercise.animationPrefab);
        }
        else
        {
            if (FeedbackManager.Instance != null)
                yield return FeedbackManager.Instance.PlayIncorrect(currentExercise.wrongAnimationPrefab, currentExercise.animationPrefab);
        }

        GameManager.Instance.NextExercise();
    }
}
