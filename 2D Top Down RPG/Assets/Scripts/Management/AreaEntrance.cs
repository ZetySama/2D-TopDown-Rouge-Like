using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AreaEntrance : MonoBehaviour
{
    [SerializeField] private string transitionName;

    private void Start()
    {
        // Eðer SceneManagement'taki isim, benim ismimle eþleþiyorsa...
        if (transitionName == SceneManagement.Instance.SceneTransitionName)
        {
            // Player'ý bul ve benim olduðum yere ýþýnla
            PlayerController.Instance.transform.position = this.transform.position;

            // Kameranýn Player'ý takip etmeye baþlamasýný saðla
            CameraController.Instance.SetPlayerCameraFollow();

            // Sahneye girince ekraný aydýnlat
            UIFade.Instance.FadeToClear();
            // --------------------------
        }
    }
}