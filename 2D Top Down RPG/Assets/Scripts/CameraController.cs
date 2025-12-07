using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine; // Kütüphane

public class CameraController : Singleton<CameraController>
{
    private CinemachineCamera cinemachineVirtualCamera;

    // --- YENÝ AYAR ---
    [Tooltip("Tüm sahnelerdeki kamera sarsýntý þiddeti (Gain) bu olacak.")]
    [SerializeField] private float globalShakeGain = 0.2f;
    // ----------------

    public void SetPlayerCameraFollow()
    {
        // 1. Yeni sahnedeki kamerayý bul
        cinemachineVirtualCamera = FindFirstObjectByType<CinemachineCamera>();

        if (cinemachineVirtualCamera != null && PlayerController.Instance != null)
        {
            // 2. Kamerayý oyuncuya kilitle (Eski kodun)
            cinemachineVirtualCamera.Follow = PlayerController.Instance.transform;

            // --- YENÝ KOD: GAIN AYARINI ZORLA ---
            // Kameranýn üzerindeki 'Impulse Listener' bileþenini bul
            var impulseListener = cinemachineVirtualCamera.GetComponent<CinemachineImpulseListener>();

            if (impulseListener != null)
            {
                // Gain deðerini bizim belirlediðimiz deðere eþitle
                impulseListener.Gain = globalShakeGain;
            }
            // -------------------------------------
        }
    }
}