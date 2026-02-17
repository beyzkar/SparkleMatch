using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public class SpriteListExporter : EditorWindow
{
    // Burayı senin klasörüne göre ayarlıyoruz:
    // Project penceresinde "Assets/" sonrası yol.
    private const string CardsFolderPath = "Assets/Sprites/CharacterTheme/Cards";

    [MenuItem("Tools/Export Sprite Names (from Cards folder)")]
    public static void ShowWindow()
    {
        GetWindow<SpriteListExporter>("Export Sprite Names");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Kart sprite isimlerini otomatik alır:", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(CardsFolderPath);

        GUILayout.Space(10);

        if (GUILayout.Button("Export to Assets/StreamingAssets/sprites.json"))
        {
            ExportFromFolder();
        }
    }

    private void ExportFromFolder()
    {
        if (!AssetDatabase.IsValidFolder(CardsFolderPath))
        {
            Debug.LogError("Klasör bulunamadı: " + CardsFolderPath);
            return;
        }

        // Klasördeki tüm Sprite assetlerini bul
        string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { CardsFolderPath });

        if (guids == null || guids.Length == 0)
        {
            Debug.LogError("Bu klasörde hiç Sprite bulunamadı: " + CardsFolderPath);
            return;
        }

        List<string> names = new List<string>();
        foreach (var guid in guids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sp != null) names.Add(sp.name);
        }

        //alfabetik olarak sıralanıyor
        names.Sort();

        var wrapper = new Wrapper { spriteNames = names };
        string json = JsonUtility.ToJson(wrapper, true);

        string dir = Path.Combine(Application.dataPath, "StreamingAssets");
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

        string path = Path.Combine(dir, "sprites.json");
        File.WriteAllText(path, json);

        AssetDatabase.Refresh();
        Debug.Log($"✅ sprites.json yazıldı. Toplam sprite: {names.Count} | Path: {path}");
    }

    [System.Serializable]
    private class Wrapper
    {
        public List<string> spriteNames;
    }
}
