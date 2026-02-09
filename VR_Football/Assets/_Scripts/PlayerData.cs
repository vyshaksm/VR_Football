// PlayerData.cs
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class PlayerData
{
    // The player's name serves as the unique ID
    public string Name;

    // List of serializable ScoreEntry structs to store chapter name and score
    public List<ScoreEntry> ChapterScores = new List<ScoreEntry>();

    public List<string> CompletedTutorials = new List<string>();

    // Nested class to make the key-value pair serializable
    [System.Serializable]
    public class ScoreEntry
    {
        public string ChapterName;
        public int Score;
    }

    // Constructor
    public PlayerData(string name)
    {
        this.Name = name;
    }

    /// <summary>
    /// Retrieves the score for a specific chapter. Returns 0 if not found.
    /// </summary>
    public int GetScore(string chapterName)
    {
        ScoreEntry entry = ChapterScores.Find(e => e.ChapterName == chapterName);
        return entry != null ? entry.Score : 0;
    }

    /// <summary>
    /// Sets or updates the score for a specific chapter.
    /// </summary>
    public void SetScore(string chapterName, int score)
    {
        ScoreEntry entry = ChapterScores.Find(e => e.ChapterName == chapterName);
        if (entry != null)
        {
            entry.Score = score;
        }
        else
        {
            ChapterScores.Add(new ScoreEntry { ChapterName = chapterName, Score = score });
        }
    }

    public bool HasCompletedTutorial(string chapterName)
    {
        return CompletedTutorials.Contains(chapterName);
    }

    public void MarkTutorialComplete(string chapterName)
    {
        if (!CompletedTutorials.Contains(chapterName))
        {
            CompletedTutorials.Add(chapterName);
        }
    }
}