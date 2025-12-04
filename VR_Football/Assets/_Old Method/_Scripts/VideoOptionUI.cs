using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using System;

[RequireComponent(typeof(Button))]
public class VideoOptionUI : MonoBehaviour
{
    public VideoUIController videoUI;
    private int optionIndex;
    private Action<int> onSelected;

    void Awake()
    {
        // Ensure references
        if (videoUI == null)
            videoUI = GetComponent<VideoUIController>();
    }

    public void Setup(int index, VideoClip clip, Action<int> callback)
    {
        optionIndex = index;
        onSelected = callback;

        // Start the video preview
        if (videoUI != null)
            videoUI.PlayClip(clip);

        // Hook up the button click
        GetComponent<Button>().onClick.RemoveAllListeners();
        GetComponent<Button>().onClick.AddListener(() => onSelected?.Invoke(optionIndex));
    }
}
