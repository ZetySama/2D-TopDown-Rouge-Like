using UnityEngine;

public class DistanceBasedAudio : MonoBehaviour
{
    // Sesi çalacak olan "hoparlör" bileþeni
    public AudioSource audioSource;

    // --- DEÐÝÞÝKLÝK: Player deðiþkenini kaldýrdýk ---
    // public Transform player; // ARTIK GEREK YOK
    // ----------------------------------------------

    // Sesin duyulabileceði maksimum uzaklýk
    public float maxDistance = 5f;
    public float maxVolume = 1f;

    // Her frame'de çalýþýr
    void Update()
    {
        // --- YENÝ: Player'ý Singleton üzerinden bul ---
        // Eðer Player henüz oluþmadýysa veya sahne geçiþinde yok olduysa hata verme, bekle.
        if (PlayerController.Instance == null) return;

        // Player'ýn pozisyonunu Singleton Instance üzerinden al
        Vector3 playerPosition = PlayerController.Instance.transform.position;
        // -----------------------------------------------------

        // 1. Mesafe hesapla (Otomatik bulunan pozisyona göre)
        float distance = Vector3.Distance(playerPosition, transform.position);

        // 2. Ses seviyesini hesapla
        float volumePercent = 1f - (distance / maxDistance);

        // 3. Sesi uygula
        audioSource.volume = Mathf.Clamp01(volumePercent * maxVolume);
    }

    // Editörde etki alanýný görmek için
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.white;
        Gizmos.DrawWireSphere(transform.position, maxDistance);
    }
}