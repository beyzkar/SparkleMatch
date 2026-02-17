//bu kod sayesinden sunucudan oyun ayarlarını alırız. (diff, rows, cols)
/*
bu kodun ana mantığı:
URL oluşturmak 
HTTP isteğini atmak
cevabı beklemek (coroutine)
sonucu GameManager'a bildirmek 

config: bir sistemin nasıl çalışacağını belirleyen ayarlar
GameManager: gelen config ile oyunu kurmak, hata olunca kullanıcıya göstermek-retry yapmak, oyunun akılını yönetmek
*/

using System;
using System.Collections;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;


//IEnumerator: unityde internet istekleri beklemeli (asenkron çalışır). İşlemleri parça parça çalıştırmamızı sağlayan yapı.

[Serializable] //bu class jsondan veri alabilir. (unity'nin JsonUtility sistemi çalışabilmesi için classın SERIALIZABLE olması gerekir)
public class GameConfigResponse //json verisini bu classa dönüştürüyoruz.
{
    public string difficulty;
    public int rows;
    public int cols;
}
[Serializable]
public class GameCardResponse
{
    public string difficulty;
    public List<string> cards;
}
[Serializable]
public class LeaderBoardEntry
{
    public string name;
    public float timeSeconds;
}
[Serializable]
public class LeaderBoardResponse
{
    public string difficulty;
    public List<LeaderBoardEntry> entries;
}
[Serializable]
public class PostScoreBody
{
    public string difficulty;
    public string name;
    public float timeSeconds;
}
    
public class ApiClient : MonoBehaviour //MonoBehaviour olduğu için bir GameObjecte eklenebilir ve bu sayede coroutine çalıştırabilir.)
//coroutine: bekleyerek çalışan fonksiyondur.
{
    [SerializeField] private string baseUrl = "http://192.168.1.88:3000";

    /*
    SerializeField: private olmasına rağmen Unity Inspector'da görünmesini sağlar
    */

    public IEnumerator GetConfig(Difficulty difficulty, Action<GameConfigResponse> onOk, Action<string> onFail)
    {
        /*IEnumerator bi coroutine, internet istekleri beklemeli olduğu için YIELD RETURN kullanmamız gerekir
        Action<GameConfigResponse> onOk, Action<string> onFail): bu callback fonksiyonu.  Eğer API'den veri başarıyla gelirse ne yapılacağını burada söylüyoruz (onOk kısmı için). 
        Action: parametre alan ama geriye değer döndürmeyen fonksyion tipi, bir fonksiyonu parametre olarak başka bir fonksiyona gönderiyoruz.
        Bütün action parametreleri void döner.  (parametre alabilir ama asla değer döndürmez.peki)
        Action en basit tanım: ben sana fonksiyonu verdim,sen zamanı gelince onu çalıştır
        */
        string url = $"{baseUrl}/game/config?difficulty={difficulty}";
        //URL'nin oluşturulduğu kısım {difficulty} URL içerisindeki zorluk derecesini verir, easy yazarsak easy, medium verrirsek meedium gelir
        //difficulty değişkeninin içindeki değerleri buraya koyar çünkü C# string interpolation kullanıyoruz
        //Interpolation: bilinen değerlerden bilinmeyeni tahmin etme yöntemidir

        using (UnityWebRequest req = UnityWebRequest.Get(url))
        //kodun bu kısmı belirtilen URL'ye HTTP isteği hazırlıyor, server'a bağlanmak içiin request oluşturuyor
        //using: iş bitince otomatik temizler. 
        {
            req.timeout = 10; //10 saniye içinde cevap gelmezse hata ver 
            yield return req.SendWebRequest(); //isteği gönder ve cevap gelene kadar bekle

            if (req.result != UnityWebRequest.Result.Success)
            {
                onFail?.Invoke(req.error); //onFail'in tuttuğu fonksiyonu çalıştırır ve içine hata mesajını parametre olarak gönderir
                //Invoke: bir delegate'i çalıştırmak
                //delegate: C#'ta bir fonskiyonu referans olarak tutabilen tiptir
                // ?. : null conditional operator, eğer onFail null değilse, içinde tuttuğu fonksiyonu çalıştırır
                yield break; //coroutine'u sonlandırır
            }

            var json = req.downloadHandler.text;
            GameConfigResponse data = JsonUtility.FromJson<GameConfigResponse>(json);
            //json gelen verileri GameConfigResponse nesnersine çevirir.
            /*
            {"difficulty":"Easy","rows":2,"cols":2} yani json dosyası bu şekildeyken bu satır sayesinde şu şekilde oluyor;
                data.difficulty
                data.rows
                data.cols


            */
            onOk?.Invoke(data); //onOk'in tuttuğu fonksiyonu çalıştırır ve içine data nesnesini parametre olarak gönderir
        }
    }
    
    public IEnumerator GetPuzzle(Difficulty difficulty, Action<GameCardResponse> onOk, Action<string> onFail)
   //BASIC AÇIKLAMA: bir oyunum var ve kartları kendim üretmiyorum, uzaktaki kutudan istiyorum. (git internetten kartları al ve bana getir)
    {
        string diff = difficulty.ToString().ToLower();
        string url = $"{baseUrl}/game/cards?difficulty={diff}";
        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.timeout = 10;
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success)
            {
                string detail =
                    $"UnityWebRequest FAIL\n" +
                    $"url: {url}\n" +
                    $"result: {req.result}\n" +
                    $"error: {req.error}\n" +
                    $"code: {req.responseCode}\n" +
                    $"body: {req.downloadHandler?.text}";
                Debug.LogError(detail);
                onFail?.Invoke(detail);
                yield break;
            }

            var json = req.downloadHandler.text;
            GameCardResponse data = JsonUtility.FromJson<GameCardResponse>(json);
            onOk?.Invoke(data); //onOk'in tuttuğu fonksiyonu çalıştırır ve içine data nesnesini parametre olarak gönderir
        }
    }

    public IEnumerator GetLeaderBoard(Difficulty difficulty, Action<LeaderBoardResponse> onOk, Action<string> onFail)
    {
        string url=$"{baseUrl}/game/leaderboard?difficulty={difficulty}";
        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.timeout = 10;
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success)
            {
                onFail?.Invoke(req.error); 
                yield break;
            }
            var json = req.downloadHandler.text;
            LeaderBoardResponse data = JsonUtility.FromJson<LeaderBoardResponse>(json);
            onOk?.Invoke(data);
        }
    }
    public IEnumerator PostScore(Difficulty difficulty, string playerName, float timeSeconds, Action onOk, Action<string> onFail)
    {
        string url = $"{baseUrl}/game/score"; // backend endpointine göre değiştir

        var body = new PostScoreBody
        {
            difficulty = difficulty.ToString(),
            name = playerName,
            timeSeconds = timeSeconds
        };

        string json = JsonUtility.ToJson(body);
        byte[] raw = Encoding.UTF8.GetBytes(json);

        using (UnityWebRequest req = new UnityWebRequest(url, "POST"))
        {
            req.uploadHandler = new UploadHandlerRaw(raw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = 10;

            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
            {
                onFail?.Invoke(req.error);
                yield break;
            }

            onOk?.Invoke();
        }
    }
}


