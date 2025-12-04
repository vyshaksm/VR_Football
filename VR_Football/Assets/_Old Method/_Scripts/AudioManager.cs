using UnityEngine;
using System;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Voice Clips")]
    public AudioClip correctVoiceClip;
    public AudioClip wrongVoiceClip;
    public AudioClip timeUpVoiceClip;

    [Header("Audio Sources")]
    public AudioSource voiceSource;    // only for voices
    public AudioSource sfxSource;      // optional for SFX

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (voiceSource == null)
        {
            voiceSource = gameObject.AddComponent<AudioSource>();
            voiceSource.playOnAwake = false;
        }

        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
        }
    }

    public void PlayVoice(AudioClip clip)
    {
        if (clip == null) return;

        voiceSource.Stop();
        voiceSource.clip = clip;
        voiceSource.Play();
    }

    public void PlayCorrectVoice() => PlayVoice(correctVoiceClip);

    public void PlayWrongVoice() => PlayVoice(wrongVoiceClip);

    public void PlayTimeUpVoice() => PlayVoice(timeUpVoiceClip);

    public void PlaySfx(AudioClip clip)
    {
        if (clip == null) return;
        sfxSource.PlayOneShot(clip);
    }
}
