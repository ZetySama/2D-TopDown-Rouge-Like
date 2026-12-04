using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI; // Butonlara eriþmek için gerekli

public class MultiPanelManager : MonoBehaviour
{
    // Bu minik sýnýf, Inspector'da 3'lü grup olarak görünecek
    [System.Serializable]
    public class PanelBaglantisi
    {
        public string aciklama; // Ýstersen "Ayarlar Butonu" gibi isim ver, karýþmasýn
        public Button tiklanacakButon;
        public GameObject acilacakPanel;
        public GameObject kapanacakPanel;
    }

    // Ýstediðin liste yapýsý burada
    // Inspector'da 'Connections' yazan yerin yanýndaki + tuþuna basarak çoðaltabilirsin
    public List<PanelBaglantisi> baglantilar;

    void Start()
    {
        // Listendeki her bir maddeyi tek tek geziyoruz
        foreach (var baglanti in baglantilar)
        {
            // Eðer butonu boþ býrakmadýysan, týklama olayýný ekle
            if (baglanti.tiklanacakButon != null)
            {
                // Lambda (=>) kullanarak her butona kendi görevini atýyoruz
                baglanti.tiklanacakButon.onClick.AddListener(() => ButonaBasildi(baglanti));
            }
        }
    }

    // Butona basýlýnca bu fonksiyon çalýþýr
    void ButonaBasildi(PanelBaglantisi baglanti)
    {
        // Açýlacak panel varsa aç
        if (baglanti.acilacakPanel != null)
        {
            baglanti.acilacakPanel.SetActive(true);
        }

        // Kapanacak panel varsa kapat
        if (baglanti.kapanacakPanel != null)
        {
            baglanti.kapanacakPanel.SetActive(false);
        }

        // Ses efekti çaldýrmak istersen buraya ekleyebilirsin:
        // UiInteractionSoundsManager.Instance.PlaySound(InteractionSoundType.Click);
    }
}