// StartPanelManager.cs 
using UnityEngine;
using TMPro;

public class StartPanelManager : MonoBehaviour
{
    [Header("UI References")]
    public TMP_Text playerNameText; // Assign the UI text object here

    // Called by VRGameManager when opening the panel
    public void UpdatePlayerName(string playerName)
    {
        if (playerNameText != null)
        {
            playerNameText.text = $"Welcome, {playerName}!";
        }
    }

    // UI Button Callbacks (Hook these to your button's OnClick events)
    public void OpenLoginPanel()
    {
        VRGameManager.Instance.TransitionToPanel(VRGameManager.Instance.LoginPanel);
    }

    public void OpenScorePanel()
    {
        VRGameManager.Instance.TransitionToPanel(VRGameManager.Instance.ScorePanel);
    }

    public void OpenChapterPanel()
    {
        VRGameManager.Instance.TransitionToPanel(VRGameManager.Instance.ChapterPanel);
    }
}