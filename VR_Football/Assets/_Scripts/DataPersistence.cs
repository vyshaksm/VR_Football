using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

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

[Serializable]
public class PlayerRecord
{
    public string id;
    public int totalScore;
    public List<AttemptRecord> attempts;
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

    /// <summary>
    /// The Core Logic: Saves score ONLY if it is higher than previous best.
    /// </summary>
    public void RecordAttempt(string runId, string lessonName, string chapterId, string exerciseId, bool correct, int points, float timeRemaining)
    {
        if (record == null) InitializeRecord();

        // 1. Find if we already played this exercise
        AttemptRecord existingAttempt = record.attempts.Find(a =>
            a.lessonName == lessonName &&
            a.exerciseId == exerciseId
        );

        if (existingAttempt != null)
        {
            // 2. If new score is worse or equal, DO NOT SAVE.
            if (existingAttempt.points >= points)
            {
                Debug.Log($"[DataPersistence] New score ({points}) <= Best ({existingAttempt.points}). Ignoring.");
                return;
            }

            // 3. If new score is BETTER, update the record.
            Debug.Log($"[DataPersistence] New High Score for {exerciseId}! Updating from {existingAttempt.points} to {points}.");

            // Adjust global total
            record.totalScore = record.totalScore - existingAttempt.points + points;

            // Update the existing entry
            existingAttempt.points = points;
            existingAttempt.correct = correct;
            existingAttempt.timeRemaining = timeRemaining;
            existingAttempt.runId = runId;
            existingAttempt.timestamp = DateTime.UtcNow.ToString("o");
        }
        else
        {
            // 4. First time playing this exercise
            Debug.Log($"[DataPersistence] First time saving {exerciseId}. Score: {points}");
            record.totalScore += points;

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
            record.attempts.Add(newAttempt);
        }

        Save();
    }

    public string StartLessonRun(string lessonName, string chapterId)
    {
        return Guid.NewGuid().ToString();
    }

    // Helper for UI to get all records
    public List<AttemptRecord> GetAllAttempts()
    {
        if (record == null || record.attempts == null) return new List<AttemptRecord>();
        return record.attempts;
    }

    // Helper to get total best score for a specific lesson
    public int GetLessonBestScore(string lessonName)
    {
        if (record == null || record.attempts == null) return 0;
        return record.attempts.Where(a => a.lessonName == lessonName).Sum(a => a.points);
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
            try
            {
                var json = File.ReadAllText(filePath);
                record = JsonUtility.FromJson<PlayerRecord>(json);
                if (record.attempts == null) record.attempts = new List<AttemptRecord>();
            }
            catch { InitializeRecord(); }
        }
        else InitializeRecord();
    }

    private void InitializeRecord()
    {
        record = new PlayerRecord { id = Guid.NewGuid().ToString(), totalScore = 0, attempts = new List<AttemptRecord>() };
    }
}