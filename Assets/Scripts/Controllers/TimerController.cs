using TMPro;
using UnityEngine;

public class TimerController : MonoBehaviour
{
    [Header("UI")]
    public TMP_Text timerText;

    private float startTime;
    private float finalTime;
    private bool isRunning;

    private void Start()
    {
        StartTimer(); // Oyun başlar başlamaz çalışsın
    }

    private void Update()
    {
        if (!isRunning) return;

        float t = Time.time - startTime;

        if (timerText != null)
            timerText.text = FormatTime(t);
    }

    public void StartTimer()
    {
        startTime = Time.time;
        finalTime = 0f;
        isRunning = true;
    }

    public void StopTimer()
    {
        if (!isRunning) return;

        finalTime = Time.time - startTime;
        isRunning = false;

        if (timerText != null)
            timerText.text = FormatTime(finalTime);
    }

    public float GetFinalTime()
    {
        return finalTime;
    }

    private string FormatTime(float seconds)
    {
        if (seconds < 0) seconds = 0;

        int minutes = (int)(seconds / 60f);
        float sec = seconds - (minutes * 60f);

        return $"{minutes:00}:{sec:00.00}";
    }
}
