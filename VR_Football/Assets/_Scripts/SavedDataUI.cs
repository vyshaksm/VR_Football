using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class SavedDataUI : MonoBehaviour
{
    public static SavedDataUI Instance;

    [Header("Configuration")]
    [SerializeField] private GameObject lessonEntryPrefab;
    [SerializeField] private Transform contentParent;

    private void Start()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
        LoadAndDisplayData();
    }

    // Call this via OnEnable or manually when opening the panel
    public void LoadAndDisplayData()
    {
        // 1. Clear existing UI
        foreach (Transform child in contentParent) Destroy(child.gameObject);

        // 2. Get saved data
        var allAttempts = DataPersistence.Instance.GetAllAttempts();

        // 3. Loop through Game Manager Lessons (To find ALL exercises, played or not)
        if (GameManager.Instance == null || GameManager.Instance.lessons == null) return;

        foreach (var lessonData in GameManager.Instance.lessons)
        {
            string lessonName = lessonData.lessonName;
            int displayTotalScore = 0;
            List<string> detailsLines = new List<string>();

            // Get saved data just for this lesson
            var savedLessonAttempts = allAttempts.Where(a => a.lessonName == lessonName).ToList();

            // 4. Loop through exercises in this lesson
            for (int i = 0; i < lessonData.exercises.Length; i++)
            {
                var exerciseObj = lessonData.exercises[i];

                // CRITICAL: This must match how you saved it in LessonManager (currentExercise.name)
                string exerciseIdToCheck = exerciseObj.name;

                // Find best score for this specific exercise
                var bestAttempt = savedLessonAttempts
                    .Where(a => a.exerciseId == exerciseIdToCheck)
                    .OrderByDescending(a => a.points)
                    .FirstOrDefault();

                if (bestAttempt != null)
                {
                    detailsLines.Add($"{exerciseIdToCheck}: {bestAttempt.points}");
                    displayTotalScore += bestAttempt.points;
                }
                else
                {
                    detailsLines.Add($"{exerciseIdToCheck}: Nil");
                }
            }

            string detailsBlock = string.Join("\n", detailsLines);

            // 5. Spawn UI Entry
            GameObject newEntry = Instantiate(lessonEntryPrefab, contentParent);
            LessonStatsEntry entryScript = newEntry.GetComponent<LessonStatsEntry>();

            if (entryScript != null)
            {
                entryScript.Setup(lessonName, detailsBlock, displayTotalScore);
            }
        }
    }
}