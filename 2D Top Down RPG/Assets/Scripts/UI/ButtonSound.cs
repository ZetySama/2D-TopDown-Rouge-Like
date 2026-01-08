using UnityEngine;
using UnityEngine.EventSystems; // UI olaylarý (Týklama, Üzerine gelme) için gerekli

// Bu scripti eklediðin objeye otomatik olarak AudioSource ekler
[RequireComponent(typeof(AudioSource))]
public class UIButtonAudio : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler
{
    [Header("Ses Ayarlarý")]
    public AudioClip hoverSound;    // Üstüne gelince çalacak ses
    public AudioClip clickSound;    // Týklayýnca çalacak ses

    private AudioSource _audioSource; // Kod içinde kullanacaðýmýz referans

    void Awake()
    {
        // 1. AudioSource bileþenini otomatik olarak al
        _audioSource = GetComponent<AudioSource>();

        // 2. "IgnoreListenerPause" özelliðini aç (Script 1'den gelen özellik)
        // Bu sayede Time.timeScale = 0 olsa bile (Oyun dursa bile) buton sesleri çalar.
        _audioSource.ignoreListenerPause = true;

        // Ekstra: Oyun baþlar baþlamaz "çýt" diye ses çýkmasýný engellemek için
        _audioSource.playOnAwake = false;
    }

    // Fare butonun üzerine geldiðinde çalýþýr (Script 2'den gelen özellik)
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (hoverSound != null)
        {
            _audioSource.PlayOneShot(hoverSound);
        }
    }

    // Butona týklandýðýnda çalýþýr (Script 2'den gelen özellik)
    public void OnPointerDown(PointerEventData eventData)
    {
        if (clickSound != null)
        {
            _audioSource.PlayOneShot(clickSound);
        }
    }
}