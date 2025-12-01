using UnityEngine;
using TMPro;
using System.Collections;

public class FeedbackUI : MonoBehaviour
{
    public static FeedbackUI Instance { get; private set; }

    [Header("UI References")]
    public TextMeshProUGUI messageText; // Assign a red text object here
    public float displayDuration = 2.0f;

    private Coroutine currentCoroutine;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (messageText != null) messageText.gameObject.SetActive(false);
    }

    public void ShowWarning(string message)
    {
        if (messageText == null) return;
        if (currentCoroutine != null) StopCoroutine(currentCoroutine);
        currentCoroutine = StartCoroutine(ShowMessageRoutine(message));
    }

    IEnumerator ShowMessageRoutine(string message)
    {
        messageText.text = message;
        messageText.gameObject.SetActive(true);
        yield return new WaitForSeconds(displayDuration);
        messageText.gameObject.SetActive(false);
        currentCoroutine = null;
    }
}