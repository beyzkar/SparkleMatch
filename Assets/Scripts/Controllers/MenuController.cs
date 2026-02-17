using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ApiClient apiClient;

    [Header("Scene")]
    [SerializeField] private string gameSceneName = "GameScene";

    // UI Buttons (OnClick)
    public void PlayEasy()
    {
        Debug.Log("CLICK EASY"); // Editor/telefonda butona basınca gerçekten tetikleniyor mu net görmek
        StartCoroutine(LoadGame(Difficulty.Easy));
    }

    public void PlayMedium()
    {
        Debug.Log("CLICK MEDIUM");
        StartCoroutine(LoadGame(Difficulty.Medium));
    }

    public void PlayHard()
    {
        Debug.Log("CLICK HARD");
        StartCoroutine(LoadGame(Difficulty.Hard));
    }

    private IEnumerator LoadGame(Difficulty diff)
    {
        Debug.Log("LoadGame START: " + diff);

        // Inspector'dan atamayı unutursan otomatik bulsun
        if (apiClient == null)
            apiClient = FindFirstObjectByType<ApiClient>();

        if (apiClient == null)
        {
            Debug.LogError("MenuController: ApiClient HALA null! Scene'de ApiClient objesi yok veya component ekli değil.");
            yield break;
        }

        bool puzzleOk = false;
        GameCardResponse puzzleResp = null;

        // Not: ApiClient.cs içine 'public string DebugBaseUrl() => baseUrl;' ekleyebilirsen burada baseUrl de loglanır.
        // Debug.Log("Calling GetPuzzle... baseUrl=" + apiClient.DebugBaseUrl());

        Debug.Log("Calling GetPuzzle...");

        // 1) Önce kartları çek (ŞART)
        yield return apiClient.GetPuzzle(
            diff,
            onOk: (cfg) =>
            {
                puzzleResp = cfg;
                puzzleOk = true;
                Debug.Log("GetPuzzle OK. cards=" + (cfg?.cards?.Count ?? 0));
            },
            onFail: (err) =>
            {
                Debug.LogError("GetPuzzle FAIL: " + err);
                puzzleOk = false;
            }
        );

        Debug.Log("After GetPuzzle. puzzleOk=" + puzzleOk + " cards=" + (puzzleResp?.cards?.Count ?? 0));

        if (!puzzleOk || puzzleResp == null || puzzleResp.cards == null || puzzleResp.cards.Count == 0)
        {
            Debug.LogError("GetPuzzle başarısız veya kart listesi boş. GameScene yüklenmeyecek.");
            yield break;
        }

        // 2) GameSettings'i doldur (GameManager buradan okuyacak)
        GameSettings.SelectedDifficulty = diff;
        GameSettings.Cards = puzzleResp.cards;

        int n = Mathf.RoundToInt(Mathf.Sqrt(puzzleResp.cards.Count));
        GameSettings.Rows = n;
        GameSettings.Cols = n;

        // 3) (Opsiyonel) Leaderboard: Başarısız olursa oyunu engellemesin
        Debug.Log("Calling GetLeaderBoard (optional)...");
        yield return apiClient.GetLeaderBoard(
            diff,
            onOk: (lb) =>
            {
                int count = lb?.entries?.Count ?? 0;
                Debug.Log("GetLeaderBoard OK. entries=" + count);

                if (lb?.entries == null) return;
                for (int i = 0; i < lb.entries.Count; i++)
                    Debug.Log($"{i + 1}. {lb.entries[i].name} - {lb.entries[i].timeSeconds:F2}");
            },
            onFail: (err) =>
            {
                Debug.LogWarning("GetLeaderBoard başarısız (oyun yine başlayacak): " + err);
            }
        );

        // 4) En son sahneyi yükle
        Debug.Log("Loading scene: " + gameSceneName);
        SceneManager.LoadScene(gameSceneName);
    }
}
