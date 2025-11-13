using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System;

public class LessonManager : MonoBehaviour
{
    public static LessonManager Instance { get; private set; }

    [Header("UI & Prefabs")]
    public Transform uiRoot;                     // where VideoOption prefabs are instantiated
    public GameObject videoOptionPrefab;         // prefab with Button + VideoUIController + VideoOptionUI
    public TimerUI timerUI;
    public AnswerResultPanel answerResultPanel;  // result panel instance

    [Header("Context")]
    public string currentLessonName { get; private set; }
    public string currentChapterId { get; private set; }

    // internal
    private ExerciseData currentExercise;
    private string currentRunId;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void LoadLesson(LessonData lesson)
    {
        if (lesson == null) return;

        currentLessonName = lesson.lessonName;
        int lessonIndex = GameManager.Instance != null ? GameManager.Instance.currentLessonIndex : 0;
        currentChapterId = $"L{lessonIndex + 1}";

        // start run id
        currentRunId = DataPersistence.Instance != null ? DataPersistence.Instance.StartLessonRun(currentLessonName, currentChapterId) : Guid.NewGuid().ToString();

        GameManager.Instance.currentExerciseIndex = 0;
        LoadExercise(lesson.exercises[0]);
    }

    public void LoadExercise(ExerciseData exercise)
    {
        if (exercise == null) return;
        currentExercise = exercise;

        if (UIController.Instance != null)
        {
            UIController.Instance.ShowQuestion(exercise.questionText);
            UIController.Instance.ShowLessonHeader(currentLessonName, currentChapterId);
            UIController.Instance.ClearOptions();
        }

        // Shuffle spawn order to avoid positional memorization
        int count = exercise.videoClips != null ? exercise.videoClips.Length : 0;
        int[] order = new int[count];
        for (int i = 0; i < count; i++) order[i] = i;
        for (int i = 0; i < count; i++)
        {
            int rnd = UnityEngine.Random.Range(i, count);
            int tmp = order[i]; order[i] = order[rnd]; order[rnd] = tmp;
        }

        for (int spawnIndex = 0; spawnIndex < count; spawnIndex++)
        {
            int clipIndex = order[spawnIndex];
            var go = Instantiate(videoOptionPrefab, uiRoot);
            var opt = go.GetComponent<VideoOptionUI>();
            if (opt != null)
                opt.Setup(clipIndex, exercise.videoClips[clipIndex], OnOptionSelected);
        }

        if (timerUI != null)
        {
            timerUI.StopTimer();
            timerUI.ResetTimer();
            timerUI.StartTimer(exercise.timeLimit, OnTimeUp);
        }
    }

