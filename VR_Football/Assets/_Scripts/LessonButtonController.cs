using UnityEngine;
using UnityEngine.UI;

public class LessonButtonController : MonoBehaviour
{
    public int lessonIndex;
    public Button button;

    void Reset() { button = GetComponent<Button>(); }
    void Awake()
    {
        if (button != null)
            button.onClick.AddListener(() => OnClicked());
    }

    public void OnClicked()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.StartLesson(lessonIndex);
    }
}
