using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Manages the UI panel that displays a list of available lessons.
/// It dynamically creates buttons for each lesson found in the GameManager.
/// </summary>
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

    /// <summary>
    /// Populates the buttonsParent with lesson buttons based on data from the GameManager.
    /// </summary>
    public void PopulateLessons()
    {
        if (lessonButtonPrefab == null || buttonsParent == null)
        {
            Debug.LogError("[LessonsPanelManager] Missing prefab or buttonsParent!");
            return;
        }

        if (keyBorardManager.Instance == null || keyBorardManager.Instance.lessons == null)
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

        var lessons = keyBorardManager.Instance.lessons;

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

    /// <summary>
    /// Called when a lesson button is clicked.
    /// </summary>
    private void OnLessonClicked(int lessonIndex)
    {
        // Start the lesson via the GameManager
        keyBorardManager.Instance.StartLesson(lessonIndex);
    }
}