using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public class AttemptRecord
{
    public string runId;         // NEW: id for a single lesson run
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

    /// <summary>
    /// Call at the start of a lesson to get a new runId (returns GUID).
    /// </summary>
    public string StartLessonRun(string lessonName, string chapterId)
    {
        // we generate a new run id and optionally could write a "run start" entry (not necessary)
        return Guid.NewGuid().ToString();
    }

    /// <summary>
    /// Record an attempt and include runId so we can compute per-run totals later.
    /// </summary>
    public void RecordAttempt(string runId, string lessonName, string chapterId, string exerciseId, bool correct, int points, float timeRemaining)
    {
        if (record == null) record = new PlayerRecord { id = System.Guid.NewGuid().ToString(), totalScore = 0, attempts = new List<AttemptRecord>() };

        // update total score (global)
        record.totalScore += points;

        // record attempt entry
        var attempt = new AttemptRecord
        {
            runId = runId,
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

    // -------------------------
    // Query helpers
    // -------------------------

    /// <summary>
    /// Sum of points for the provided runId (this lesson attempt).
    /// </summary>
    public int GetTotalForRun(string runId)
    {
        if (record == null || record.attempts == null) return 0;
        return record.attempts.Where(a => a.runId == runId).Sum(a => a.points);
    }

    /// <summary>
    /// Best (max) run total for a lesson (group attempts by runId and take max sum).
    /// </summary>
    public int GetBestScoreForLesson(string lessonName, string chapterId)
    {
        if (record == null || record.attempts == null) return 0;

        var filtered = record.attempts.Where(a => a.lessonName == lessonName && a.chapterId == chapterId);
        if (!filtered.Any()) return 0;

        // group by runId and sum each group's points
        var best = filtered
            .GroupBy(a => a.runId)
            .Select(g => g.Sum(x => x.points))
            .DefaultIfEmpty(0)
            .Max();

        return best;
    }
}
