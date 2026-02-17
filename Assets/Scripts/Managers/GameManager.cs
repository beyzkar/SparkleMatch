using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    [Header("Board & Cards")]
    public Transform board;
    public CardView cardPrefab;
    public Sprite backSprite;
    public List<Sprite> frontSprites; // (şimdilik kullanılmıyor ama kalsın)

    [Header("Gameplay")]
    public float flipBackDelay = 0.7f;

    [Header("Auto Finish Last Pair")]
    public bool autoFinishLastPair = true;
    public float autoFinishShowDelay = 0.2f;

    [Header("Layout")]
    public Vector2 gridSpacing = new Vector2(10f, 10f);

    [Header("First Card Timeout")]
    public float firstCardAutoFlipDelay = 2f;
    private Coroutine firstCardTimeoutRoutine;

    [Header("Game Over UI")]
    public GameObject gameOverPanel;
    public TimerController timerController;
    public ScoreUIController scoreUIController;

    [Header("Audio")]
    public AudioSource sfxSource;
    public AudioClip matchSfx;

    private int rows;
    private int cols;

    private int matchedPairs;
    private int totalPairs;

    private CardView firstCard;
    private CardView secondCard;
    private bool isBusy;

    private void Start()
    {
        rows = GameSettings.Rows;
        cols = GameSettings.Cols;

        StartCoroutine(SetupGameRoutine());
    }

    private IEnumerator SetupGameRoutine()
    {
        int totalCards = rows * cols;
        int pairCount = totalCards / 2;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        totalPairs = pairCount;
        matchedPairs = 0;

        firstCard = null;
        secondCard = null;
        isBusy = false;

        if (board == null)
        {
            Debug.LogError("Board atanmadı! GameManager Inspector'da Board alanını doldur.");
            yield break;
        }

        if (cardPrefab == null)
        {
            Debug.LogError("Card Prefab atanmadı! GameManager Inspector'da Card Prefab alanını doldur.");
            yield break;
        }

        // ✅ GameSettings.Cards kontrol
        if (GameSettings.Cards == null || GameSettings.Cards.Count == 0)
        {
            Debug.LogError("GameSettings.Cards boş! API'den kart isimleri geliyor mu? GameSettings.Cards doldurulmuş olmalı.");
            yield break;
        }

        // Board altını temizle
        List<Transform> toDelete = new List<Transform>();
        for (int i = 0; i < board.childCount; i++)
            toDelete.Add(board.GetChild(i));

        for (int i = 0; i < toDelete.Count; i++)
            Destroy(toDelete[i].gameObject);

        yield return null;

        // Grid ayarı + otomatik cell size
        GridLayoutGroup grid = board.GetComponent<GridLayoutGroup>();
        if (grid != null)
        {
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = cols;
            grid.spacing = gridSpacing;

            RectTransform rt = board as RectTransform;
            if (rt != null)
            {
                float boardWidth = rt.rect.width;
                float boardHeight = rt.rect.height;

                float totalSpacingX = (cols - 1) * grid.spacing.x;
                float totalSpacingY = (rows - 1) * grid.spacing.y;

                float cellW = (boardWidth - totalSpacingX) / cols;
                float cellH = (boardHeight - totalSpacingY) / rows;

                float cell = Mathf.Floor(Mathf.Min(cellW, cellH));
                grid.cellSize = new Vector2(cell, cell);
            }
        }

        // ✅ Kartları üret (for bloğunu {} ile güvenli yaptım)
        for (int i = 0; i < totalCards; i++)
        {
            Instantiate(cardPrefab, board);
        }

        yield return null;

        CardView[] cards = board.GetComponentsInChildren<CardView>();
        if (cards.Length != totalCards)
        {
            Debug.LogError($"Board altındaki kart sayısı yanlış! Beklenen: {totalCards}, Bulunan: {cards.Length}");
            yield break;
        }

        // ✅ Deste oluşturma (Resources.Load ile)
        List<Sprite> deck = new List<Sprite>(totalCards);

        for (int i = 0; i < GameSettings.Cards.Count; i++)
        {
            string spriteName = GameSettings.Cards[i];

            // Resources path: Assets/Resources/CharacterTheme/Cards/<spriteName>.png
            Sprite spr = Resources.Load<Sprite>("CharacterTheme/Cards/" + spriteName);

            if (spr == null)
            {
                Debug.LogError($"Sprite bulunamadı: '{spriteName}'. " +
                               $"Resources yolu kontrol et: Assets/Resources/CharacterTheme/Cards/ içinde olmalı. " +
                               $"(Uzantı yazma, isim birebir aynı olmalı)");
                // null eklemiyoruz
                continue;
            }

            deck.Add(spr);
        }

        // ✅ Deck sayısı kontrol
        if (deck.Count < totalCards)
        {
            Debug.LogError($"Deck yetersiz! Beklenen kart: {totalCards}, Bulunan sprite: {deck.Count}. " +
                           $"GameSettings.Cards count / Resources yolu hatalı olabilir.");
            yield break;
        }

        // İstersen karıştır:
        Shuffle(deck);

        // ✅ Dağıt + OnClick (null güvenlikli)
        for (int i = 0; i < cards.Length; i++)
        {
            CardView card = cards[i];
            Sprite front = deck[i];

            if (front == null)
            {
                Debug.LogError($"Deck[{i}] null. Bu normal değil, Resources.Load bir yerde null üretmiş olabilir.");
                continue;
            }

            card.Init(front, backSprite);

            Button btn = card.GetComponent<Button>();
            if (btn == null)
            {
                Debug.LogError("Card prefabında Button component yok! " +
                               "Card prefabını açıp aynı objeye Button (ve Image) eklemelisin.");
                continue;
            }

            btn.onClick.RemoveAllListeners();

            CardView captured = card; // ✅ closure güvenliği
            btn.onClick.AddListener(() => OnCardClicked(captured));
        }
    }

    private void OnCardClicked(CardView card)
    {
        if (isBusy) return;
        if (card == null) return;
        if (card.IsMatched) return;

        // Aynı karta tekrar basınca kapansın
        if (card.IsFaceUp)
        {
            if (firstCard == card && firstCardTimeoutRoutine != null)
            {
                StopCoroutine(firstCardTimeoutRoutine);
                firstCardTimeoutRoutine = null;
                firstCard = null;
            }

            card.FlipToBack();
            return;
        }

        card.FlipToFront();

        // İlk kart seçimi
        if (firstCard == null)
        {
            firstCard = card;

            if (firstCardTimeoutRoutine != null)
                StopCoroutine(firstCardTimeoutRoutine);

            firstCardTimeoutRoutine = StartCoroutine(FirstCardTimeout(card));
            return;
        }

        // İkinci kart seçildi → timeout iptal
        if (firstCardTimeoutRoutine != null)
        {
            StopCoroutine(firstCardTimeoutRoutine);
            firstCardTimeoutRoutine = null;
        }

        secondCard = card;
        StartCoroutine(CheckMatch());
    }

    private IEnumerator CheckMatch()
    {
        isBusy = true;

        if (firstCardTimeoutRoutine != null)
        {
            StopCoroutine(firstCardTimeoutRoutine);
            firstCardTimeoutRoutine = null;
        }

        if (firstCard != null && secondCard != null && firstCard.frontSprite == secondCard.frontSprite)
        {
            yield return new WaitForSeconds(0.2f);
            firstCard.MatchAndDim();
            secondCard.MatchAndDim();

            if (sfxSource != null && matchSfx != null)
                sfxSource.PlayOneShot(matchSfx);

            matchedPairs++;

            if (matchedPairs >= totalPairs)
            {
                if (timerController != null) timerController.StopTimer();
                if (scoreUIController != null) scoreUIController.ShowGameOverAndLoadLeaderboard();
                else if (gameOverPanel != null) gameOverPanel.SetActive(true);
            }
        }
        else
        {
            yield return new WaitForSeconds(flipBackDelay);

            if (firstCard != null) firstCard.FlipToBack();
            if (secondCard != null) secondCard.FlipToBack();
        }

        firstCard = null;
        secondCard = null;

        isBusy = false;
        TryAutoFinishLastPair();
    }

    private IEnumerator FirstCardTimeout(CardView card)
    {
        yield return new WaitForSeconds(firstCardAutoFlipDelay);

        if (!isBusy && firstCard == card && secondCard == null && card != null && card.IsFaceUp && !card.IsMatched)
        {
            card.FlipToBack();
            firstCard = null;
        }

        firstCardTimeoutRoutine = null;
        TryAutoFinishLastPair();
    }

    private void TryAutoFinishLastPair()
    {
        if (!autoFinishLastPair) return;
        if (isBusy) return;
        if (matchedPairs >= totalPairs) return;
        if (board == null) return;

        CardView[] allCards = board.GetComponentsInChildren<CardView>(true);
        List<CardView> remaining = new List<CardView>();

        for (int i = 0; i < allCards.Length; i++)
        {
            if (allCards[i] != null && !allCards[i].IsMatched)
                remaining.Add(allCards[i]);
        }

        if (remaining.Count == 2)
            StartCoroutine(AutoFinishLastPairRoutine(remaining[0], remaining[1]));
    }

    private IEnumerator AutoFinishLastPairRoutine(CardView a, CardView b)
    {
        isBusy = true;

        if (a != null && !a.IsFaceUp) a.FlipToFront();
        if (b != null && !b.IsFaceUp) b.FlipToFront();

        yield return new WaitForSeconds(autoFinishShowDelay);

        if (a != null) a.MatchAndDim();
        if (b != null) b.MatchAndDim();

        if (sfxSource != null && matchSfx != null)
            sfxSource.PlayOneShot(matchSfx);

        matchedPairs++;

        if (matchedPairs >= totalPairs)
        {
            if (timerController != null) timerController.StopTimer();
            if (scoreUIController != null) scoreUIController.ShowGameOverAndLoadLeaderboard();
            else if (gameOverPanel != null) gameOverPanel.SetActive(true);
        }

        firstCard = null;
        secondCard = null;
        isBusy = false;
    }

    private void Shuffle(List<Sprite> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Sprite temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }
}
