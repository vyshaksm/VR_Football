using UnityEngine;
using System.Collections;

public class FeedbackManager : MonoBehaviour
{
    public static FeedbackManager Instance { get; private set; }

    [Header("Feedback Settings")]
    public Transform feedbackSpawnPoint;  // where to spawn 3D animation (e.g. in front of camera)
    public AudioClip correctSfx;
    public AudioClip wrongSfx;
    public ParticleSystem correctParticles;
    public ParticleSystem wrongParticles;

    private AudioSource audioSource;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
        DontDestroyOnLoad(gameObject);

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
    }

    /// <summary>
    /// Play feedback when the answer is correct.
    /// </summary>
    public IEnumerator PlayCorrect(GameObject animationPrefab)
    {
        if (correctSfx != null)
            audioSource.PlayOneShot(correctSfx);
        if (correctParticles != null)
            correctParticles.Play();

        if (animationPrefab != null)
            yield return StartCoroutine(PlayAnimation(animationPrefab));
        else
            yield return new WaitForSeconds(1f);
    }

    /// <summary>
    /// Play feedback when the answer is wrong.
    /// </summary>
    public IEnumerator PlayIncorrect(GameObject wrongPrefab, GameObject correctPrefab = null)
    {
        if (wrongSfx != null)
            audioSource.PlayOneShot(wrongSfx);
        if (wrongParticles != null)
            wrongParticles.Play();

        // Play "wrong" animation first, then show the correct one
        if (wrongPrefab != null)
            yield return StartCoroutine(PlayAnimation(wrongPrefab));
        else if (correctPrefab != null)
            yield return StartCoroutine(PlayAnimation(correctPrefab));
        else
            yield return new WaitForSeconds(1f);
    }

    private IEnumerator PlayAnimation(GameObject prefab)
    {
        if (prefab == null) yield break;

        // Spawn prefab
        GameObject instance = Instantiate(prefab,
            feedbackSpawnPoint != null ? feedbackSpawnPoint.position : Vector3.zero,
            feedbackSpawnPoint != null ? feedbackSpawnPoint.rotation : Quaternion.identity);

        // Assume the animation prefab destroys itself, or wait for its Animator
        Animator anim = instance.GetComponent<Animator>();
        float waitTime = 2f;

        if (anim != null && anim.runtimeAnimatorController != null)
        {
            // Try to get first clip duration
            var clips = anim.runtimeAnimatorController.animationClips;
            if (clips.Length > 0)
                waitTime = clips[0].length;
        }

        yield return new WaitForSeconds(waitTime);
        Destroy(instance);
    }
}