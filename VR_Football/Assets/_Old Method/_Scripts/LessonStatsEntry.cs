using UnityEngine;
using TMPro;

public class LessonStatsEntry : MonoBehaviour
{
    [Header("UI References")]
    public TextMeshProUGUI lessonNameText;
    public TextMeshProUGUI exerciseDetailsText; // Ensure this has enough height or ContentSizeFitter
    public TextMeshProUGUI totalScoreText;

    public void Setup(string name, string exerciseData, int totalScore)
    {
        lessonNameText.text = name;
        exerciseDetailsText.text = exerciseData;
        totalScoreText.text = $"Total: {totalScore}";
    }
}