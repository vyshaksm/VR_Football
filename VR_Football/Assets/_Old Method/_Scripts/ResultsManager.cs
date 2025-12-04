using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;

public class ResultsManager : MonoBehaviour
{
    public static ResultsManager Instance { get; private set; }

    [Header("UI References")]
    public CanvasGroup resultsPanel;           // main results canvas
    public TextMeshProUGUI lessonTitleText;
    public TextMeshProUGUI totalScoreText;
    public TextMeshProUGUI feedbackText;
    public Button nextLessonButton;
    public Button retryLessonButton;
    public Button mainMenuButton;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        if (resultsPanel != null)
            resultsPanel.alpha = 0f;

        if (nextLessonButton != null)
            nextLessonButton.onClick.AddListener(OnNextLesson);
        if (retryLessonButton != null)
            retryLessonButton.onClick.AddListener(OnRetryLesson);
        if (mainMenuButton != null)
            mainMenuButton.onClick.AddListener(OnMainMenu);
    }

    /// <summary>
    /// Called by GameManager after all exercises in a lesson are complete.
    /// </summary>
    public IEnumerator ShowResults()
    {
        yield return new WaitForSeconds(0.5f);

        if (resultsPanel != null)
            resultsPanel.alpha = 1f;

        int total = ScoreManager.Instance != null ? ScoreManager.Instance.totalScore : 0;
        if (lessonTitleText != null)
            lessonTitleText.text = keyBorardManager.Instance.lessons[keyBorardManager.Instance.currentLessonIndex].lessonName;

        if (totalScoreText != null)
            totalScoreText.text = "Total Score: " + total;

        // Simple feedback based on score
        if (feedbackText != null)
        {
            if (total >= 300)
                feedbackText.text = "Excellent work!";
            else if (total >= 150)
                feedbackText.text = "Good job! Keep improving!";
            else
                feedbackText.text = "Keep practicing!";
        }

        // Smooth fade-in
        yield return StartCoroutine(FadeCanvas(resultsPanel, 0f, 1f, 1f));
    }

    private IEnumerator FadeCanvas(CanvasGroup group, float from, float to, float duration)
    {
        if (group == null) yield break;
        float t = 0f;
        group.alpha = from;
        while (t < duration)
        {
            t += Time.deltaTime;
            group.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        group.alpha = to;
    }

    private void OnNextLesson()
    {
        int next = keyBorardManager.Instance.currentLessonIndex + 1;
        if (next < keyBorardManager.Instance.lessons.Length)
        {
            if (resultsPanel != null) resultsPanel.alpha = 0f;
            keyBorardManager.Instance.StartLesson(next);
        }
        else
        {
            if (feedbackText != null)
                feedbackText.text = "?? You completed all lessons!";
        }
    }

    private void OnRetryLesson()
    {
        if (resultsPanel != null) resultsPanel.alpha = 0f;
        int current = keyBorardManager.Instance.currentLessonIndex;
        keyBorardManager.Instance.StartLesson(current);
    }

    private void OnMainMenu()
    {
        // Load main menu scene
        UnityEngine.SceneManagement.SceneManager.LoadScene("Main");
    }
}
