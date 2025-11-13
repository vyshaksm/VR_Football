using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;

public class UIController : MonoBehaviour
{
    public static UIController Instance { get; private set; }

    [Header("UI References")]
    public TextMeshProUGUI questionText;
    public TextMeshProUGUI lessonHeaderText; // Displays current Lesson Name + Chapter ID
    public Transform optionsRoot; // Where option prefabs (video buttons) are spawned
    public GameObject scorePopupPrefab; // Popup showing score gained
    public GameObject wrongPopupPrefab; // Popup for wrong answer
    public CanvasGroup uiCanvasGroup; // For UI fade animations

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    // Shows the question/exercise text
    public void ShowQuestion(string text)
    {
        if (questionText != null)
            questionText.text = text;
    }

    // Shows current lesson and chapter info on top of UI
    public void ShowLessonHeader(string lessonName, string chapterId)
    {
        if (lessonHeaderText != null)
        {
            if (!string.IsNullOrEmpty(chapterId))
                lessonHeaderText.text = $"{chapterId} — {lessonName}";
            else
                lessonHeaderText.text = lessonName;
        }
    }

    // Clears existing options before loading new exercise
    public void ClearOptions()
    {
        if (optionsRoot == null) return;
        for (int i = optionsRoot.childCount - 1; i >= 0; i--)
        {
            Destroy(optionsRoot.GetChild(i).gameObject);
        }
    }

    // Shows popup with gained score
    public void ShowScoreGain(int amount)
    {
        if (scorePopupPrefab != null && optionsRoot != null)
        {
            var go = Instantiate(scorePopupPrefab, optionsRoot.parent);
            var txt = go.GetComponentInChildren<TextMeshProUGUI>();
            if (txt != null)
                txt.text = "+" + amount.ToString();
            Destroy(go, 1.5f);
        }
        else
        {
            Debug.Log("Score gained: " + amount);
        }
    }

    // Shows feedback popup when the answer is wrong
    public void ShowWrong()
    {
        if (wrongPopupPrefab != null && optionsRoot != null)
        {
            var go = Instantiate(wrongPopupPrefab, optionsRoot.parent);
            Destroy(go, 1.5f);
        }
        else
        {
            Debug.Log("Wrong answer");
        }
    }

    // Smoothly fades in/out UI group
    public IEnumerator FadeUI(float from, float to, float duration)
    {
        if (uiCanvasGroup == null) yield break;

        float t = 0f;
        uiCanvasGroup.alpha = from;

        while (t < duration)
        {
            t += Time.deltaTime;
            uiCanvasGroup.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }

        uiCanvasGroup.alpha = to;
    }
}
