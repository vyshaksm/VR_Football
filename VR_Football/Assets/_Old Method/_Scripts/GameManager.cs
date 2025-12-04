using UnityEngine;
using System.Collections;

public class keyBorardManager : MonoBehaviour
{
    public static keyBorardManager Instance { get; private set; }
    public LessonData[] lessons;
    public int currentLessonIndex;
    public int currentExerciseIndex;
    public GameObject dataPanel;
    public GameObject lessonPanel;
    public GameObject lessonsPanel;
    public GameObject mainmenuPanel;
    public GameObject loginPanel;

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

    public void OpenLessonPanel()
    {
        if (DataPersistence.Instance.ActivePlayer == null)
        {
            // 2. WARNING: Show message if null
            if (FeedbackUI.Instance != null)
                FeedbackUI.Instance.ShowWarning("Select a player to continue!");

            Debug.Log("Access Denied: No player selected.");
            return;
        }
        lessonsPanel.SetActive(true);
        mainmenuPanel.SetActive(false);
    }

    public void OpenMainMenuPanel()
    {
        lessonsPanel.SetActive(false);
        mainmenuPanel.SetActive(true);
    }

    public void OpenLoginPanel()
    {
        lessonsPanel.SetActive(false);
        mainmenuPanel.SetActive(false);
        loginPanel.SetActive(true);
    }
}