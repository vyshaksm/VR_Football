using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TMPro;

public class SavedDataUI : MonoBehaviour
{
    public static SavedDataUI Instance;

    [Header("Configuration")]
    [SerializeField] private GameObject lessonEntryPrefab;
    [SerializeField] private Transform contentParent;
    [SerializeField] private TextMeshProUGUI currentPlayerNameText;

    private void Start()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
        LoadAndDisplayData();
    }

    private void OnEnable() => LoadAndDisplayData();

    public void LoadAndDisplayData()
    {
        foreach (Transform child in contentParent) Destroy(child.gameObject);

        if (DataPersistence.Instance == null) return;

        if (DataPersistence.Instance.ActivePlayer == null)
        {
            if (currentPlayerNameText != null) currentPlayerNameText.text = "No Player Selected";
            return;
        }

        if (currentPlayerNameText != null)
            currentPlayerNameText.text = $"Player: {DataPersistence.Instance.ActivePlayer.playerName}";

        var allAttempts = DataPersistence.Instance.GetActivePlayerAttempts();
        if (keyBorardManager.Instance == null || keyBorardManager.Instance.lessons == null) return;

        foreach (var lessonData in keyBorardManager.Instance.lessons)
        {
            string lessonName = lessonData.lessonName;
            int displayTotalScore = 0;
            List<string> detailsLines = new List<string>();

            var savedLessonAttempts = allAttempts.Where(a => a.lessonName == lessonName).ToList();

            for (int i = 0; i < lessonData.exercises.Length; i++)
            {
                var exerciseObj = lessonData.exercises[i];
                string exerciseIdToCheck = exerciseObj.name;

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

            GameObject newEntry = Instantiate(lessonEntryPrefab, contentParent);
            LessonStatsEntry entryScript = newEntry.GetComponent<LessonStatsEntry>();
            if (entryScript != null)
            {
                entryScript.Setup(lessonName, string.Join("\n", detailsLines), displayTotalScore);
            }
        }
    }
}