    /// <summary>
    /// Called by VideoOptionUI when an option is clicked.
    /// selectedIndex is the original clip index (not the spawn order index).
    /// </summary>
    public void OnOptionSelected(int selectedIndex)
    {
        // ensure timer stopped
        if (timerUI != null) timerUI.StopTimer();

        // disable options
        DisableAllOptions();

        bool correct = (currentExercise != null && selectedIndex == currentExercise.correctIndex);

        // compute points and persist (forward runId)
        int pointsGained = ScoreManager.Instance.ProcessAnswer(currentExercise,
            timerUI != null ? timerUI.TimeRemaining : 0f,
            correct, currentLessonName, currentChapterId, currentRunId);

        // is last exercise?
        var lesson = GameManager.Instance.lessons[GameManager.Instance.currentLessonIndex];
        bool isLastExercise = GameManager.Instance.currentExerciseIndex >= lesson.exercises.Length - 1;

        // totals for UI
        int lessonTotalForThisRun = DataPersistence.Instance != null ? DataPersistence.Instance.GetTotalForRun(currentRunId) : pointsGained;
        int bestScoreForLesson = DataPersistence.Instance != null ? DataPersistence.Instance.GetBestScoreForLesson(currentLessonName, currentChapterId) : lessonTotalForThisRun;

        // Configure PlayAnimation callback: play prefab for selectedIndex if user clicked; if timeup use correctIndex (handled in OnTimeUp).
        Action onPlayAnim = () =>
        {
            if (currentExercise == null) return;
            GameObject prefabToPlay = null;
            if (currentExercise.clipAnimationPrefabs != null &&
                selectedIndex >= 0 && selectedIndex < currentExercise.clipAnimationPrefabs.Length)
            {
                prefabToPlay = currentExercise.clipAnimationPrefabs[selectedIndex];
            }

            if (prefabToPlay != null && FeedbackManager.Instance != null)
            {
                StartCoroutine(FeedbackManager.Instance.PlaySequenceWithSfx(prefabToPlay, correct));
            }
        };

        Action onNext = () =>
        {
            if (isLastExercise)
            {
                // show lessons list or main menu
                UnityEngine.SceneManagement.SceneManager.LoadScene("Main");
            }
            else
            {
                GameManager.Instance.NextExercise();
            }
        };

        if (answerResultPanel != null)
        {
            answerResultPanel.Show(correct, pointsGained, onPlayAnim, onNext, isLastExercise, lessonTotalForThisRun, bestScoreForLesson);
        }
        else
        {
            // fallback: play then proceed
            StartCoroutine(FallbackPlayThenNext(correct, selectedIndex));
        }
    }

    public void OnTimeUp()
    {
        if (timerUI != null) timerUI.StopTimer();
        DisableAllOptions();

        // treat time up as wrong for scoring, but PlayAnimation should show the correct clip's prefab
        //bool correctForScoring = false;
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
            if (currentExercise.clipAnimationPrefabs != null && correctClip >= 0 && correctClip < currentExercise.clipAnimationPrefabs.Length)
                prefabToPlay = currentExercise.clipAnimationPrefabs[correctClip];

            if (prefabToPlay != null && FeedbackManager.Instance != null)
                StartCoroutine(FeedbackManager.Instance.PlaySequenceWithSfx(prefabToPlay, true));
        };

        Action onNext = () =>
        {
            if (isLastExercise)
                UnityEngine.SceneManagement.SceneManager.LoadScene("Main");
            else
                GameManager.Instance.NextExercise();
        };

        if (answerResultPanel != null)
        {
            // show panel: scored 0 for timeup
            answerResultPanel.Show(false, pointsGained, onPlayAnim, onNext, isLastExercise, lessonTotalForThisRun, bestScoreForLesson);
        }
        else
        {
            // fallback: play correct animation then continue
            StartCoroutine(FallbackPlayThenNext(true, -1));
        }
    }

    IEnumerator FallbackPlayThenNext(bool playCorrectPrefab, int selectedIndex)
    {
        GameObject prefabToPlay = null;
        if (currentExercise != null)
        {
            if (playCorrectPrefab)
            {
                int c = currentExercise.correctIndex;
                if (currentExercise.clipAnimationPrefabs != null && c >= 0 && c < currentExercise.clipAnimationPrefabs.Length)
                    prefabToPlay = currentExercise.clipAnimationPrefabs[c];
            }
            else
            {
                if (selectedIndex >= 0 && currentExercise.clipAnimationPrefabs != null && selectedIndex < currentExercise.clipAnimationPrefabs.Length)
                    prefabToPlay = currentExercise.clipAnimationPrefabs[selectedIndex];
            }
        }

        if (prefabToPlay != null && FeedbackManager.Instance != null)
            yield return StartCoroutine(FeedbackManager.Instance.PlaySequenceWithSfx(prefabToPlay, playCorrectPrefab));
        else
            yield return new WaitForSeconds(0.5f);

        GameManager.Instance.NextExercise();
    }

    void DisableAllOptions()
    {
        if (uiRoot == null) return;
        var buttons = uiRoot.GetComponentsInChildren<UnityEngine.UI.Button>(true);
        foreach (var b in buttons) b.interactable = false;
    }
}
