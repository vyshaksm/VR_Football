using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using System.Collections;

[RequireComponent(typeof(VideoPlayer), typeof(RawImage))]
public class VideoUIController : MonoBehaviour
{
    public int renderTextureWidth = 384;
    public int renderTextureHeight = 216;
    public RenderTextureFormat rtFormat = RenderTextureFormat.ARGB32;
    public bool createRenderTextureAtRuntime = true;

    private VideoPlayer videoPlayer;
    private RawImage rawImage;
    private RenderTexture instanceRT;

    void Awake()
    {
        videoPlayer = GetComponent<VideoPlayer>();
        rawImage = GetComponent<RawImage>();

        // Ensure the VideoPlayer outputs to a unique render texture per instance
        if (createRenderTextureAtRuntime)
        {
            CreateAndAssignRenderTexture();
        }
        else
        {
            // If you use an asset RT, make sure it's unique per instance in the prefab or clone it here.
            if (videoPlayer.targetTexture != null)
                rawImage.texture = videoPlayer.targetTexture;
        }
    }

    void OnDestroy()
    {
        // Clean up the runtime render texture
        if (instanceRT != null)
        {
            if (videoPlayer != null && videoPlayer.targetTexture == instanceRT)
                videoPlayer.targetTexture = null;
            if (rawImage != null && rawImage.texture == instanceRT)
                rawImage.texture = null;

            instanceRT.Release();
            Destroy(instanceRT);
        }
    }

    private void CreateAndAssignRenderTexture()
    {
        // Make sure we don't reuse the same asset instance
        instanceRT = new RenderTexture(renderTextureWidth, renderTextureHeight, 0, rtFormat);
        instanceRT.Create();

        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.targetTexture = instanceRT;

        if (rawImage != null)
            rawImage.texture = instanceRT;
    }

    public void PlayClip(VideoClip clip)
    {
        if (clip == null || videoPlayer == null) return;

        // Important: assign the clip BEFORE preparing/playing
        videoPlayer.clip = clip;
        StartCoroutine(PrepareAndPlay());
    }

    IEnumerator PrepareAndPlay()
    {
        videoPlayer.Prepare();
        while (!videoPlayer.isPrepared)
            yield return null;

        // Ensure rawImage uses the current targetTexture (in case assigned later)
        if (videoPlayer.targetTexture != null && rawImage != null)
            rawImage.texture = videoPlayer.targetTexture;

        videoPlayer.Play();

        Debug.Log($"[VideoUIController] Playing clip: {videoPlayer.clip?.name} on RT {videoPlayer.targetTexture?.GetInstanceID()}");
    }

    public void StopClip()
    {
        if (videoPlayer != null && videoPlayer.isPlaying)
            videoPlayer.Stop();
    }
}
