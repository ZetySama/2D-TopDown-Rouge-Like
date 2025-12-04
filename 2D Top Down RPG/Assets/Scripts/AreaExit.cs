using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement; // Sahne yükleme için gerekli

public class AreaExit : MonoBehaviour
{
    [Tooltip("Yüklenecek olan sahnenin tam adý (Örn: 'Scene2')")]
    [SerializeField] private string sceneToLoad;

    [Tooltip("Bu kapýnýn kimliði (Örn: 'KoydenOrmanaGiris')")]
    [SerializeField] private string sceneTransitionName;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Çarpan obje Player mý?
        if (other.gameObject.GetComponent<PlayerController>())
        {
            // 1. Yöneticiye kapý adýný kaydet
            SceneManagement.Instance.SetTransitionName(sceneTransitionName);

            // 2. Sahneyi yükle
            SceneManager.LoadScene(sceneToLoad);
        }
    }
}