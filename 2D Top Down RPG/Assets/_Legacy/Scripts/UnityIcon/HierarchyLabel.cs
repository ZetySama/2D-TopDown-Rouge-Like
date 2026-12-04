using UnityEngine;

// Bu script sadece hangi ikonun seçildiðini hafýzada tutar.
public class HierarchyIcon : MonoBehaviour
{
    // Unity'nin dahili ikon ismini tutar (Örn: "Folder Icon", "AudioSource Icon")
    public string iconName = "Folder Icon";

    // Ýkonun rengini deðiþtirmek istersen (Opsiyonel)
    public Color iconTint = Color.white;
}