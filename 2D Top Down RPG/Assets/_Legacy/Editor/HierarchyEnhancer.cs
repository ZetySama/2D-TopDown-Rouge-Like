using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

// --- 1. B�L�M: H�YERAR��Y� ��ZEN ANA SINIF ---
[InitializeOnLoad]
public class HierarchyEnhancer
{
    // --- AYARLAR ---
    private static readonly Color LineColor = new Color(0.5f, 0.5f, 0.5f, 0.4f);
    private const int IndentWidth = 14;

    // --- BA�LANGI� ---    
    static HierarchyEnhancer()
    {
        EditorApplication.hierarchyWindowItemByEntityIdOnGUI += HandleHierarchyWindowItemOnGUI;
    }

    // --- H�YERAR�� ��Z�M D�NG�S� ---
    private static void HandleHierarchyWindowItemOnGUI(EntityId instanceID, Rect selectionRect)
    {
        GameObject obj = EditorUtility.EntityIdToObject(instanceID) as GameObject;
        if (obj == null) return;

        // 1. ��ZG�LER� ��Z (Tree Lines)
        if (obj.transform.parent != null)
        {
            DrawHierarchyLines(obj, selectionRect);
        }

        // 2. �KONLARI ��Z (Custom Icons)
        HierarchyIcon iconComponent = obj.GetComponent<HierarchyIcon>();
        if (iconComponent != null && !string.IsNullOrEmpty(iconComponent.iconName))
        {
            DrawCustomIcon(selectionRect, iconComponent);
        }
    }

    // --- �KON ��Z�M FONKS�YONU ---
    private static void DrawCustomIcon(Rect rect, HierarchyIcon iconData)
    {
        Rect iconRect = new Rect(rect.width + rect.x - 20, rect.y, 18, 18);
        GUIContent iconContent = EditorGUIUtility.IconContent(iconData.iconName);

        if (iconContent != null && iconContent.image != null)
        {
            Color originalColor = GUI.color;
            GUI.color = iconData.iconTint;
            GUI.Label(iconRect, iconContent);
            GUI.color = originalColor;
        }
    }

    // --- ��ZG� ��Z�M FONKS�YONU ---
    private static void DrawHierarchyLines(GameObject obj, Rect rect)
    {
        float offset = -IndentWidth;
        float lineLength = IndentWidth / 2f;

        if (obj.transform.childCount > 0) lineLength = 6f;

        Rect horizontalLine = new Rect(rect.x + offset, rect.y + (rect.height / 2f), lineLength, 1);
        EditorGUI.DrawRect(horizontalLine, LineColor);

        bool isLastChild = obj.transform.GetSiblingIndex() == obj.transform.parent.childCount - 1;
        float verticalHeight = isLastChild ? (rect.height / 2f) : rect.height;
        Rect verticalLine = new Rect(rect.x + offset, rect.y, 1, verticalHeight);
        EditorGUI.DrawRect(verticalLine, LineColor);

        Transform parent = obj.transform.parent;
        while (parent.parent != null)
        {
            offset -= IndentWidth;
            if (parent.GetSiblingIndex() != parent.parent.childCount - 1)
            {
                Rect grandLine = new Rect(rect.x + offset, rect.y, 1, rect.height);
                EditorGUI.DrawRect(grandLine, LineColor);
            }
            parent = parent.parent;
        }
    }

    // --- SA� TIK MEN�S� ---
    [MenuItem("GameObject/Style/Set Icon...", false, 0)]
    private static void OpenIconWindow(MenuCommand menuCommand)
    {
        GameObject go = menuCommand.context as GameObject;
        if (go != null)
        {
            IconPickerWindow.Show(go);
        }
    }
}

// --- 2. B�L�M: �KON SE��M PENCERES� (D�ZELT�LM�� L�STE �LE) ---
public class IconPickerWindow : EditorWindow
{
    private GameObject targetObject;
    private Vector2 scrollPos;

