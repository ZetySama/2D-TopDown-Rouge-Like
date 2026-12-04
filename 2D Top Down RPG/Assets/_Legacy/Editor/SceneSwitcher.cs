using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
using System.Collections.Generic;

public class QuickSceneMenu : EditorWindow
{
    // --- AYARLAR ---
    private Vector2 scrollPos;
    private List<string> scenePaths = new List<string>();

    // Profesyonel Renk Paleti (Pastel/Modern Tonlar)
    private readonly Color[] sceneColors = new Color[]
    {
        new Color(0.2f, 0.6f, 0.8f), // Mavi
        new Color(0.8f, 0.4f, 0.4f), // Kýrmýzýmsý
        new Color(0.3f, 0.7f, 0.5f), // Yeþil
        new Color(0.7f, 0.5f, 0.8f), // Mor
        new Color(0.9f, 0.6f, 0.3f), // Turuncu
        new Color(0.3f, 0.6f, 0.6f)  // Turkuaz
    };

    [MenuItem("Oyun Sahneleri/Sahne Seçici (Pro)")]
    public static void ShowWindow()
    {
        QuickSceneMenu window = GetWindow<QuickSceneMenu>("Scenes");
        window.minSize = new Vector2(250, 300);
    }

    // Pencere açýldýðýnda veya odaklandýðýnda listeyi güncelle (Performans için)
    private void OnEnable()
    {
        RefreshSceneList();
    }

    private void OnFocus()
    {
        RefreshSceneList();
    }

    private void RefreshSceneList()
    {
        scenePaths.Clear();
        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/_Project/Scenes", "Assets/_Legacy/Scenes" });
        foreach (string guid in sceneGuids)
        {
            scenePaths.Add(AssetDatabase.GUIDToAssetPath(guid));
        }
    }

    void OnGUI()
    {
        // --- BAÞLIK ALANI ---
        GUILayout.Space(10);
        EditorGUILayout.BeginHorizontal();
        GUILayout.Label("  QUICK SCENE MANAGER", GetHeaderStyle());
        if (GUILayout.Button(EditorGUIUtility.IconContent("Refresh"), GUILayout.Width(30), GUILayout.Height(25)))
        {
            RefreshSceneList();
        }
        EditorGUILayout.EndHorizontal();

        // Ayýrýcý Çizgi
        Rect lineRect = EditorGUILayout.GetControlRect(false, 2);
        EditorGUI.DrawRect(lineRect, new Color(0.5f, 0.5f, 0.5f, 0.5f));
        GUILayout.Space(10);

        // --- SCROLL ALANI ---
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        for (int i = 0; i < scenePaths.Count; i++)
        {
            string path = scenePaths[i];
            string sceneName = Path.GetFileNameWithoutExtension(path);

            // Sýraya göre renk seçimi (Döngüsel)
            Color baseColor = sceneColors[i % sceneColors.Length];

            DrawSceneButton(sceneName, path, baseColor);
            GUILayout.Space(5); // Butonlar arasý boþluk
        }

        if (scenePaths.Count == 0)
        {
            EditorGUILayout.HelpBox("Assets/Scenes klasöründe sahne bulunamadý!", MessageType.Info);
        }

        EditorGUILayout.EndScrollView();
    }

    // --- ÖZEL BUTON ÇÝZÝM FONKSÝYONU ---
    private void DrawSceneButton(string name, string path, Color color)
    {
        // Buton Stilini Tanýmla
        GUIStyle btnStyle = new GUIStyle(GUI.skin.button);
        btnStyle.fontSize = 15;
        btnStyle.fontStyle = FontStyle.Bold;
        btnStyle.alignment = TextAnchor.MiddleLeft;
        btnStyle.fixedHeight = 50; // Buton yüksekliði (daha dolgun)
        btnStyle.normal.textColor = Color.white;
        btnStyle.hover.textColor = Color.white;

        // Butonun içine ikon ekle
        GUIContent content = new GUIContent($"  {name}", EditorGUIUtility.IconContent("SceneAsset Icon").image);

        // Rengi ayarla
        Color originalColor = GUI.backgroundColor;
        GUI.backgroundColor = color; // Arka plan rengini deðiþtir

        // Butonu çiz
        if (GUILayout.Button(content, btnStyle))
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(path);
            }
        }

        // Rengi eski haline getir (Diðer UI elementleri bozulmasýn diye)
        GUI.backgroundColor = originalColor;
    }

    // --- BAÞLIK STÝLÝ ---
    private GUIStyle GetHeaderStyle()
    {
        GUIStyle style = new GUIStyle(EditorStyles.boldLabel);
        style.fontSize = 18;
        style.normal.textColor = new Color(0.9f, 0.9f, 0.9f);
        style.alignment = TextAnchor.MiddleLeft;
        return style;
    }
}