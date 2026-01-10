using UnityEngine;
using UnityEngine.UI;

public class DecisionButtonData : MonoBehaviour
{
    // Static data assigned in the Inspector
    [Header("Decision Data")]
    public bool isCorrect = false;
    public string animationTrigger = "";

    // Dynamic component references
    private Image buttonImage;

    // ? Chapter Manager References
    private DefenceChapter1 managerCh1;
    private DefenceChapter2Left managerCh2L;
    private DefenceChapter2Right managerCh2R;
    private DefenceChapter3Left managerCh3L;
    private DefenceChapter3Right managerCh3R;

    void Awake()
    {
        buttonImage = GetComponent<Image>();

        // Attempt to find either manager type in the scene
        managerCh1 = FindAnyObjectByType<DefenceChapter1>();
        managerCh2L = FindAnyObjectByType<DefenceChapter2Left>();
        managerCh2R = FindAnyObjectByType<DefenceChapter2Right>();
        managerCh3L = FindAnyObjectByType<DefenceChapter3Left>();
        managerCh3R = FindAnyObjectByType<DefenceChapter3Right>();

        if (managerCh1 == null && managerCh2L == null && managerCh2R == null && managerCh3L==null && managerCh3R==null)
        {
            Debug.LogError($"DecisionButtonData on {gameObject.name} cannot find a Chapter Manager! Ensure one is active.");
        }
    }

    /// <summary>
    /// Called by Button.OnClick() for the first decision phase.
    /// </summary>
    public void OnClickExecuteDecision1()
    {
        // ? Check Chapter 1
        if (managerCh1 != null)
        {
            managerCh1.HandleDecision1(isCorrect, buttonImage, animationTrigger);
        }
        // ? Check Chapter 2 Left
        else if (managerCh2L != null)
        {
            managerCh2L.HandleDecision1(isCorrect, buttonImage, animationTrigger);
        }
        else if (managerCh2R != null)
        {
            managerCh2R.HandleDecision1(isCorrect, buttonImage, animationTrigger);
        }
        else if (managerCh3L != null)
        {
            managerCh3L.HandleDecision1(isCorrect, buttonImage, animationTrigger);
        }
        else if (managerCh3R != null)
        {
            managerCh3R.HandleDecision1(isCorrect, buttonImage, animationTrigger);
        }
    }

    /// <summary>
    /// Called by Button.OnClick() for the second decision phase.
    /// </summary>
    public void OnClickExecuteDecision2()
    {
        // ? Check Chapter 1
        if (managerCh1 != null)
        {
            managerCh1.HandleDecision2(isCorrect, buttonImage, animationTrigger);
        }
        // ? Check Chapter 2 Left
        else if (managerCh2L != null)
        {
            managerCh2L.HandleDecision2(isCorrect, buttonImage, animationTrigger);
        }
        else if (managerCh2R != null)
        {
            managerCh2R.HandleDecision2(isCorrect, buttonImage, animationTrigger);
        }
        else if (managerCh3L != null)
        {
            managerCh3L.HandleDecision2(isCorrect, buttonImage, animationTrigger);
        }
        else if (managerCh3R != null)
        {
            managerCh3R.HandleDecision2(isCorrect, buttonImage, animationTrigger);
        }
    }
}