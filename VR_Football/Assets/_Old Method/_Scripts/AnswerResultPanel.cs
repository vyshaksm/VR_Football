using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections;
using TMPro;

public class AnswerResultPanel : MonoBehaviour
{
    [Header("UI")]
    public CanvasGroup panelGroup;       // For fade in/out
    public TextMeshProUGUI titleText;               // e.g. "Correct!" or "Time's Up"
    public TextMeshProUGUI scoreText;               // shows "+85" or "0"
    public TextMeshProUGUI lessonTotalText;         // NEW: total score for this lesson run
    public TextMeshProUGUI lessonBestText;          // NEW: best score for this lesson
    public Button playAnimationButton;
    public Button nextButton;                        // when not last exercise
    public Button lessonsListButton;                 // when last exercise
    public TextMeshProUGUI hintText;                // optional small hint line

    // internal callbacks
    private Action onPlayAnimation;
    private Action onNext;

    void Awake()
    {
        // safety: ensure buttons have listeners cleared
        if (playAnimationButton != null) playAnimationButton.onClick.RemoveAllListeners();
        if (nextButton != null) nextButton.onClick.RemoveAllListeners();
        if (lessonsListButton != null) lessonsListButton.onClick.RemoveAllListeners();

        if (playAnimationButton != null)
            playAnimationButton.onClick.AddListener(() => onPlayAnimation?.Invoke());

        if (nextButton != null)
            nextButton.onClick.AddListener(() => onNext?.Invoke());

        if (lessonsListButton != null)
            lessonsListButton.onClick.AddListener(() => onNext?.Invoke());

        // start hidden
        if (panelGroup != null) panelGroup.alpha = 0f;
        panelGroup.gameObject.SetActive(false);
    }

    /// <summary>
    /// Extended Show: isLast toggles whether Next or LessonsList button is visible.
    /// lessonTotal and bestScore show the totals.
    /// </summary>
    public void Show(bool correct, int pointsGained, Action onPlayAnimationCallback, Action onNextCallback, bool isLastExercise = false, int lessonTotal = 0, int bestScore = 0)
    {
        panelGroup.gameObject.SetActive(true);

        // set visual texts
        if (titleText != null)
            titleText.text = correct ? "Correct!" : "Incorrect";

        if (scoreText != null)
            scoreText.text = (pointsGained > 0 ? "+" + pointsGained.ToString() : "0");

        if (lessonTotalText != null)
            lessonTotalText.text = "Lesson Total: " + lessonTotal;

        if (lessonBestText != null)
            lessonBestText.text = "Best: " + bestScore;

        if (hintText != null)
            hintText.text = "Play animation or continue to next exercise.";

        // configure which navigation button to show
        if (isLastExercise)
        {
            if (nextButton != null) nextButton.gameObject.SetActive(false);
            if (lessonsListButton != null) lessonsListButton.gameObject.SetActive(true);
        }
        else
        {
            if (nextButton != null) nextButton.gameObject.SetActive(true);
            if (lessonsListButton != null) lessonsListButton.gameObject.SetActive(false);
        }

        // set callbacks (clear previous then assign)
        onPlayAnimation = () =>
        {
            if (playAnimationButton != null) playAnimationButton.interactable = false;
            try
            {
                onPlayAnimationCallback?.Invoke();
            }
            catch (Exception e) { Debug.LogError("OnPlayAnimation callback error: " + e); }
            if (playAnimationButton != null) playAnimationButton.interactable = true;
        };

        onNext = () =>
        {
            Hide();
            try { onNextCallback?.Invoke(); }
            catch (Exception e) { Debug.LogError("OnNext callback error: " + e); }
        };

        // assign button listeners again to update
        if (playAnimationButton != null)
        {
            playAnimationButton.onClick.RemoveAllListeners();
            playAnimationButton.onClick.AddListener(() => onPlayAnimation?.Invoke());
        }
        if (nextButton != null)
        {
            nextButton.onClick.RemoveAllListeners();
            nextButton.onClick.AddListener(() => onNext?.Invoke());
        }
        if (lessonsListButton != null)
        {
            lessonsListButton.onClick.RemoveAllListeners();
            lessonsListButton.onClick.AddListener(() => onNext?.Invoke());
        }

        // fade in
        if (panelGroup != null) StartCoroutine(Fade(panelGroup, 0f, 1f, 0.25f));
    }

    public void Hide()
    {
        if (panelGroup != null)
        {
            StartCoroutine(FadeAndDeactivate(panelGroup, 1f, 0f, 0.18f));
        }
        else
        {
            panelGroup.gameObject.SetActive(false);
        }
    }

    IEnumerator Fade(CanvasGroup cg, float from, float to, float dur)
    {
        float t = 0f;
        cg.alpha = from;
        while (t < dur)
        {
            t += Time.deltaTime;
            cg.alpha = Mathf.Lerp(from, to, t / dur);
            yield return null;
        }
        cg.alpha = to;
    }

    IEnumerator FadeAndDeactivate(CanvasGroup cg, float from, float to, float dur)
    {
        yield return Fade(cg, from, to, dur);
        panelGroup.gameObject.SetActive(false);
    }
}
