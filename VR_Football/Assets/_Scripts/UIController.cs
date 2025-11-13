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
}
