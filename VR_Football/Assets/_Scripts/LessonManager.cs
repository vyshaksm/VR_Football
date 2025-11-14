using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Orchestrates the flow of a single lesson, managing exercises,
/// timers, user selections, and UI panel transitions.
/// </summary>
public class LessonManager : MonoBehaviour
{
    public static LessonManager Instance { get; private set; }

    [Header("UI & Prefabs")]
    public Transform uiRoot;                     // parent for instantiating video option prefabs
    public GameObject videoOptionPrefab;         // prefab with Button + VideoUIController + VideoOptionUI
    public TimerUI timerUI;                      // assign your TimerUI instance
    public AnswerResultPanel answerResultPanel;  // assign the result panel instance in inspector

    [Header("Panels (UI switching)")]
    public GameObject exercisePanel;             // the main exercise UI panel (to hide/show)
    public GameObject lessonsPanel;              // lessons list panel (to show when lesson ends)

    [Header("Context")]
    public string currentLessonName { get; private set; }
    public string currentChapterId { get; private set; }

    // Internal runtime state
    private ExerciseData currentExercise;
    private string currentRunId;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    #region Lesson / Exercise Loading

    /// <summary>
    /// Start a lesson (LessonData contains exercises). Initializes a runId for grouping attempts.
    /// </summary>
    public void LoadLesson(LessonData lesson)
    {
        if (lesson == null)
        {
            Debug.LogWarning("[LessonManager] LoadLesson called with null.");
            return;
        }

        currentLessonName = lesson.lessonName;
        int lessonIndex = GameManager.Instance != null ? GameManager.Instance.currentLessonIndex : 0;
        currentChapterId = $"L{lessonIndex + 1}";

        // Start a new run id
        currentRunId = DataPersistence.Instance != null ? DataPersistence.Instance.StartLessonRun(currentLessonName, currentChapterId) : Guid.NewGuid().ToString();

        // Reset GameManager's exercise index and load first exercise
        if (GameManager.Instance != null) GameManager.Instance.currentExerciseIndex = 0;
        if (lesson.exercises != null && lesson.exercises.Length > 0)
            LoadExercise(lesson.exercises[0]);
        else
            Debug.LogWarning("[LessonManager] Lesson has no exercises.");
    }

    /// <summary>
    /// Load a single exercise: show question, spawn options (shuffled), start timer.
    /// </summary>
    public void LoadExercise(ExerciseData exercise)
    {
        if (exercise == null)
        {
            Debug.LogWarning("[LessonManager] LoadExercise called with null.");
            return;
        }

        exercisePanel.SetActive(true);
        lessonsPanel.SetActive(false);

        currentExercise = exercise;

        // Update UI
        if (UIController.Instance != null)
        {
            UIController.Instance.ShowQuestion(exercise.questionText);
            UIController.Instance.ShowLessonHeader(currentLessonName, currentChapterId);
            UIController.Instance.ClearOptions();
        }

        // Spawn options in random order
        int count = exercise.videoClips != null ? exercise.videoClips.Length : 0;
        int[] order = new int[count];
        for (int i = 0; i < count; i++) order[i] = i;
        for (int i = 0; i < count; i++)
        {
            int rnd = UnityEngine.Random.Range(i, count);
            (order[i], order[rnd]) = (order[rnd], order[i]); // Modern tuple swap
        }

        for (int spawnIndex = 0; spawnIndex < count; spawnIndex++)
        {
            int clipIndex = order[spawnIndex];
            var go = Instantiate(videoOptionPrefab, uiRoot);
            var opt = go.GetComponent<VideoOptionUI>();
            if (opt != null)
                opt.Setup(clipIndex, exercise.videoClips[clipIndex], OnOptionSelected);
        }

        // Timer: always reset then start
        if (timerUI != null)
        {
            timerUI.StopTimer();
            timerUI.ResetTimer();
            timerUI.StartTimer(exercise.timeLimit, OnTimeUp);
        }

        // Optionally play question narration
        if (currentExercise != null && currentExercise.questionVoiceClip != null)
        {
            AudioManager.Instance?.PlayVoice(currentExercise.questionVoiceClip);
        }
    }

    #endregion

    #region User Actions: selection and timeup

