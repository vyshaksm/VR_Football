// ScorePanelManager.cs
using UnityEngine;
using TMPro;

public class ScorePanelManager : MonoBehaviour
{
    [Header("UI References")]
    public Transform scoreEntryParent; // The Content GameObject of the ScrollView
    public GameObject scoreEntryPrefab; // Prefab with two TMP_Text components

    public void DisplayScores(PlayerData player)
    {
        // Clear previous entries
        foreach (Transform child in scoreEntryParent)
        {
            Destroy(child.gameObject);
        }

        if (player == null) return;

        // Create a display entry for each recorded score
        foreach (PlayerData.ScoreEntry entry in player.ChapterScores)
        {
            GameObject entryGO = Instantiate(scoreEntryPrefab, scoreEntryParent);

            // Get all text components (assuming first is name, second is score)
            TMP_Text[] texts = entryGO.GetComponentsInChildren<TMP_Text>();

            if (texts.Length >= 2)
            {
                texts[0].text = entry.ChapterName;
                texts[1].text = entry.Score.ToString();
            }
        }
    }

    // UI Button Callback
    public void CloseScorePanel()
    {
        VRGameManager.Instance.TransitionToPanel(VRGameManager.Instance.StartPanel);
    }
}