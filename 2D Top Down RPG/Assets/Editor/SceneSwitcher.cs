using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;

public class QuickSceneMenu : EditorWindow
{
    // Üst menüde görünecek baþlýk
    [MenuItem("Oyun Sahneleri/Sahne Seçici Penceresi")]
    public static void ShowWindow()
    {
        // Pencereyi aç
        GetWindow<QuickSceneMenu>("Sahneler");
    }

    // Scroll (kaydýrma) pozisyonunu tutmak için
    Vector2 scrollPos;

    void OnGUI()
    {
        GUILayout.Label("Hýzlý Sahne Geçiþi", EditorStyles.boldLabel);
        GUILayout.Space(10);

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        // --- DEÐÝÞÝKLÝK BURADA ---
        // Sadece "Assets/Scenes" klasöründeki sahneleri ara
        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" });
        // -------------------------

        foreach (string guid in sceneGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string sceneName = Path.GetFileNameWithoutExtension(path);

            GUI.backgroundColor = Color.cyan;

            if (GUILayout.Button(sceneName, GUILayout.Height(30)))
            {
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    EditorSceneManager.OpenScene(path);
                }
            }

            GUILayout.Space(2);
        }

        EditorGUILayout.EndScrollView();
    }
}
