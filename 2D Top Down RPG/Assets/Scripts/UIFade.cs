using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Singleton<UIFade> olduðu için kalýcýdýr ve sahne geçiþinde yok olmaz.
public class UIFade : Singleton<UIFade>
{
    [SerializeField] private Image fadeScreen;
    [SerializeField] private float fadeSpeed = 1f;

    private IEnumerator fadeRoutine;

    // Ekraný karartan fonksiyon (Hedef Alfa: 1)
    public void FadeToBlack()
    {
        // Eðer mevcut bir Coroutine varsa durdur
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
        }

        // Yeni Coroutine'i baþlat
        fadeRoutine = FadeRoutine(1); // Hedef alfa 1 (Siyah)
        StartCoroutine(fadeRoutine);
    }

    // Ekraný açan/temizleyen fonksiyon (Hedef Alfa: 0)
    public void FadeToClear()
    {
        // Eðer mevcut bir Coroutine varsa durdur
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
        }

        // Yeni Coroutine'i baþlat
        fadeRoutine = FadeRoutine(0); // Hedef alfa 0 (Þeffaf)
        StartCoroutine(fadeRoutine);
    }

    // Geçiþi yumuþakça yöneten Coroutine
    private IEnumerator FadeRoutine(float targetAlpha)
    {
        // Hedef Alfa deðerine ulaþana kadar döngüde kal
        while (!Mathf.Approximately(fadeScreen.color.a, targetAlpha))
        {
            // Alfa deðerini yavaþça hedefe doðru hareket ettir
            float alpha = Mathf.MoveTowards(fadeScreen.color.a, targetAlpha, fadeSpeed * Time.deltaTime);

            // Yeni rengi uygula (R/G/B ayný kalýr, sadece Alfa deðiþir)
            fadeScreen.color = new Color(fadeScreen.color.r, fadeScreen.color.g, fadeScreen.color.b, alpha);

            yield return null;
        }
    }
}