    // --- G�NCELLENM�� VE G�VENL� �KON L�STES� ---
    private readonly string[] iconNames = new string[]
    {
        // Temel
        "Folder Icon", "FolderEmpty Icon", "Favorite Icon", "Search Icon", "SettingsIcon", "_Help",
        // Renkli Etiketler
        "sv_label_0", "sv_label_1", "sv_label_2", "sv_label_3", "sv_label_4", "sv_label_5", "sv_label_6", "sv_label_7",
        // Oyun Objeleri
        "GameObject Icon", "GameManager Icon", "Camera Icon", "Light Icon", "DirectionalLight Icon",
        // Ses
        "AudioSource Icon", "AudioListener Icon", "AudioMixerController Icon",
        // UI (Aray�z)
        "Canvas Icon", "RectTransform Icon", "Button Icon", "Text Icon", "Image Icon", "RawImage Icon", "Slider Icon", "Scrollbar Icon", "Toggle Icon", "InputField Icon", "Dropdown Icon",
        // Fizik 2D/3D
        "Rigidbody Icon", "BoxCollider Icon", "SphereCollider Icon", "CapsuleCollider Icon", "MeshCollider Icon",
        "Rigidbody2D Icon", "BoxCollider2D Icon", "CircleCollider2D Icon", "EdgeCollider2D Icon",
        // G�rselle�tirme
        "MeshRenderer Icon", "SkinnedMeshRenderer Icon", "SpriteRenderer Icon", "ParticleSystem Icon", "TrailRenderer Icon", "LineRenderer Icon",
        // Animasyon
        "Animator Icon", "Animation Icon", "Avatar Icon",
        // Navigasyon & AI
        "NavMeshAgent Icon", "NavMeshObstacle Icon",
        // Sistem ve Kod
        "ScriptableObject Icon", "cs Script Icon", "AssemblyDefinitionAsset Icon", "EventSystem Icon", "StandaloneInputModule Icon",
        // Dosya Tipleri
        "SceneAsset Icon", "Prefab Icon", "Material Icon", "Texture Icon", "Shader Icon", "Font Icon", "TextAsset Icon",
        // Durumlar
        "console.infoicon", "console.warnicon", "console.erroricon"
    };

    public static void Show(GameObject target)
    {
        IconPickerWindow window = GetWindow<IconPickerWindow>(true, "Select Icon", true);
        window.targetObject = target;
        window.minSize = new Vector2(350, 600);
        window.ShowUtility();
    }

    private void OnGUI()
    {
        if (targetObject == null) { Close(); return; }

        GUILayout.Space(5);
        GUILayout.Label($"Set Icon for: {targetObject.name}", EditorStyles.boldLabel);
        GUILayout.Space(5);

        scrollPos = GUILayout.BeginScrollView(scrollPos);

        float width = position.width - 25;
        int columns = Mathf.FloorToInt(width / 45f);
        if (columns < 1) columns = 1;

        float buttonSize = width / columns;

        int index = 0;
        while (index < iconNames.Length)
        {
            GUILayout.BeginHorizontal();
            for (int i = 0; i < columns; i++)
            {
                if (index >= iconNames.Length) break;

                string iconName = iconNames[index];

                // �konu y�klemeyi dene
                GUIContent content = EditorGUIUtility.IconContent(iconName);

                // E�er ikon y�klenemezse yedek g�ster
                if (content == null || content.image == null)
                {
                    content = EditorGUIUtility.IconContent("_Help");
                }

                if (GUILayout.Button(content, GUILayout.Width(buttonSize), GUILayout.Height(buttonSize)))
                {
                    ApplyIcon(iconName);
                }
                index++;
            }
            GUILayout.EndHorizontal();
        }

        GUILayout.EndScrollView();

        GUILayout.Space(5);
        Color originalBg = GUI.backgroundColor;
        GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
        if (GUILayout.Button("Remove Icon", GUILayout.Height(30)))
        {
            RemoveIcon();
        }
        GUI.backgroundColor = originalBg;
        GUILayout.Space(5);
    }

    private void ApplyIcon(string iconName)
    {
        if (targetObject == null) return;

        HierarchyIcon iconComp = targetObject.GetComponent<HierarchyIcon>();
        if (iconComp == null) iconComp = targetObject.AddComponent<HierarchyIcon>();

        iconComp.iconName = iconName;

        EditorUtility.SetDirty(targetObject);
        Close();
    }

    private void RemoveIcon()
    {
        HierarchyIcon iconComp = targetObject.GetComponent<HierarchyIcon>();
        if (iconComp != null) DestroyImmediate(iconComp);
        EditorUtility.SetDirty(targetObject);
        Close();
    }
}