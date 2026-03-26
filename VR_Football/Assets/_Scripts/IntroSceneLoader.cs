using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class IntroSceneLoader : MonoBehaviour
{
    [Header("Scene Loading")]
    [SerializeField] private string gameSceneName = "Game";
    [SerializeField] private bool preloadScene = true;

    [Header("Animation Fallback")]
    [SerializeField] private Animator introAnimator;
    [SerializeField] private string introStateName = "";
    [SerializeField] private float fallbackDelay = 0f;

    private AsyncOperation preloadOperation;
    private bool loadTriggered;

    private void Start()
    {
        if (preloadScene)
        {
            preloadOperation = SceneManager.LoadSceneAsync(gameSceneName);
            if (preloadOperation != null)
            {
                preloadOperation.allowSceneActivation = false;
            }
        }

        if (introAnimator != null && !string.IsNullOrWhiteSpace(introStateName))
        {
            StartCoroutine(WaitForAnimationToFinish());
        }
    }

    // Call this from an Animation Event placed on the final frame of the intro clip.
    public void OnIntroAnimationComplete()
    {
        if (loadTriggered) return;

        loadTriggered = true;

        if (preloadOperation != null)
        {
            preloadOperation.allowSceneActivation = true;
        }
        else
        {
            SceneManager.LoadSceneAsync(gameSceneName);
        }
    }

    private IEnumerator WaitForAnimationToFinish()
    {
        if (fallbackDelay > 0f)
        {
            yield return new WaitForSeconds(fallbackDelay);
        }

        while (!loadTriggered)
        {
            AnimatorStateInfo stateInfo = introAnimator.GetCurrentAnimatorStateInfo(0);
            if (stateInfo.IsName(introStateName) && stateInfo.normalizedTime >= 1f && !introAnimator.IsInTransition(0))
            {
                OnIntroAnimationComplete();
                yield break;
            }

            yield return null;
        }
    }
}
