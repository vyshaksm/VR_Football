// VRGameManager.cs
using Oculus.Interaction.Samples;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.Video;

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
    public GameObject infoPanel;
    public GameObject tutorialPanel;

    [Header("Tutorial UI")]
    public GameObject TutorialPanel;
    public VideoPlayer tutorialVideoPlayer;

    private bool isLargeTutorial = false;

    [Header("Chapter Content Management")]
    [Tooltip("Parent GameObject holding ALL individual chapter content managers.")]
    public GameObject chapterContentParent;

    public TMP_Text playerNameText;

    public OVRPlayerController playerController;

    public GameObject topPart;

    // VRUIPositioner references have been removed.

    private string _saveFilePath;

    private GameObject _pendingChapterObject;
    private string _pendingChapterName;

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

    public void TutorialEnlarger()
    {
        isLargeTutorial = !isLargeTutorial;

        // Get the RectTransform component
        RectTransform rect = tutorialPanel.GetComponent<RectTransform>();

        if (isLargeTutorial)
        {
            // Enlarge: Size * 2, Y position to 0
            rect.localScale = Vector3.one * 2f;

            Vector2 pos = rect.anchoredPosition;
            pos.y = 0f;
            rect.anchoredPosition = pos;
        }
        else
        {
            // Shrink: Size back to 1 (divide current size by 2), Y position to 210
            rect.localScale = Vector3.one;

            Vector2 pos = rect.anchoredPosition;
            pos.y = -210f;
            rect.anchoredPosition = pos;
        }
    }

    public void ShowTutorialPanel(VideoClip clip, GameObject chapterObject, string chapterName)
    {
        TransitionToPanel(null); // Hide other menus
        TutorialPanel.SetActive(true);

        _pendingChapterObject = chapterObject;
        _pendingChapterName = chapterName;

        tutorialVideoPlayer.clip = clip;
        tutorialVideoPlayer.Play();
    }

    // Call this from the "START" button inside your Tutorial Panel
    public void StopTutorial()
    {
        if (_pendingChapterObject != null)
        {
            // Mark as seen and save
            CurrentPlayer.MarkTutorialComplete(_pendingChapterName);
            SavePlayers();

            tutorialVideoPlayer.Stop();
            TutorialPanel.SetActive(false);

            //LaunchChapterContent(_pendingChapterObject);
        }
    }

    public void UpdatePlayerName(string playerName)
    {
        if (playerNameText != null)
        {
            playerNameText.text = $"Welcome, {playerName}!";
        }
    }

    public void ShowInfoPanel()
    {
        bool isActive = infoPanel.activeSelf;
        infoPanel.SetActive(!isActive);
        topPart.SetActive(isActive);
    }

    public void ClearInputField()
    {
        PlayerListManager.Instance?.nameInputField.SetTextWithoutNotify("");
        KeyboardManager.Instance.HideKeyboard();
    }

    /// <summary>
    /// Handles the application state transition by activating the target panel.
    /// </summary>
    public void TransitionToPanel(GameObject targetPanel)
    {
        // 1. Deactivate all main panels
        //UIPositioner.Instance?.PlaceInFrontOfPlayer();

        LoginPanel.SetActive(false);
        StartPanel.SetActive(false);
        ChapterPanel.SetActive(false);
        ScorePanel.SetActive(false);

        if (targetPanel != null)
        {
            targetPanel.SetActive(true);

            // 3. Position ONLY AFTER activation so the UI has its bounds
            // Use a small delay or ensure this happens after Recenter
            UIPositioner.Instance?.PlaceInFrontOfPlayer();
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
               UpdatePlayerName(CurrentPlayer.Name);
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

    // VRGameManager.cs (Add this method)

    public void RecordChapterScore(string chapterName, int newSessionScore)
    {
        if (CurrentPlayer == null)
        {
            Debug.LogError("Cannot record score: No current player selected.");
            return;
        }

        // 1. Get the current best score for this chapter.
        int existingBestScore = CurrentPlayer.GetScore(chapterName);

        // 2. Compare and update only if the new score is strictly higher.
        if (newSessionScore > existingBestScore)
        {
            CurrentPlayer.SetScore(chapterName, newSessionScore);
            SavePlayers();
            Debug.Log($"NEW HIGH SCORE recorded for {CurrentPlayer.Name} in {chapterName}: {newSessionScore}");
        }
        else
        {
            Debug.Log($"Score {newSessionScore} is not a new record (Best: {existingBestScore}). Data unchanged.");
        }
    }

    public void LaunchChapterContent(GameObject chapterManagerObject)
    {
        // 1. Hide all main UI panels (ChapterPanel, StartPanel, etc.)
        TransitionToPanel(null); // Passing null hides all panels

        // 2. Deactivate all potential chapter content managers first
        DeactivateAllChapterContent();

        //playerController.enabled=false;

        // 3. Activate the specific chapter's content
        if (chapterManagerObject != null)
        {
            chapterManagerObject.SetActive(true);

            // 4. Initialize the chapter flow by finding the MonoBehaviour that has a Reset/Start method.
            InitializeChapterScript(chapterManagerObject);
        }
    }

    /// <summary>
    /// Helper function to deactivate all chapter content siblings.
    /// </summary>
    public void DeactivateAllChapterContent()
    {
        if (chapterContentParent != null)
        {
            foreach (Transform child in chapterContentParent.transform)
            {
                child.gameObject.SetActive(false);
            }
        }
    }

    // Inside VRGameManager.cs
    private void InitializeChapterScript(GameObject contentObject)
    {
        if (contentObject.GetComponent<DefenceChapter1>() is DefenceChapter1 chap1)
        {
            chap1.ResetChapter();
            // chap1.StartChapter(); // REMOVE THIS LINE
        }
        else if (contentObject.GetComponent<DefenceChapter2Left>() is DefenceChapter2Left chap2)
        {
            chap2.ResetChapter();
            // chap2.StartChapter(); // REMOVE THIS LINE
        }
        else if (contentObject.GetComponent<DefenceChapter2Right>() is DefenceChapter2Right chap3)
        {
            chap3.ResetChapter();
            // chap3.StartChapter(); // REMOVE THIS LINE
        }
        else if (contentObject.GetComponent<DefenceChapter3Left>() is DefenceChapter3Left chap4)
        {
            chap4.ResetChapter();
            // chap4.StartChapter(); // REMOVE THIS LINE
        }
        else if (contentObject.GetComponent<DefenceChapter3Right>() is DefenceChapter3Right chap5)
        {
            chap5.ResetChapter();
            // chap5.StartChapter(); // REMOVE THIS LINE
        }
        else if (contentObject.GetComponent<PassingChapter1>() is PassingChapter1 passChap)
        {
            passChap.ResetChapter();
            // passChap.StartChapter(); // REMOVE THIS LINE
        }
        else if (contentObject.GetComponent<PassingChapter2>() is PassingChapter2 passChap2)
        {
            passChap2.ResetChapter();
            // passChap2.StartChapter(); // REMOVE THIS LINE
        }
        else
        {
            Debug.LogError($"Could not find a recognized Chapter Manager script on {contentObject.name}.");
        }
    }
}