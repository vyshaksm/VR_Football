using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Defending")]
    public AudioClip blockMovement;
    public AudioClip nextSessionDefending;
    public AudioClip optionChoosing;
    public AudioClip outerCircle;

    [Header("Scanning And Passing")]
    public AudioClip locateTheBall;
    public AudioClip nextSessionPassing;
    public AudioClip optionSelection;
    public AudioClip positionYourself;
    public AudioClip tryNotToBeClose;

    public AudioSource audioSource;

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
}
