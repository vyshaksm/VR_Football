using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 1. New Wrapper for the entire save file
[Serializable]
public class GameData
{
    public List<PlayerProfile> profiles = new List<PlayerProfile>();
}

// 2. Renamed PlayerRecord to PlayerProfile for clarity
[Serializable]
public class PlayerProfile
{
    public string id;
    public string playerName; // Human readable name
    public int totalScore;
    public List<AttemptRecord> attempts = new List<AttemptRecord>();
}

[Serializable]
public class AttemptRecord
{
    public string runId;
    public string lessonName;
    public string chapterId;
    public string exerciseId;
    public bool correct;
    public int points;
    public float timeRemaining;
    public string timestamp;
}

public class DataPersistence : MonoBehaviour
{
    public static DataPersistence Instance { get; private set; }

    private string filePath;
    private GameData gameData; // Holds ALL players

    // The currently logged-in student
    public PlayerProfile ActivePlayer { get; private set; }

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        DontDestroyOnLoad(gameObject);
        filePath = Path.Combine(Application.persistentDataPath, "vr_training_data.json");
        Load();
    }

    // --- PLAYER MANAGEMENT ---

    public void CreatePlayer(string name)
    {
        // Check for duplicates (optional)
        if (gameData.profiles.Any(p => p.playerName == name))
        {
            Debug.LogWarning($"Player {name} already exists.");
            return;
        }

        PlayerProfile newProfile = new PlayerProfile
        {
            id = Guid.NewGuid().ToString(),
            playerName = name,
            totalScore = 0,
            attempts = new List<AttemptRecord>()
        };

        gameData.profiles.Add(newProfile);
        Save();

        // Auto-select the new player?
        ActivePlayer = newProfile;
    }

    public void SelectPlayer(string playerId)
    {
        ActivePlayer = gameData.profiles.Find(p => p.id == playerId);
        if (ActivePlayer != null)
        {
            Debug.Log($"Selected Player: {ActivePlayer.playerName}");
        }
    }

    public List<PlayerProfile> GetAllProfiles()
    {
        return gameData.profiles;
    }

    // --- SCORING LOGIC ---

    public void RecordAttempt(string runId, string lessonName, string chapterId, string exerciseId, bool correct, int points, float timeRemaining)
    {
        if (ActivePlayer == null)
        {
            Debug.LogError("[DataPersistence] No Active Player selected! Cannot save score.");
            return;
        }

        // 1. Find if active player already played this
        AttemptRecord existingAttempt = ActivePlayer.attempts.Find(a =>
            a.lessonName == lessonName &&
            a.exerciseId == exerciseId
        );

        if (existingAttempt != null)
        {
            // 2. High Score Logic: Only update if better
            if (existingAttempt.points >= points)
            {
                Debug.Log($"[DataPersistence] {ActivePlayer.playerName}: New score ({points}) <= Best ({existingAttempt.points}).");
                return;
            }

            // 3. Update existing
            ActivePlayer.totalScore = ActivePlayer.totalScore - existingAttempt.points + points;

            existingAttempt.points = points;
            existingAttempt.correct = correct;
            existingAttempt.timeRemaining = timeRemaining;
            existingAttempt.runId = runId;
            existingAttempt.timestamp = DateTime.UtcNow.ToString("o");
        }
        else
        {
            // 4. First time attempt
            ActivePlayer.totalScore += points;

            var newAttempt = new AttemptRecord
            {
                runId = runId,
                lessonName = lessonName,
                chapterId = chapterId,
                exerciseId = exerciseId,
                correct = correct,
                points = points,
                timeRemaining = timeRemaining,
                timestamp = DateTime.UtcNow.ToString("o")
            };
            ActivePlayer.attempts.Add(newAttempt);
        }

        Save();
    }

    // --- HELPERS ---

    public string StartLessonRun(string lessonName, string chapterId)
    {
        return Guid.NewGuid().ToString();
    }

    public List<AttemptRecord> GetActivePlayerAttempts()
    {
        if (ActivePlayer == null) return new List<AttemptRecord>();
        return ActivePlayer.attempts;
    }

    public int GetLessonBestScore(string lessonName)
    {
        if (ActivePlayer == null) return 0;
        return ActivePlayer.attempts.Where(a => a.lessonName == lessonName).Sum(a => a.points);
    }

    // --- FILE I/O ---

    public void Save()
    {
        try
        {
            var json = JsonUtility.ToJson(gameData, true);
            File.WriteAllText(filePath, json);
        }
        catch (Exception e) { Debug.LogError("Save failed: " + e.Message); }
    }

    public void Load()
    {
        gameData = new GameData(); // Default empty
        if (File.Exists(filePath))
        {
            try
            {
                var json = File.ReadAllText(filePath);
                gameData = JsonUtility.FromJson<GameData>(json);
                if (gameData.profiles == null) gameData.profiles = new List<PlayerProfile>();
            }
            catch
            {
                Debug.LogWarning("File corrupted, creating new.");
            }
        }
    }

    public void DeletePlayer(string playerId)
    {
        // 1. Find the profile
        PlayerProfile profileToRemove = gameData.profiles.Find(p => p.id == playerId);

        if (profileToRemove != null)
        {
            // 2. Remove from list
            gameData.profiles.Remove(profileToRemove);

            // 3. Safety: If we deleted the active player, clear the selection
            if (ActivePlayer != null && ActivePlayer.id == playerId)
            {
                ActivePlayer = null;
            }

            // 4. Save changes to disk
            Save();
            Debug.Log($"Deleted player: {profileToRemove.playerName}");
        }
    }
}