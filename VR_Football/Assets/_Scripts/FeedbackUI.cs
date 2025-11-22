using UnityEngine;
using TMPro;
using System.Collections;

public class FeedbackUI : MonoBehaviour
{
    public static FeedbackUI Instance { get; private set; }

    [Header("UI References")]
    public TextMeshProUGUI messageText; // Drag a text object here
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

        // Stop existing timer if one is running
        if (currentCoroutine != null) StopCoroutine(currentCoroutine);

        currentCoroutine = StartCoroutine(ShowMessageRoutine(message));
    }

    IEnumerator ShowMessageRoutine(string message)
    {
        messageText.text = message;
        messageText.gameObject.SetActive(true);

        // Wait for X seconds
        yield return new WaitForSeconds(displayDuration);

        messageText.gameObject.SetActive(false);
        currentCoroutine = null;
    }
}