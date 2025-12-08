// ScorePanelManager.cs
using UnityEngine;
using TMPro;
using System.Collections.Generic; // Essential for Dictionary and List operations

public class ScorePanelManager : MonoBehaviour
{
    [Header("UI References")]
    public TextMeshProUGUI playerNameDisplay;
    public Transform scoreEntryParent; // The Content GameObject of the ScrollView
    public GameObject scoreEntryPrefab;

    // ? MASTER LIST: Declared locally. Assign this array in the Inspector.
    [Header("Chapter Data Configuration")]
    public string[] AllGameChapterNames;


    /// <summary>
    /// Displays the current player's name and scores for all chapters.
    /// </summary>
    public void DisplayScores(PlayerData player)
    {
        string[] allChapterNames = AllGameChapterNames;

        // Handle case where the local chapter list is empty/missing
        if (allChapterNames == null || allChapterNames.Length == 0)
        {
            Debug.LogError("The AllGameChapterNames list in ScorePanelManager is not populated. Cannot display scores.");
            return;
        }

        // 1. Clear previous entries (Ensures panel refreshes every time it opens)
        foreach (Transform child in scoreEntryParent)
        {
            Destroy(child.gameObject);
        }

        // 2. Handle null player data
        if (player == null)
        {
            if (playerNameDisplay != null)
            {
                playerNameDisplay.text = "No Player Selected";
            }
            // Proceed to show 0s for all chapters even with null player data
        }
        else
        {
            // 3. Display the current player's name
            if (playerNameDisplay != null)
            {
                playerNameDisplay.text = $"Scores for: {player.Name}";
            }
        }


        // 4. Create a quick lookup Dictionary for recorded scores
        Dictionary<string, int> recordedScores = new Dictionary<string, int>();
        if (player != null)
        {
            foreach (PlayerData.ScoreEntry entry in player.ChapterScores)
            {
                recordedScores[entry.ChapterName] = entry.Score;
            }
        }

        // 5. Iterate through the MASTER LIST OF ALL CHAPTERS to generate entries
        foreach (string chapterName in allChapterNames)
        {
            GameObject entryGO = Instantiate(scoreEntryPrefab, scoreEntryParent);

            // Retrieve TextMeshProUGUI components
            TextMeshProUGUI[] texts = entryGO.GetComponentsInChildren<TextMeshProUGUI>();

            int score = 0;

            // Check if the current player has a score recorded for this specific chapter
            if (recordedScores.ContainsKey(chapterName))
            {
                score = recordedScores[chapterName];
            }

            if (texts.Length >= 2)
            {
                // [0] Chapter Name
                texts[0].text = chapterName;

                // [1] Score (Always shows 0 if not played/no score found)
                texts[1].text = "Total : "+score.ToString();
            }
        }
    }

    // UI Button Callback
    public void CloseScorePanel()
    {
        if (VRGameManager.Instance != null)
        {
            VRGameManager.Instance.TransitionToPanel(VRGameManager.Instance.StartPanel);
        }
        else
        {
            Debug.LogError("VRGameManager instance not found during panel close attempt.");
        }
    }
}