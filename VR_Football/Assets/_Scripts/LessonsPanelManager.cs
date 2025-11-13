using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LessonsPanelManager : MonoBehaviour
{
    [Header("UI Setup")]
    public GameObject lessonButtonPrefab;   // prefab with Button + TMP Text
    public Transform buttonsParent;         // parent layout (VerticalLayoutGroup or Grid)
    public bool clearExistingButtons = true;

    void Start()
    {
        PopulateLessons();
    }

    public void PopulateLessons()
    {
        if (lessonButtonPrefab == null || buttonsParent == null)
        {
            Debug.LogError("[LessonsPanelManager] Missing prefab or buttonsParent!");
            return;
        }

        if (GameManager.Instance == null || GameManager.Instance.lessons == null)
        {
            Debug.LogError("[LessonsPanelManager] GameManager has no lessons!");
            return;
        }

        // Clear old buttons if needed
        if (clearExistingButtons)
        {
            for (int i = buttonsParent.childCount - 1; i >= 0; i--)
                Destroy(buttonsParent.GetChild(i).gameObject);
        }

        var lessons = GameManager.Instance.lessons;

        for (int i = 0; i < lessons.Length; i++)
        {
            var lessonData = lessons[i];

            // create button
            GameObject btnObj = Instantiate(lessonButtonPrefab, buttonsParent);
            btnObj.name = $"LessonButton_{i}_{lessonData.lessonName}";

            // find TMP label
            TextMeshProUGUI label = btnObj.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null)
            {
                label.text = lessonData.lessonName;
            }
            else
            {
                Debug.LogWarning("[LessonsPanelManager] No TextMeshProUGUI found in button prefab!");
            }

            // wire button click
            int lessonIndex = i;
            Button btn = btnObj.GetComponent<Button>();
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => OnLessonClicked(lessonIndex));
        }
    }

    private void OnLessonClicked(int lessonIndex)
    {
        Debug.Log($"[LessonsPanelManager] Selected lesson index: {lessonIndex}");

        // Start the lesson
        GameManager.Instance.StartLesson(lessonIndex);

        // (Optional) load lesson scene
        // SceneManager.LoadScene("LessonScene");
    }
}
