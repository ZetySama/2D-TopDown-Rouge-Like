using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;
// ----------------------

public class CameraController : Singleton<CameraController>
{
    // HATA DÜZELTMESÝ 1: Eski tip (VirtualCamera) yerine yeni tipi kullanýyoruz
    private CinemachineCamera cinemachineVirtualCamera;

    public void SetPlayerCameraFollow()
    {
        // YENÝ FONKSÝYON: Unity'nin önerdiði þekilde
        cinemachineVirtualCamera = FindFirstObjectByType<CinemachineCamera>();

        if (cinemachineVirtualCamera != null && PlayerController.Instance != null)
        {
            cinemachineVirtualCamera.Follow = PlayerController.Instance.transform;
        }
    }
}