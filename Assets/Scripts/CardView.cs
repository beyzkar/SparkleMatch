using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class CardView : MonoBehaviour
{
    public Sprite frontSprite;
    public Sprite backSprite;

    public bool IsMatched { get; private set; } //private set: dışarıdan bu değerler direket değiştirilemez, sadece CardView kendi içinde değiştirir. 
    public bool IsFaceUp { get; private set; } //IsFaceUp: kart açık mı 

    private Image image;
    private Button button; // kart tıklanabilir mi 
    private RectTransform rt; //kartı döndürmek/ölçeklemek için (flip animasyonu burada)

    [Header("Paper Flip Animation")] //Hearder: unity editorda görsel başlık ekler.
    public float flipDuration = 0.35f; // dönüş süresi
    public float popScale = 1.08f; // çocuk oyunu hissi
    public AnimationCurve flipEase = AnimationCurve.EaseInOut(0, 0, 1, 1); //flipEase: o süre içinde hızın nasıl değişeceğini belirler. (başta yavaş sonradan hızlanıyo gibi)
                                                  //EaseInOut(timeStart, valueStart, timeEnd, valueEnd)

    [Header("Flip Shadow")] //dönerken kartın gölgesini ayarlama (dönme efekti veriliyor)
    [Range(0.3f, 0.8f)]
    public float shadowDarkness = 0.55f;       

    private bool isFlipping;
    private Coroutine flipRoutine; //aynı kartın üst üste animasyon başlatmasını engeller

    private void Awake() 
    {
        image = GetComponent<Image>();
        button = GetComponent<Button>();
        rt = GetComponent<RectTransform>();
    }

    public void Init(Sprite front, Sprite back)
    {
        frontSprite = front;
        backSprite = back;

        IsMatched = false;
        IsFaceUp = false;

        image.sprite = backSprite;
        image.color = Color.white;

        rt.localEulerAngles = Vector3.zero;
        rt.localScale = Vector3.one;
    }

    // 🔹 GameManager bunları çağırıyor
    public void FlipToFront()
    {
        if (IsMatched || IsFaceUp || isFlipping) return; //eğer bu üçünden biri gerçekleşmişse kod kendini durdurur daha fazla devam etemz
        StartFlip(frontSprite, true); //eğer yukarıdakilerden biri yoksa kart açma işlemi gerçekleşir
    }

    public void FlipToBack()
    {
        if (IsMatched || !IsFaceUp || isFlipping) return;
        StartFlip(backSprite, false);
        //hedef sprite, backSprite, flip bitince IsFaceUp: false olacak
    }

    private void StartFlip(Sprite targetSprite, bool faceUpAfter) //targerSprite: frontSprite, faceUpAfter: anismasyon bittikten sonra kart açık mı sayılacak
     //açarken: sprite fronSprite ile değişecek, IsFaceUp: true olacak,  kapanırken de bunların tam tersi olacak
    {
        if (flipRoutine != null)
            StopCoroutine(flipRoutine);

        flipRoutine = StartCoroutine(
            PaperFlipRoutine(targetSprite, faceUpAfter)
        );
    }

    private IEnumerator PaperFlipRoutine(Sprite targetSprite, bool faceUpAfter)
    {
        isFlipping = true;

        float half = flipDuration * 0.5f; 
        Vector3 baseScale = Vector3.one; //kartın normal  boyutunu referens alıyor
        //Vector3.one yani new Vector3(1f, 1f, 1f) yazımının kısa yazılımı 

        // 0 → 90 derece (kapanma)
        for (float t = 0; t < half; t += Time.deltaTime) //Time.deltaTime: bir frame'in süresi
        {
            float n = Mathf.Clamp01(t / half); // n: animasyon yüzdesi, yüzde kaçının tamamlandığını gösteriyor.
            float e = flipEase.Evaluate(n); //e: eğriden çıkan yeni değer
            //n -> eğriye girer -> e çıkar 

            //Mathf.Lerp(a, b, t): a başlangıç değeri, b bitiş değeri, t işe 0-1 arasındaki bir oran (yüzde
            float y = Mathf.Lerp(0f, 90f, e);
            float pop = Mathf.Lerp(1f, popScale, e);
            float darkness = Mathf.Lerp(1f, shadowDarkness, e);

            rt.localEulerAngles = new Vector3(0f, y, 0f);
            rt.localScale = baseScale * pop;
            image.color = new Color(darkness, darkness, darkness, 1f);

            yield return null;
        }

        // Tam ortada sprite değişir
        image.sprite = targetSprite;
        IsFaceUp = faceUpAfter;

        // 90 → 0 derece (açılma) 
        for (float t = 0; t < half; t += Time.deltaTime)
        {
            float n = Mathf.Clamp01(t / half);
            float e = flipEase.Evaluate(n);

            float y = Mathf.Lerp(90f, 0f, e);              // ✅ 180 değil 0
            float pop = Mathf.Lerp(popScale, 1f, e);
            float darkness = Mathf.Lerp(shadowDarkness, 1f, e);

            rt.localEulerAngles = new Vector3(0f, y, 0f); //EulerAngles: objenin derece cinsinden döndürme sistemi
                                                          //localEulerAngles: kendi parentına göre dönüş
            rt.localScale = Vector3.one * pop;
            image.color = new Color(darkness, darkness, darkness, 1f);

            yield return null;
        }


        // UI için temiz reset
        rt.localEulerAngles = Vector3.zero; //Vector3.zero yani kartın dönüşünü tamamen sıfırlıyor.
        rt.localScale = Vector3.one;
        image.color = Color.white;

        isFlipping = false;
        flipRoutine = null;
    }

    public void MatchAndDim()
    {
        IsMatched = true;
        button.interactable = false;

        IsFaceUp = true;
        image.sprite = frontSprite;

        // eşleşmiş kart biraz soluk kalsın
        image.color = new Color(0.6f, 0.6f, 0.6f, 1f);
    }
}
