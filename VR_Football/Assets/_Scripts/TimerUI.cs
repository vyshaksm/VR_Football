using System;
using System.Collections;
using UnityEngine;
using TMPro;

public class TimerUI : MonoBehaviour
{
    [Header("UI")]
    public TextMeshProUGUI timerText;

    [Header("Settings")]
    public bool useUnscaledTime = true;   // set true if you might set Time.timeScale = 0 elsewhere
    public bool showDecimal = false;      // show seconds as integer or with decimals

    // State
    public float TimeRemaining { get; private set; }
    public float MaxTime { get; private set; }
    public bool IsRunning { get; private set; }

    // Events
    public Action OnTimeout;
    public Action<float> OnTick; // sends time remaining

    // Internal
    Coroutine _coroutine;

    void Reset()
    {
        // Attempt to auto-find a Text if left empty (convenience)
        if (timerText == null)
            timerText = GetComponentInChildren<TextMeshProUGUI>();
    }

    void OnDisable()
    {
        // stop safely if object disabled
        StopTimer();
    }

    /// <summary>
    /// Start the countdown timer.
    /// </summary>
    /// <param name="seconds">duration in seconds</param>
    /// <param name="onTimeout">callback when timer reaches zero (optional)</param>
    /// <param name="onTick">optional tick callback every frame (sends TimeRemaining)</param>
    public void StartTimer(float seconds, Action onTimeout = null, Action<float> onTick = null)
    {
        if (seconds <= 0f)
        {
            Debug.LogWarning("[TimerUI] StartTimer called with non-positive seconds: " + seconds, this);
            TimeRemaining = 0f;
            MaxTime = 0f;
            UpdateDisplay();
            onTimeout?.Invoke();
            return;
        }

        // Stop any previous timer (prevents duplicates)
        StopTimer();

        MaxTime = seconds;
        TimeRemaining = seconds;
        OnTimeout = onTimeout;
        OnTick = onTick;
        IsRunning = true;

        // start coroutine-based timer
        _coroutine = StartCoroutine(TimerLoop());
        Debug.Log("[TimerUI] Timer started for " + seconds + "s", this);
    }

    /// <summary>
    /// Stop the timer (does not call timeout).
    /// </summary>
    public void StopTimer()
    {
        if (!IsRunning && _coroutine == null) return;

        if (_coroutine != null)
            StopCoroutine(_coroutine);

        _coroutine = null;
        IsRunning = false;
        Debug.Log("[TimerUI] Timer stopped", this);
    }

    /// <summary>
    /// Completely reset the timer display and state.
    /// </summary>
    public void ResetTimer()
    {
        StopTimer();
        TimeRemaining = 0f;
        MaxTime = 0f;
        UpdateDisplay();
    }

    IEnumerator TimerLoop()
    {
        // Safety: update initial display immediately
        UpdateDisplay();
        OnTick?.Invoke(TimeRemaining);

        while (IsRunning && TimeRemaining > 0f)
        {
            float delta = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            TimeRemaining -= delta;
            if (TimeRemaining < 0f) TimeRemaining = 0f;

            UpdateDisplay();
            OnTick?.Invoke(TimeRemaining);

            if (TimeRemaining <= 0f)
                break;

            // yield until next frame
            yield return null;
        }

        IsRunning = false;

        // Timeout callback
        if (TimeRemaining <= 0f)
        {
            Debug.Log("[TimerUI] Timer timed out", this);
            try { OnTimeout?.Invoke(); }
            catch (Exception ex) { Debug.LogError("[TimerUI] OnTimeout threw exception: " + ex); }
        }

        _coroutine = null;
    }

    void UpdateDisplay()
    {
        if (timerText == null) return;

        if (showDecimal)
            timerText.text = TimeRemaining.ToString("0.00");
        else
            timerText.text = Mathf.CeilToInt(TimeRemaining).ToString();
    }
}
