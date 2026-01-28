using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// HATA BURADAYDI: "KnockBack" idi, "Knockback" olmal� (k���k 'b')
public class Knockback : MonoBehaviour
{
    // D��ar�dan okunabilen, ancak sadece bu script taraf�ndan ayarlanabilen bir �zellik (property).
    // Di�er script'ler (mesela PlayerMovement) bu objenin �u an geri tepme ya�ay�p ya�amad���n�
    // buradan kontrol edebilir.
    public bool gettingKnockedBack { get; private set; }

    [SerializeField] private float knockBackTime = .2f;

    private Rigidbody2D rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }


    public void GetKnockedBack(Transform damageSource, float knockBackThrust)
    {
        gettingKnockedBack = true;

        // Geri tepme y�n�n� ve kuvvetini hesapla
        // (Bizim Pozisyonumuz - Hasar Verenin Pozisyonu) = Hasar verenden uza�a do�ru bir y�n vekt�r�
        Vector2 difference = (transform.position - damageSource.position).normalized * knockBackThrust * rb.mass;

        // Anl�k bir kuvvet uygula (Impulse)
        rb.AddForce(difference, ForceMode2D.Impulse);

        // Geri tepmeyi durduracak olan Coroutine'i (zamanlay�c�y�) ba�lat
        StartCoroutine(KnockRoutine());
    }

    private IEnumerator KnockRoutine()
    {
        // Belirlenen 'knockBackTime' s�resi kadar (0.2 saniye) bekle
        yield return new WaitForSeconds(knockBackTime);

        // S�re dolunca, geri tepmeden kaynaklanan t�m h�z� s�f�rla (kaymay� durdur)
        rb.linearVelocity = Vector2.zero;

        // Durumu "geri tepmiyor" olarak g�ncelle
        gettingKnockedBack = false;
    }
}