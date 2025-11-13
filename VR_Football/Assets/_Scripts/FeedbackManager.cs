using UnityEngine;
using System.Collections;
using UnityEngine.Playables;
using UnityEngine.Animations;

public class FeedbackManager : MonoBehaviour
{
    public static FeedbackManager Instance { get; private set; }

    [Header("Spawn / FX")]
    public Transform feedbackSpawnPoint;      // spawn location (assign to head/front of player)
    public AudioClip correctSfx;
    public AudioClip wrongSfx;
    public ParticleSystem correctParticles;
    public ParticleSystem wrongParticles;

    [Header("Defaults")]
    public float fallbackWaitSeconds = 1f;    // if animations missing

    AudioSource audioSource;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
    }

    /// <summary>
    /// Plays SFX/particles then plays the prefab's animation clips sequentially.
    /// 'correct' toggles which SFX/particles to play.
    /// </summary>
    public IEnumerator PlaySequenceWithSfx(GameObject prefab, bool correct)
    {
        if (correct)
        {
            if (correctSfx != null) audioSource.PlayOneShot(correctSfx);
            if (correctParticles != null) correctParticles.Play();
        }
        else
        {
            if (wrongSfx != null) audioSource.PlayOneShot(wrongSfx);
            if (wrongParticles != null) wrongParticles.Play();
        }

        yield return StartCoroutine(PlayAnimationSequence(prefab));
    }

    /// <summary>
    /// Instantiate the prefab and play all AnimationClips it exposes (Animator.runtimeAnimatorController animationClips
    /// or legacy Animation component clips) in sequence. Cleans up instance and PlayableGraph afterwards.
    /// </summary>
    public IEnumerator PlayAnimationSequence(GameObject animationPrefab)
    {
        if (animationPrefab == null)
        {
            yield return new WaitForSeconds(fallbackWaitSeconds);
            yield break;
        }

        Vector3 pos = feedbackSpawnPoint != null ? feedbackSpawnPoint.position : Vector3.zero;
        Quaternion rot = feedbackSpawnPoint != null ? feedbackSpawnPoint.rotation : Quaternion.identity;
        GameObject instance = Instantiate(animationPrefab, pos, rot);

        // Try Animator first
        Animator animator = instance.GetComponentInChildren<Animator>(true);
        Animation legacyAnim = instance.GetComponentInChildren<Animation>(true);

        AnimationClip[] clips = null;

        if (animator != null && animator.runtimeAnimatorController != null)
        {
            clips = animator.runtimeAnimatorController.animationClips;
        }
        else if (legacyAnim != null)
        {
            var list = new System.Collections.Generic.List<AnimationClip>();
            foreach (AnimationState s in legacyAnim)
            {
                if (s.clip != null) list.Add(s.clip);
            }
            clips = list.ToArray();
        }

        if (clips == null || clips.Length == 0)
        {
            // No clips found — fallback brief wait and destroy
            yield return new WaitForSeconds(fallbackWaitSeconds);
            Destroy(instance);
            yield break;
        }

        // If animator exists, prefer PlayableGraph playback; otherwise use legacy Animation playback
        if (animator != null)
        {
            var graph = PlayableGraph.Create($"FeedbackGraph_{instance.name}");
            var output = AnimationPlayableOutput.Create(graph, "FeedbackOutput", animator);
            graph.Play();

            foreach (var clip in clips)
            {
                if (clip == null) continue;

                var clipPlayable = AnimationClipPlayable.Create(graph, clip);
                clipPlayable.SetApplyFootIK(false);


                // Connect and set as source playable
                output.SetSourcePlayable(clipPlayable);

                // Play and wait
                clipPlayable.Play();
                float wait = clip.length;
                if (wait <= 0f) wait = 0.05f;
                yield return new WaitForSeconds(wait);

                // Destroy / cleanup playable
                clipPlayable.Destroy();
            }

            graph.Destroy();
        }
        else if (legacyAnim != null)
        {
            foreach (var clip in clips)
            {
                if (clip == null) continue;
                legacyAnim.clip = clip;
                legacyAnim.Play();
                float wait = clip.length;
                if (wait <= 0f) wait = 0.05f;
                yield return new WaitForSeconds(wait);
            }
        }

        Destroy(instance);
    }
}
