// VRGameManager.cs
using UnityEngine;
using System.Collections.Generic;
using System.IO;

public class VRGameManager : MonoBehaviour
{
    // Singleton Access point
    public static VRGameManager Instance { get; private set; }

    [Header("Player Data")]
    public List<PlayerData> AllPlayers = new List<PlayerData>();
    public PlayerData CurrentPlayer { get; private set; }

    [Header("Panel References (Assign in Inspector)")]
    public GameObject LoginPanel;
    public GameObject StartPanel;
    public GameObject ChapterPanel;
    public GameObject ScorePanel;

    // VRUIPositioner references have been removed.

    private string _saveFilePath;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

            _saveFilePath = Path.Combine(Application.persistentDataPath, "playerData.json");
            LoadPlayers();

            TransitionToPanel(LoginPanel);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Handles the application state transition by activating the target panel.
    /// </summary>
    public void TransitionToPanel(GameObject targetPanel)
    {
        // 1. Deactivate all main panels
        LoginPanel.SetActive(false);
        StartPanel.SetActive(false);
        ChapterPanel.SetActive(false);
        ScorePanel.SetActive(false);

        // 2. Activate the target panel
        if (targetPanel != null)
        {
            // VRUIPositioner logic for parenting and positioning removed.
            targetPanel.SetActive(true);
        }

        // 3. Run specific setup logic
        if (targetPanel == LoginPanel)
        {
            PlayerListManager.Instance?.RefreshPlayerList();
        }
        else if (targetPanel == StartPanel)
        {
            if (CurrentPlayer != null)
            {
                StartPanel.GetComponent<StartPanelManager>()?.UpdatePlayerName(CurrentPlayer.Name);
            }
        }
        else if (targetPanel == ScorePanel)
        {
            if (CurrentPlayer != null)
            {
                ScorePanel.GetComponent<ScorePanelManager>()?.DisplayScores(CurrentPlayer);
            }
        }
    }

    // --- PLAYER MANAGEMENT & PERSISTENCE (UNCHANGED) ---

    public void SetCurrentPlayer(PlayerData player)
    {
        CurrentPlayer = player;
        TransitionToPanel(StartPanel);
    }

    public PlayerData GetPlayerByName(string name)
    {
        return AllPlayers.Find(p => p.Name == name);
    }

    public void AddNewPlayer(string name)
    {
        PlayerData newPlayer = new PlayerData(name);
        AllPlayers.Add(newPlayer);
        SavePlayers();
        SetCurrentPlayer(newPlayer);
    }

    public void DeletePlayer(string playerName)
    {
        PlayerData playerToDelete = GetPlayerByName(playerName);

        if (playerToDelete != null)
        {
            AllPlayers.Remove(playerToDelete);

            if (CurrentPlayer != null && CurrentPlayer.Name == playerName)
            {
                CurrentPlayer = null;
            }

            SavePlayers();
            FeedbackUI.Instance?.ShowWarning($"Player Deleted: {playerName}");
        }

        TransitionToPanel(LoginPanel);
    }

    [System.Serializable]
    private class PlayerDataWrapper
    {
        public List<PlayerData> players;
    }

    public void SavePlayers()
    {
        PlayerDataWrapper wrapper = new PlayerDataWrapper { players = AllPlayers };
        string json = JsonUtility.ToJson(wrapper, true);
        File.WriteAllText(_saveFilePath, json);
    }

    public void LoadPlayers()
    {
        if (File.Exists(_saveFilePath))
        {
            string json = File.ReadAllText(_saveFilePath);
            PlayerDataWrapper wrapper = JsonUtility.FromJson<PlayerDataWrapper>(json);
            AllPlayers = wrapper.players ?? new List<PlayerData>();
        }
        else
        {
            AllPlayers = new List<PlayerData>();
        }
    }

    public void RecordChapterScore(string chapterName, int score)
    {
        if (CurrentPlayer == null) return;

        CurrentPlayer.SetScore(chapterName, score);
        SavePlayers();
    }
}