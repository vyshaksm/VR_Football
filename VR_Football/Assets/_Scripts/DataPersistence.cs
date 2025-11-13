using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class AttemptRecord
{
    public string lessonName;
    public string chapterId;
    public string exerciseId;
    public bool correct;
    public int points;
    public float timeRemaining;
    public string timestamp;
}

[Serializable]
public class PlayerRecord
{
    public string id;
    public int totalScore;
    public List<AttemptRecord> attempts;
    // Add fields like lessonsCompleted, achievements, etc.
}

public class DataPersistence : MonoBehaviour
{
    public static DataPersistence Instance { get; private set; }
    private string filePath;
    private PlayerRecord record;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
        DontDestroyOnLoad(gameObject);
        filePath = Path.Combine(Application.persistentDataPath, "playerdata.json");
        Load();
    }

    // UPDATED signature: include lessonName and chapterId
    public void RecordAttempt(string lessonName, string chapterId, string exerciseId, bool correct, int points, float timeRemaining)
    {
        if (record == null) record = new PlayerRecord { id = System.Guid.NewGuid().ToString(), totalScore = 0, attempts = new List<AttemptRecord>() };

        // update total score
        record.totalScore += points;

        // record attempt entry
        var attempt = new AttemptRecord
        {
            lessonName = lessonName,
            chapterId = chapterId,
            exerciseId = exerciseId,
            correct = correct,
            points = points,
            timeRemaining = timeRemaining,
            timestamp = DateTime.UtcNow.ToString("o") // ISO 8601 UTC
        };

        record.attempts.Add(attempt);
        Save();
    }

    public void Save()
    {
        try
        {
            var json = JsonUtility.ToJson(record, true);
            File.WriteAllText(filePath, json);
        }
        catch (Exception e) { Debug.LogError("Save failed: " + e.Message); }
    }

    public void Load()
    {
        if (File.Exists(filePath))
        {
            var json = File.ReadAllText(filePath);
            try
            {
                record = JsonUtility.FromJson<PlayerRecord>(json);
                if (record.attempts == null) record.attempts = new List<AttemptRecord>();
            }
            catch (Exception)
            {
                // if parse fails, reinitialize to avoid null refs
                record = new PlayerRecord { id = System.Guid.NewGuid().ToString(), totalScore = 0, attempts = new List<AttemptRecord>() };
            }
        }
        else record = new PlayerRecord { id = System.Guid.NewGuid().ToString(), totalScore = 0, attempts = new List<AttemptRecord>() };
    }
}
