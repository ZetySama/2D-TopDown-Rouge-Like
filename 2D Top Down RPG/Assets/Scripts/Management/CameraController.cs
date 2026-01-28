using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine; // <-- ÝÞTE KRÝTÝK DÜZELTME BURASI

public class CameraController : Singleton<CameraController>
{
    // Eski 'CinemachineVirtualCamera' yerine 'CinemachineCamera' kullanýyoruz
    private CinemachineCamera cinemachineVirtualCamera;

    [Tooltip("Tüm sahnelerdeki kamera sarsýntý þiddeti (Gain) bu olacak.")]
    [SerializeField] private float globalShakeGain = 0.2f;

    public void SetPlayerCameraFollow()
    {
        StartCoroutine(SetCameraRoutine());
    }

    private IEnumerator SetCameraRoutine()
    {
        // 1. Sahnenin yüklenmesi için 0.1 saniye bekle
        yield return new WaitForSeconds(0.1f);

        // 2. Kamerayý bul (Yeni Tip ile)
        // FindObjectsInactive.Include sayesinde kamera kapalý olsa bile bulur.
        cinemachineVirtualCamera = FindFirstObjectByType<CinemachineCamera>(FindObjectsInactive.Include);

        // --- HATA KONTROLLERÝ ---
        if (PlayerController.Instance == null)
        {
            Debug.LogError("HATA: PlayerController bulunamadý! (Singleton hatasý)");
        }

        if (cinemachineVirtualCamera == null)
        {
            Debug.LogError("HATA: Sahnede 'CinemachineCamera' bulunamadý!");
        }
        // ------------------------

        // 3. Baðlantýyý kur
        if (cinemachineVirtualCamera != null && PlayerController.Instance != null)
        {
            // Takip hedefini ayarla
            cinemachineVirtualCamera.Follow = PlayerController.Instance.transform;

            // Sarsýntý ayarýný yap (Listener bileþeni varsa)
            var impulseListener = cinemachineVirtualCamera.GetComponent<CinemachineImpulseListener>();
            if (impulseListener != null)
            {
                impulseListener.Gain = globalShakeGain;
            }
        }
    }
}