using UnityEngine;
using System.Collections;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public LessonData[] lessons;
    public int currentLessonIndex;
    public int currentExerciseIndex;
    public GameObject dataPanel;
    public GameObject lessonPanel;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        // Optionally start the first lesson automatically
        //StartLesson(0);
    }

    public void StartLesson(int lessonIndex)
    {
        currentLessonIndex = lessonIndex;
        currentExerciseIndex = 0;
        if (LessonManager.Instance != null)
            LessonManager.Instance.LoadLesson(lessons[lessonIndex]);
    }

    public void NextExercise()
    {
        currentExerciseIndex++;
        var lesson = lessons[currentLessonIndex];
        if (currentExerciseIndex < lesson.exercises.Length)
            LessonManager.Instance.LoadExercise(lesson.exercises[currentExerciseIndex]);
        else
            StartCoroutine(EndLesson());
    }

    IEnumerator EndLesson()
    {
        // show results UI then return to menu or next lesson
        if (ResultsManager.Instance != null)
            yield return ResultsManager.Instance.ShowResults();
        else
            yield return null;
    }

    public void ShowDataPanel()
    {
        dataPanel.SetActive(true);
        lessonPanel.SetActive(false);
        SavedDataUI.Instance.LoadAndDisplayData();
    }

    public void ShowLessonPanel()
    {
        dataPanel.SetActive(false);
        lessonPanel.SetActive(true);
    }
}