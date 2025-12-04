// DecisionButtonData.cs
using UnityEngine;
using UnityEngine.UI;
using System; // Added for clarity, though not strictly required for this fix

public class DecisionButtonData : MonoBehaviour
{
    // Static data assigned in the Inspector
    [Header("Decision Data")]
    public bool isCorrect = false;
    public string animationTrigger = ""; // Specific trigger for wrong answers

    // Dynamic component reference
    private Image buttonImage;
    private FootballChapter1Manager manager;

    void Awake()
    {
        // Get components only once
        buttonImage = GetComponent<Image>();

        // ? FIX: Using the modern, recommended method to find the manager
        manager = FindAnyObjectByType<FootballChapter1Manager>();

        if (manager == null)
        {
            // You should attach the FootballChapter1Manager script to a manager GameObject 
            // and ensure it is active in the hierarchy.
            Debug.LogError("DecisionButtonData cannot find FootballChapter1Manager! Please ensure it is active in the scene.");
        }
    }

    /// <summary>
    /// Public wrapper method called by the simple Button.OnClick() event.
    /// This method takes NO ARGUMENTS.
    /// </summary>
    public void OnClickExecuteDecision1()
    {
        if (manager != null)
        {
            // Call the complex method, passing the required data retrieved from this script.
            manager.HandleDecision1(isCorrect, buttonImage, animationTrigger);
        }
    }

    public void OnClickExecuteDecision2()
    {
        if (manager != null)
        {
            // Call the complex method, passing the required data retrieved from this script.
            manager.HandleDecision2(isCorrect, buttonImage, animationTrigger);
        }
    }
}