using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TMPro; // Needed for the name text

public class SavedDataUI : MonoBehaviour
{
    public static SavedDataUI Instance;

    [Header("Configuration")]
    [SerializeField] private GameObject lessonEntryPrefab;
    [SerializeField] private Transform contentParent;

    [Header("New UI")]
    [SerializeField] private TextMeshProUGUI currentPlayerNameText; // Drag your header text here

    private void Start()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        // Initial load
        LoadAndDisplayData();
    }

    private void OnEnable()
    {
        // Refresh every time the panel is opened
        LoadAndDisplayData();
    }

    public void LoadAndDisplayData()
    {
        // 1. Clear existing UI rows
        foreach (Transform child in contentParent) Destroy(child.gameObject);

        // 2. SAFETY: Check dependencies
        if (DataPersistence.Instance == null || GameManager.Instance == null) return;

        // 3. CHECK: Is a player logged in?
        if (DataPersistence.Instance.ActivePlayer == null)
        {
            if (currentPlayerNameText != null)
                currentPlayerNameText.text = "No Player Selected";
            return;
        }

        // 4. DISPLAY: Show the active player's name at the top
        if (currentPlayerNameText != null)
        {
            currentPlayerNameText.text = $"Player: {DataPersistence.Instance.ActivePlayer.playerName}";
        }

        // 5. GET DATA: Fetch attempts ONLY for this player
        var allAttempts = DataPersistence.Instance.GetActivePlayerAttempts();

        // 6. Loop through all defined lessons in GameManager
        foreach (var lessonData in GameManager.Instance.lessons)
        {
            string lessonName = lessonData.lessonName;
            int displayTotalScore = 0;
            List<string> detailsLines = new List<string>();

            // Filter attempts for this specific lesson
            var savedLessonAttempts = allAttempts.Where(a => a.lessonName == lessonName).ToList();

            // 7. Loop through exercises to calculate "Best" or "Nil"
            for (int i = 0; i < lessonData.exercises.Length; i++)
            {
                var exerciseObj = lessonData.exercises[i];
                string exerciseIdToCheck = exerciseObj.name;

                // Find best score for this exercise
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
                    // SHOW NIL if no data found
                    detailsLines.Add($"{exerciseIdToCheck}: Nil");
                }
            }

            string detailsBlock = string.Join("\n", detailsLines);

            // 8. Spawn the UI Entry
            GameObject newEntry = Instantiate(lessonEntryPrefab, contentParent);
            LessonStatsEntry entryScript = newEntry.GetComponent<LessonStatsEntry>();

            if (entryScript != null)
            {
                entryScript.Setup(lessonName, detailsBlock, displayTotalScore);
            }
        }
    }
}