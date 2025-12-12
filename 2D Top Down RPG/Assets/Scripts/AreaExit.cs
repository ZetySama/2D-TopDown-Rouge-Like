using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement; // Sahne yükleme için gerekli

public class AreaExit : MonoBehaviour
{
    [SerializeField] private string sceneToLoad;
    [SerializeField] private string sceneTransitionName;

    // Geçiþten önce beklenecek süre (Fade süresine baðlý)
    [SerializeField] private float waitToLoadTime = 1f;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Çarpan obje Player mý?
        if (other.gameObject.GetComponent<PlayerController>())
        {
            // 1. Yöneticiye kapý adýný kaydet
            SceneManagement.Instance.SetTransitionName(sceneTransitionName);

            // 2. Ekraný karartma emri ver
            UIFade.Instance.FadeToBlack();

            // 3. Sahneyi yükleme coroutine'ini baþlat
            StartCoroutine(LoadSceneRoutine());
        }
    }

    // Yükleme iþlemini yöneten Coroutine
    private IEnumerator LoadSceneRoutine()
    {
        // Kararma süresi kadar bekle (Geri sayým yaparak bekleme)
        float timer = waitToLoadTime;
        while (timer > 0)
        {
            timer -= Time.deltaTime;
            yield return null;
        }

        // Bekleme bitti, sahneyi yükle
        SceneManager.LoadScene(sceneToLoad);
    }
}