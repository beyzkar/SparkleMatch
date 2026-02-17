using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI; 

public class ScoreUIController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ApiClient apiClient;
    [SerializeField] private TimerController timerController;

    [Header("Game Over UI")]
    [SerializeField] private TMP_InputField nameInput;
    [SerializeField] private TMP_Text scoreboardText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject saveButtonObj;
    [SerializeField] private Button saveButton;
    
    [Header("Popup")]
    [SerializeField] private GameObject successPopup;
    [SerializeField] private TMP_Text successPopupText;
    [SerializeField] private float popupDuration = 1.5f;

    private Coroutine popupRoutine;

    private bool isBusy;
    private bool scoreSubmitted;

    private void Awake()
    {
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        // Popup başlangıçta kapalı olsun
        if (successPopup != null)
            successPopup.SetActive(false);

        isBusy = false;
        scoreSubmitted = false;
        SetBusy(false);
    }

    /// Oyun bittiği anda çağır: GameOver panelini açar ve API'den leaderboard çeker.
    public void ShowGameOverAndLoadLeaderboard()
    {
        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        StartCoroutine(LoadLeaderboard());
    }

    /// "Skoru Kaydet" butonuna bağla
    public void SaveScore()
    {
        if (isBusy) return;
        if (scoreSubmitted) return;

        // Butona basıldığı an kilitle
        scoreSubmitted = true;
        SetBusy(true);

        if (apiClient == null)
        {
            Debug.LogError("ApiClient reference eksik!");
            SetStatus("ApiClient eksik!");
            scoreSubmitted = false;
            SetBusy(false);
            return;
        }

        if (timerController == null)
        {
            Debug.LogError("TimerController reference eksik!");
            SetStatus("TimerController eksik!");
            scoreSubmitted = false;
            SetBusy(false);
            return;
        }

        float finalTime = timerController.GetFinalTime();
        if (finalTime <= 0f)
        {
            SetStatus("Süre geçersiz. Oyun bitince timer durduruldu mu?");
            Debug.LogWarning("Final time 0/negatif. StopTimer çağrıldı mı?");
            scoreSubmitted = false;
            SetBusy(false);
            return;
        }

        string playerName = (nameInput != null) ? nameInput.text : "Player";
        playerName = string.IsNullOrWhiteSpace(playerName) ? "Player" : playerName.Trim();

        StartCoroutine(SendScoreThenRefresh(playerName, finalTime));
    }

    private IEnumerator SendScoreThenRefresh(string playerName, float finalTime)
    {
        SetStatus("Skor gönderiliyor...");

        bool postOk = false;

        yield return apiClient.PostScore(
            GameSettings.SelectedDifficulty,
            playerName,
            finalTime,
            onOk: () => { postOk = true; },
            onFail: (err) =>
            {
                postOk = false;
                SetStatus("Skor gönderilemedi: " + err);
                Debug.LogError("PostScore API Hatası: " + err);
            }
        );

        if (!postOk)
        {
            scoreSubmitted = false;
            SetBusy(false);
            yield break;
        }

        ShowSuccessPopup("Successfully saved ");

        if (saveButton != null)
            saveButton.interactable = false; 

        yield return LoadLeaderboard();

        SetStatus("");
        SetBusy(false);
    }


    private IEnumerator LoadLeaderboard()
    {
        if (apiClient == null)
        {
            Debug.LogError("ApiClient reference eksik!");
            yield break;
        }

        SetStatus("Leaderboard yükleniyor...");

        yield return apiClient.GetLeaderBoard(
            GameSettings.SelectedDifficulty,
            onOk: (cfg) =>
            {
                if (scoreboardText != null)
                    scoreboardText.text = BuildBoardTextFromApi(cfg);

                SetStatus("");
            },
            onFail: (err) =>
            {
                SetStatus("Leaderboard alınamadı: " + err);
                Debug.LogError("GetLeaderBoard API Hatası: " + err);
            }
        );
    }

    private string BuildBoardTextFromApi(LeaderBoardResponse cfg)
    {
        if (cfg == null || cfg.entries == null || cfg.entries.Count == 0)
            return "Henüz skor yok.";

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (int i = 0; i < cfg.entries.Count; i++)
        {
            var e = cfg.entries[i];
            sb.AppendLine($"{i + 1}. {e.name} - {e.timeSeconds:F2}s");
        }
        return sb.ToString();
    }

    private void SetStatus(string msg)
    {
        if (statusText != null)
            statusText.text = msg;
    }

    private void SetBusy(bool busy)
    {
        isBusy = busy;

        if (saveButtonObj != null)
            saveButtonObj.SetActive(!busy);
    }

    /// Yeni oyun başlayınca / restart'ta bunu çağır
    public void ResetScoreSubmit()
    {
        scoreSubmitted = false;
        SetBusy(false);

        if (statusText != null) statusText.text = "";

        // popup açık kaldıysa kapat
        if (successPopup != null)
            successPopup.SetActive(false);

        if (popupRoutine != null)
        {
            StopCoroutine(popupRoutine);
            popupRoutine = null;
        }
        if (saveButton != null)
            saveButton.interactable = true;
    }

    // pop up

    private void ShowSuccessPopup(string msg)
    {
        if (successPopup == null) return;

        if (successPopupText != null)
            successPopupText.text = msg;

        successPopup.SetActive(true);

        if (popupRoutine != null)
            StopCoroutine(popupRoutine);

        popupRoutine = StartCoroutine(HidePopupAfterDelay());
    }

    private IEnumerator HidePopupAfterDelay()
    {
        yield return new WaitForSeconds(popupDuration);

        if (successPopup != null)
            successPopup.SetActive(false);

        popupRoutine = null;
    }
}
