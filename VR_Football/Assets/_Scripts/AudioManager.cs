using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Defending")]
    public AudioClip blockMovement;
    public AudioClip nextSessionDefending;
    public AudioClip optionChoosing;
    public AudioClip outerCircle;
    public AudioClip wrongAnswer;

    [Header("Scanning And Passing")]
    public AudioClip locateTheBall;
    public AudioClip nextSessionPassing;
    public AudioClip optionSelection;
    public AudioClip positionYourself;
    public AudioClip tryNotToBeClose;

    [Header("SFX")]
    public AudioClip passing;
    public AudioClip running;
    public AudioClip cheering;
    public AudioClip startwhistle;

    public AudioSource audioSource;
    public AudioSource sfxAudiosource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void PlayAudio(AudioClip clip)
    {
        if (clip == null) return;
        audioSource.Stop();
        audioSource.clip = clip;
        audioSource.Play();
    }

    public void PlaySFX(AudioClip clip)
    {
        if (clip != null)
        {
            sfxAudiosource.PlayOneShot(clip);
        }
    }

    public void StopAudio()
    {
        audioSource.Stop();
    }
}
