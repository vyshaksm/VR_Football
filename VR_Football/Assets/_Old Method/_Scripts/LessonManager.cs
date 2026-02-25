using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class LessonManager : MonoBehaviour
{
    public static LessonManager Instance { get; private set; }

    [Header("UI & Prefabs")]
    public Transform uiRoot;
    public GameObject videoOptionPrefab;
    public TimerUI timerUI;
    public AnswerResultPanel answerResultPanel;

    [Header("Panels")]
    public GameObject exercisePanel;
    public GameObject lessonsPanel;
    public GameObject mainmenuPanel;

    [Header("Context")]
    public string currentLessonName { get; private set; }
    public string currentChapterId { get; private set; }

    private ExerciseData currentExercise;
    private string currentRunId;
    private int currentRunScore; // Score just for this active session

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void LoadLesson(LessonData lesson)
    {
        if (lesson == null) return;

        currentLessonName = lesson.lessonName;
        int lessonIndex = keyBorardManager.Instance != null ? keyBorardManager.Instance.currentLessonIndex : 0;
        currentChapterId = $"L{lessonIndex + 1}";
        currentRunScore = 0;

        // Create a Run ID (for metadata)
        currentRunId = DataPersistence.Instance != null ?
            DataPersistence.Instance.StartLessonRun(currentLessonName, currentChapterId) :
            Guid.NewGuid().ToString();

        if (keyBorardManager.Instance != null) keyBorardManager.Instance.currentExerciseIndex = 0;

        if (lesson.exercises != null && lesson.exercises.Length > 0)
            LoadExercise(lesson.exercises[0]);
    }

    public void LoadExercise(ExerciseData exercise)
    {
        if (exercise == null) return;

        exercisePanel.SetActive(true);
        lessonsPanel.SetActive(false);
        currentExercise = exercise;

        // UI Setup
        if (UIController.Instance != null)
        {
            UIController.Instance.ShowQuestion(exercise.questionText);
            UIController.Instance.ShowLessonHeader(currentLessonName, currentChapterId);
            UIController.Instance.ClearOptions();
        }

        // Spawn Options (Randomized)
        int count = exercise.videoClips != null ? exercise.videoClips.Length : 0;
        int[] order = new int[count];
        for (int i = 0; i < count; i++) order[i] = i;
        for (int i = 0; i < count; i++)
        {
            int rnd = UnityEngine.Random.Range(i, count);
            (order[i], order[rnd]) = (order[rnd], order[i]);
        }

        for (int spawnIndex = 0; spawnIndex < count; spawnIndex++)
        {
            int clipIndex = order[spawnIndex];
            var go = Instantiate(videoOptionPrefab, uiRoot);
            var opt = go.GetComponent<VideoOptionUI>();
            if (opt != null)
                opt.Setup(clipIndex, exercise.videoClips[clipIndex], OnOptionSelected);
        }

        // Timer
        if (timerUI != null)
        {
            timerUI.StopTimer();
            timerUI.ResetTimer();
            timerUI.StartTimer(exercise.timeLimit, OnTimeUp);
        }

        //if (currentExercise.questionVoiceClip != null)
        //    AudioManager.Instance?.PlayVoice(currentExercise.questionVoiceClip);
    }

    public void OnOptionSelected(int selectedIndex) => HandleAnswer(selectedIndex);
    public void OnTimeUp() => HandleAnswer(-1);

    private void HandleAnswer(int selectedIndex)
    {
        if (timerUI != null) timerUI.StopTimer();
        DisableAllOptions();

        bool isTimeUp = selectedIndex == -1;
        bool correct = !isTimeUp && (currentExercise != null && selectedIndex == currentExercise.correctIndex);
        float timeRem = timerUI != null ? timerUI.TimeRemaining : 0f;

        // 1. Calculate Points
        int pointsGained = ScoreManager.Instance.ProcessAnswer(currentExercise, timeRem, correct, currentLessonName, currentChapterId, currentRunId);

        // 2. SAVE TO PERSISTENCE (Critical Step)
        if (DataPersistence.Instance != null)
        {
            // We use currentExercise.name as the unique ID. Matches SavedDataUI.
            DataPersistence.Instance.RecordAttempt(
                currentRunId,
                currentLessonName,
                currentChapterId,
                currentExercise.name,
                correct,
                pointsGained,
                timeRem
            );
        }

        // 3. Update local/display scores
        currentRunScore += pointsGained;
        int bestScoreForLesson = DataPersistence.Instance != null ?
            DataPersistence.Instance.GetLessonBestScore(currentLessonName) : currentRunScore;

        // 4. Prepare Transition
        var lesson = keyBorardManager.Instance.lessons[keyBorardManager.Instance.currentLessonIndex];
        bool isLastExercise = keyBorardManager.Instance.currentExerciseIndex >= lesson.exercises.Length - 1;

        Action onPlayAnim = () =>
        {
            if (currentExercise == null) return;
            int indexToPlay = correct ? currentExercise.correctIndex : (isTimeUp ? currentExercise.correctIndex : selectedIndex);
            GameObject prefabToPlay = null;
            if (currentExercise.clipAnimationPrefabs != null && indexToPlay >= 0 && indexToPlay < currentExercise.clipAnimationPrefabs.Length)
                prefabToPlay = currentExercise.clipAnimationPrefabs[indexToPlay];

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
                keyBorardManager.Instance.NextExercise();
            }
        };

        // 5. Show Results
        if (answerResultPanel != null)
            answerResultPanel.Show(correct, pointsGained, onPlayAnim, onNext, isLastExercise, currentRunScore, bestScoreForLesson);
        else
            StartCoroutine(FallbackPlayThenNext(correct, selectedIndex, isLastExercise));

        //if (isTimeUp) AudioManager.Instance?.PlayTimeUpVoice();
        //else if (correct) AudioManager.Instance?.PlayCorrectVoice();
        //else AudioManager.Instance?.PlayWrongVoice();
    }

    void DisableAllOptions()
    {
        if (uiRoot == null) return;
        var buttons = uiRoot.GetComponentsInChildren<Button>(true);
        foreach (var b in buttons) b.interactable = false;
    }

    IEnumerator FallbackPlayThenNext(bool correct, int selectedIndex, bool isLastExercise)
    {
        // (Simplified fallback logic)
        yield return new WaitForSeconds(1.0f);
        if (isLastExercise)
        {
            exercisePanel.SetActive(false);
            lessonsPanel.SetActive(true);
        }
        else
        {
            keyBorardManager.Instance.NextExercise();
        }
    }

    private void PlayAnswerAnimation(GameObject animationPrefab, bool correct) { /* Anim logic */ }
}