using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable] //unity'nin bu sınıfı JSON'a çevirip kaydedebilmesi için gerekli 
public class ScoreEntry
{
    public string name;
    public float timeSeconds;

    public ScoreEntry(string name, float timeSeconds) //constructor 
    {
        this.name = name; // this.name: bu classın içindeki değişken, parametre karışmasın diye this kullanıyoruz
        this.timeSeconds = timeSeconds;
    }
}

[Serializable]
public class ScoreboardData
{
    public List<ScoreEntry> entries = new List<ScoreEntry>();
}
//unity'nin JsonUtility sistemi tek başına List'i serialize edemz o yüzden listeyi bir classın içine koyuyoruz.

public static class ScoreManager  //oyun boyunca tek bir skor sistmei olsun, instance oluşturma 
{
    private const int MAX_ENTRIES = 5;

    private static string Key(Difficulty difficulty) => $"SCORE_{difficulty}";

    public static List<ScoreEntry> Load(Difficulty difficulty) //load metodu kayıtları skorları yükler
    {
        string json = PlayerPrefs.GetString(Key(difficulty), "");
        if (string.IsNullOrEmpty(json))
            return new List<ScoreEntry>();

        try
        {
            var data = JsonUtility.FromJson<ScoreboardData>(json);
            return data?.entries ?? new List<ScoreEntry>();
            /*
            yukarıdaki satır şu anlama gelir 
            data nul değilse entries döndür
            null ise boş liste döndür
            ?. → null kontrolü
            ?? → null ise sağ tarafı kullan
            */

        }
        catch
        {
            return new List<ScoreEntry>(); //JSON bozuksa hata vermesin diye güvenlik koyduk
        }
    }

    public static void Save(Difficulty difficulty, List<ScoreEntry> entries)
    {
        var data = new ScoreboardData { entries = entries }; //JSON formatına uygun hale getiriyoruz
        string json = JsonUtility.ToJson(data); //objeyi JSON stringine çeviriyoruz
        PlayerPrefs.SetString(Key(difficulty), json);
        PlayerPrefs.Save();
    }

    public static List<ScoreEntry> Add(Difficulty difficulty, string playerName, float timeSeconds)
    {
        if (string.IsNullOrWhiteSpace(playerName))
            playerName = "Anonymous"; //oyuncu adı boş girilirse default olarak bu değeri atar
        playerName = playerName.Trim(); //Trim metodu string metodudur, stringin başındaki ve soaundaki boşlukları siler

        var entries = Load(difficulty);
        entries.Add(new ScoreEntry(playerName, timeSeconds));

        // Süre küçük olan daha iyi 
        entries = entries
            .OrderBy(e => e.timeSeconds) // süreyi küçükten büyüğe sırala
            .Take(MAX_ENTRIES) // ilk 5'i al 
            .ToList(); //listeye çevir

        Save(difficulty, entries);
        return entries;
    }

    public static string FormatTime(float seconds) //saniyeyi dakika:saniye formatına çevirir
    {
        if (seconds < 0) seconds = 0;
        int minutes = (int)(seconds / 60f);
        float sec = seconds - minutes * 60f;
        return $"{minutes:00}:{sec:00.00}";
    }

    public static string BuildBoardText(Difficulty difficulty) //skor tablosunu TEXT olarak düzenler
    {
        var entries = Load(difficulty);

        if (entries.Count == 0)
            return "No Score Yet.";

        string title = difficulty switch //zorluğa göre TOP 5 üretir 
        {
            Difficulty.Easy => "Easy - Top 5",
            Difficulty.Medium => "Medium - Top 5",
            Difficulty.Hard => "Hard - Top 5",
            _ => "Top 5"
        };

        string result = title + "\n"; //yukarıdaki başlıklardan birini getirir
        for (int i = 0; i < entries.Count; i++)
        {
            result += $"{i + 1}. {entries[i].name} - {FormatTime(entries[i].timeSeconds)}\n";
            //result += biriktirirerek yazma işlemi
            //$"" (string interpolation) değişkenleri string içine yazmayı sağlar)
        }
        return result;
    }
}