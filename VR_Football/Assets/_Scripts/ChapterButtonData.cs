// ChapterButtonData.cs
using TMPro;
using UnityEngine;
using UnityEngine.Video;

public class ChapterButtonData : MonoBehaviour
{
    [Header("Chapter Data")]
    // Display name (for the UI Text component)
    public string chapterName = "Chapter N: New Drill";

    // ? ASSIGN THIS: The unique GameObject containing the chapter's specific manager script (e.g., FootballChapter1Manager)
    public GameObject[] chapterContentManagerObject;

    public VideoClip chapterTutorialVideo;

    [Header("UI Display")]
    public TMP_Text chapterNameText; // Drag the Text component here

    void Start()
    {
        // Update the UI text automatically
        if (chapterNameText != null)
        {
            chapterNameText.text = chapterName;
        }
    }

    /// <summary>
    /// This method is called directly by the Unity Button.OnClick event.
    /// It passes the unique content object to the central VRGameManager.
    /// </summary>
    //public void OnClickLaunchChapter()
    //{
    //    if (VRGameManager.Instance != null && chapterContentManagerObject != null)
    //    {
    //        // Call the universal launch method
    //        VRGameManager.Instance.LaunchChapterContent(chapterContentManagerObject[Random.Range(0,chapterContentManagerObject.Length)]);
    //    }
    //    else
    //    {
    //        Debug.LogError($"Cannot launch chapter. VRGameManager or Content Object ({chapterName}) is missing.");
    //    }
    //}

    public void OnClickLaunchChapter()
    {
        if (VRGameManager.Instance != null && chapterContentManagerObject != null)
        {
            GameObject selectedContent = chapterContentManagerObject[Random.Range(0, chapterContentManagerObject.Length)];
            VRGameManager.Instance.LaunchChapterContent(selectedContent);

            // Check if player has seen this tutorial before
            if (!VRGameManager.Instance.CurrentPlayer.HasCompletedTutorial(chapterName) && chapterTutorialVideo != null)
            {
                // Show tutorial panel instead of launching immediately
                //VRGameManager.Instance.ShowTutorialPanel(chapterTutorialVideo, selectedContent, chapterName);
            }
            else
            {
                // Launch normally
                //VRGameManager.Instance.LaunchChapterContent(selectedContent);
            }
        }
    }
}