    /// <summary>
    /// Called by the VideoOptionUI when a video option is selected.
    /// </summary>
    public void OnOptionSelected(int selectedIndex)
    {
        if (timerUI != null) timerUI.StopTimer();
        DisableAllOptions();

        bool correct = (currentExercise != null && selectedIndex == currentExercise.correctIndex);

        int pointsGained = ScoreManager.Instance.ProcessAnswer(currentExercise,
            timerUI != null ? timerUI.TimeRemaining : 0f,
            correct, currentLessonName, currentChapterId, currentRunId);

        var lesson = GameManager.Instance.lessons[GameManager.Instance.currentLessonIndex];
        bool isLastExercise = GameManager.Instance.currentExerciseIndex >= lesson.exercises.Length - 1;

        int lessonTotalForThisRun = DataPersistence.Instance != null ? DataPersistence.Instance.GetTotalForRun(currentRunId) : pointsGained;
        int bestScoreForLesson = DataPersistence.Instance != null ? DataPersistence.Instance.GetBestScoreForLesson(currentLessonName, currentChapterId) : lessonTotalForThisRun;

        Action onPlayAnim = () =>
        {
            if (currentExercise == null) return;

            GameObject prefabToPlay = null;
            if (currentExercise.clipAnimationPrefabs != null &&
                selectedIndex >= 0 && selectedIndex < currentExercise.clipAnimationPrefabs.Length)
            {
                prefabToPlay = currentExercise.clipAnimationPrefabs[selectedIndex];
            }
            PlayAnswerAnimation(prefabToPlay, correct);
        };

        Action onNext = () =>
        {
            if (isLastExercise)
            {
                if (exercisePanel != null) exercisePanel.SetActive(false);
                if (lessonsPanel != null) lessonsPanel.SetActive(true);
            }
            else
            {
                GameManager.Instance.NextExercise();
            }
        };

        Action showPanel = () =>
        {
            if (answerResultPanel != null)
            {
                answerResultPanel.Show(correct, pointsGained, onPlayAnim, onNext, isLastExercise, lessonTotalForThisRun, bestScoreForLesson);
            }
            else
            {
                StartCoroutine(FallbackPlayThenNext(correct, selectedIndex, isLastExercise));
            }
        };

        // Play feedback voice first, then show panel.
        if (correct)
        {
            AudioManager.Instance?.PlayCorrectVoice();
            showPanel();
        }
        else
        {
            AudioManager.Instance?.PlayWrongVoice();
            showPanel();
        }
    }

    /// <summary>
    /// Time has run out for the current exercise.
    /// </summary>
    public void OnTimeUp()
    {
        if (timerUI != null) timerUI.StopTimer();
        DisableAllOptions();

        int pointsGained = ScoreManager.Instance.ProcessAnswer(currentExercise, 0f, false, currentLessonName, currentChapterId, currentRunId);

        var lesson = GameManager.Instance.lessons[GameManager.Instance.currentLessonIndex];
        bool isLastExercise = GameManager.Instance.currentExerciseIndex >= lesson.exercises.Length - 1;

        int lessonTotalForThisRun = DataPersistence.Instance != null ? DataPersistence.Instance.GetTotalForRun(currentRunId) : pointsGained;
        int bestScoreForLesson = DataPersistence.Instance != null ? DataPersistence.Instance.GetBestScoreForLesson(currentLessonName, currentChapterId) : lessonTotalForThisRun;

        Action onPlayAnim = () =>
        {
            if (currentExercise == null) return;

            int correctClip = currentExercise.correctIndex;
            GameObject prefabToPlay = null;
            if (currentExercise.clipAnimationPrefabs != null &&
                correctClip >= 0 && correctClip < currentExercise.clipAnimationPrefabs.Length)
            {
                prefabToPlay = currentExercise.clipAnimationPrefabs[correctClip];
            }
            PlayAnswerAnimation(prefabToPlay, true);
        };

        Action onNext = () =>
        {
            if (isLastExercise)
            {
                if (exercisePanel != null) exercisePanel.SetActive(false);
                if (lessonsPanel != null) lessonsPanel.SetActive(true);
            }
            else
            {
                GameManager.Instance.NextExercise();
            }
        };

        Action showPanel = () =>
        {
            if (answerResultPanel != null)
            {
                answerResultPanel.Show(false, pointsGained, onPlayAnim, onNext, isLastExercise, lessonTotalForThisRun, bestScoreForLesson);
            }
            else
            {
                StartCoroutine(FallbackPlayThenNext(true, -1, isLastExercise));
            }
        };

        AudioManager.Instance?.PlayTimeUpVoice();
        showPanel();
    }

    #endregion

    #region Helpers / Placeholders

    /// <summary>
    /// Disable all option buttons under the uiRoot to prevent multiple clicks.
    /// </summary>
    void DisableAllOptions()
    {
        if (uiRoot == null) return;
        var buttons = uiRoot.GetComponentsInChildren<Button>(true);
        foreach (var b in buttons) b.interactable = false;
    }

    /// <summary>
    /// Fallback path used if AnswerResultPanel not present.
    /// </summary>
    IEnumerator FallbackPlayThenNext(bool playCorrectPrefab, int selectedIndex, bool isLastExercise)
    {
        GameObject prefabToPlay = null;

        if (currentExercise != null)
        {
            int clipIndex = playCorrectPrefab ? currentExercise.correctIndex : selectedIndex;
            if (currentExercise.clipAnimationPrefabs != null &&
                clipIndex >= 0 && clipIndex < currentExercise.clipAnimationPrefabs.Length)
            {
                prefabToPlay = currentExercise.clipAnimationPrefabs[clipIndex];
            }
        }

        PlayAnswerAnimation(prefabToPlay, playCorrectPrefab);

        // short pause 
        yield return new WaitForSeconds(0.25f);

        // **FIXED:** Now correctly handles the last exercise case
        if (isLastExercise)
        {
            if (exercisePanel != null) exercisePanel.SetActive(false);
            if (lessonsPanel != null) lessonsPanel.SetActive(true);
        }
        else
        {
            GameManager.Instance.NextExercise();
        }
    }

    /// <summary>
    /// Placeholder stub for playing an answer animation.
    /// Implement animation logic here in the future.
    /// </summary>
    private void PlayAnswerAnimation(GameObject animationPrefab, bool correct)
    {
        // (Implementation to be added)
    }

    #endregion
}