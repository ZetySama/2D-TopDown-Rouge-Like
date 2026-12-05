# MANUAL_STEPS — Bahadır'ın Elle Yapması Gerekenler

> Bahadır Unity Editor'de hiçbir şeyi elle ayarlamaz. Kurulumu AI, Unity MCP ve `Tools/Setup/...` menüleriyle yapar.
> Bu liste bilerek **kısa ve dürüst** tutulur; AI'nın yapamadığı iş yalnızca aşağıdakilerdir.
> Biçim: **numara · nerede · ne · kaç dakika**.

---

## 1. Tek seferlik / süreğen işler

| # | Nerede | Ne | Süre |
|---|---|---|---|
| 1 | Unity Editor | AI çalışırken Unity'yi **açık tut**. MCP for Unity penceresinde **Start Server** + **Session Active** yeşil kalsın. Play Mode'u kendiliğinden kapatma | 1 dk (oturum başı) |
| 2 | `.env` (repo kökü) | ElevenLabs anahtarı zaten orada. **Sohbete asla yapıştırma**, repoya commit etme (`.env` git'te yok, `.env.example` var) | 0 dk |
| 3 | Unity, `Tools/Audio/ElevenLabs Generator` (Faz 8) | Toplu üretimden önce **dry-run kredi tahminini** görüp "tamam" de. AI onay almadan toplu üretim başlatmaz | 2 dk |
| 4 | GitHub Desktop | **Her faz sonunda** AI'nın rapordaki önerilen commit mesajıyla commit et (push senin kararın). Faz öncesi temiz commit = geri dönüş noktası | 2 dk / faz |
| 5 | pixellab.ai (plan sayfası) | İstersen planı yükselt: trial'da ~20 üretim/gün ve tek iş sınırı var; sanat hızı doğrudan buna bağlı (bkz. `ASSET_REQUESTS.md` §2). İsteğe bağlı | 5 dk (opsiyonel) |
| 6 | Sohbet | Her faz sonunda "devam" de ve hissiyat geri bildirimini yaz (kısa: "shake fazla", "dash yavaş" gibi) | 2 dk / faz |

Sanat **sen üretmiyorsun**: PixelLab işini AI yapar. Sana yalnızca sonuca bakıp "olur / olmaz" demek kalır (Faz sonu testlerine dahil).

---

## 2. Faz sonu hissiyat testleri (şablon)

Her test: AI Play Mode'u hazır bırakır; sen **oynarsın**, madde madde ✅/❌ yazarsın. AI bunları otomatik doğrulayamaz.

**Genel hazırlık (her faz):** Unity'de test sahnesini aç (AI hangisini söyleyecek), **Play**'e bas, ~5 dk oyna.

### Faz 0 — Audit ve temizlik (~5 dk)
| # | Nerede | Ne | Süre |
|---|---|---|---|
| 0.1 | Unity, ana sahne | Play Mode'u aç; **eski oyun hâlâ çalışıyor mu** (hareket, kılıç, 2 düşman, sahne geçişi) | 3 dk |
| 0.2 | Unity Console | Kırmızı hata var mı (AI "0 error" dedi; göz at) | 1 dk |
| 0.3 | Sahne | Pembe (kırık materyal) görünen bir şey var mı | 1 dk |

### Faz 1 — Kılıç hissi (~10 dk)
Test odası, Play Mode. Her madde 1–2 dk.
| # | Nerede / nasıl | Ne kontrol edilir | Süre |
|---|---|---|---|
| 1.1 | Sol tık spam | **Vuruş tatmin edici mi?** hitstop + flaş + knockback birlikte "ağırlık" veriyor mu | 2 dk |
| 1.2 | 3'lü kombo | Üçüncü (ağır) vuruş belirgin farklı mı; ritim akıcı mı | 2 dk |
| 1.3 | Kamera | **Shake fazla mı / az mı?** (Ayar: `FeelSettings` — AI'ya "azalt/artır" de) | 1 dk |
| 1.4 | Dash (Space) | **i-frame hissediliyor mu**; düşman içinden geçerken hasar yok mu; ghost trail okunuyor mu | 2 dk |
| 1.5 | Input buffer | Saldırı/dash'e vuruş bitmeden basınca **kaçırıyor mu** (~0.15 sn tolerans) | 1 dk |
| 1.6 | Hasar al | Kırmızı vignette + sprite flaşı **rahatsız edici mi / yeterince net mi**; düşük can (<%25) algısı | 2 dk |
| 1.7 | Damage number | Okunaklı mı, istiflenme karışık mı; kritik farkı belli mi | 1 dk |
| 1.8 | Gamepad (varsa) | Hareket + nişan + saldırı + dash çalışıyor mu | 3 dk |
| 1.9 | Hareket | Hız ve ivme "tok" mu; duvara sürtünme sakız gibi mi | 1 dk |

### Faz 2 — Düşmanlar (~10 dk)
| # | Ne kontrol edilir | Süre |
|---|---|---|
| 2.1 | **Telegraph okunuyor mu** (saldırıdan önce ne geleceği anlaşılıyor mu); haksız ölüm var mı | 3 dk |
| 2.2 | Aynı anda çok düşman saldırıyor mu / adil mi (attack token) | 2 dk |
| 2.3 | Her düşman tipi ayrı hissettiriyor mu (koşucu, menzilli, tank, patlayıcı, çağırıcı) | 3 dk |
| 2.4 | Düşmanlar üst üste yığılıyor mu | 1 dk |
| 2.5 | Gerçek/placeholder sprite boyut ve duruş uyumlu mu | 1 dk |

### Faz 3 — Odalar ve Bölge 1 (~15 dk)
| # | Ne kontrol edilir | Süre |
|---|---|---|
| 3.1 | Baştan sona Bölge 1 oynanıyor mu (kapılar, ödül ikonları, geçişler) | 8 dk |
| 3.2 | Kapı kilitlenme / açılma anı net mi; "TEMİZLENDİ" ve slow-mo hoş mu | 2 dk |
| 3.3 | Orman atmosferi: ışık, god-ray, yaprak/ateş böceği; okunabilirlik (oyuncu/düşman/mermi arka plandan ayrılıyor mu) | 3 dk |
| 3.4 | Y-sort: ağaç/duvar arkasında doğru sıralama, yarı saydamlık | 2 dk |

### Faz 4 — Boon, silahlar (~15 dk)
| # | Ne kontrol edilir | Süre |
|---|---|---|
| 4.1 | Kart seçim ekranı akışı (yavaşlama, stagger, hover tilt, seçim animasyonu) tatmin edici mi | 3 dk |
| 4.2 | Yay: ok hızı, şarj hissi, kite yapılabiliyor mu | 3 dk |
| 4.3 | Asa: seken orb ve gecikmeli patlama telegraph'ı okunuyor mu | 3 dk |
| 4.4 | 2–3 run'da **build çeşitliliği** hissediliyor mu; "bozuk güçlü" kombinasyon var mı | 5 dk |
| 4.5 | Aktif yetenekler (Q) ve shop/fountain/event odaları anlaşılır mı | 3 dk |

### Faz 5 — Boss ve diyalog (~15 dk)
| # | Ne kontrol edilir | Süre |
|---|---|---|
| 5.1 | Boss intro sinematiği: kamera zoom, letterbox, isim kartı, diyalog; **epik mi**, süresi uygun mu | 3 dk |
| 5.2 | Grumhal 3 faz: her saldırı telegraph'lı ve kaçılabilir mi; zorluk (ilk karşılaşma zor ama adil) | 8 dk |
| 5.3 | Tekrar karşılaşmada intro kısalıyor, "Atla" çalışıyor mu | 2 dk |
| 5.4 | Typewriter + blip hızı rahat mı; replik tonu (sert/küfürlü) beğeniliyor mu | 2 dk |

### Faz 6 — Meta ve Hub (~15 dk)
| # | Ne kontrol edilir | Süre |
|---|---|---|
| 6.1 | Ölüm → Hub → güçlenme → yeni run döngüsü; **ilerleme hissi var mı** | 8 dk |
| 6.2 | Sunak, silah rafı, Kodeks: gezinme (klavye + gamepad) ve satın alma hissi | 4 dk |
| 6.3 | Run özeti (count-up animasyonu) ve para dengesi | 3 dk |

### Faz 7 — Menüler ve kayıt (~15 dk)
| # | Ne kontrol edilir | Süre |
|---|---|---|
| 7.1 | Splash → Ana menü → Slot seçimi → yeni oyun akışı | 3 dk |
| 7.2 | Run'ı yarıda bırak (menüye dön + oyunu kapat) → "Devam Et" **tam kaldığın yerden** mi | 5 dk |
| 7.3 | Slot sil onayı ("SİL" yazdırma), yeniden adlandır | 2 dk |
| 7.4 | Ayarlar: ses sürgüleri, çözünürlük, tuş atama (rebinding) çalışıyor ve kayıtlı mı | 5 dk |
| 7.5 | Türkçe karakterler (ç ğ ı İ ö ş ü) hiçbir yerde kutu çıkarmıyor mu | 2 dk |

### Faz 8 — Ses ve müzik (~20 dk) — *AI'nın doğrulayamadığı en büyük alan*
| # | Ne kontrol edilir | Süre |
|---|---|---|
| 8.1 | `Tools/Audio/Sound Test`: kategori kategori dinle; kötü/rahatsız edici klipleri işaretle | 10 dk |
| 8.2 | Boss/NPC seslendirme tonu karaktere uyuyor mu (sert, derin); beğenilmeyen satırları yaz, yeniden üretilsin | 5 dk |
| 8.3 | Mix: müzik/SFX/ses dengesi; boss diyaloğunda ducking; keşif↔combat müzik geçişi | 5 dk |

### Faz 9 — Diğer bölgeler ve son (~30 dk)
| # | Ne kontrol edilir | Süre |
|---|---|---|
| 9.1 | Bölge 2, 3 ve Taht Salonu temaları ayırt ediliyor, 2D ışık işe yarıyor mu | 10 dk |
| 9.2 | Her boss'un tekil kimliği ve zorluğu; Morvane + Lanet Seviyeleri | 15 dk |
| 9.3 | True Ending koşulları ve sinematik/credits akışı | 5 dk |

### Faz 10 — Denge, performans, build (~30 dk)
| # | Ne kontrol edilir | Süre |
|---|---|---|
| 10.1 | Windows build'i çalıştır: açılış, menü, 1 tam run; konsol/log hatası | 10 dk |
| 10.2 | **Akıcılık:** 40+ düşman + yoğun mermide kasma var mı (kendi PC'nde) | 5 dk |
| 10.3 | Erişilebilirlik ayarları (shake %, flaş azaltma, vignette) çalışıyor mu | 5 dk |
| 10.4 | Genel denge: 8–15 run'da ilerleme hissi; "çok kolay / çok zor" notu | uzun (çok run) |

---

## 3. Bilinen sınırlamalar (AI doğrulayamaz)

| # | Konu | Neden | Senin rolün |
|---|---|---|---|
| 1 | **Oyun hissi** (vuruş tatmini, shake, kamera, dash, zorluk) | Oynayıp hissedemez; yalnız sayısal değerleri ve testleri doğrular | Faz sonu listelerini oyna, kısa geri bildirim yaz |
| 2 | **Ses zevki** (SFX, ses tonu, miks) | Dinleyemez; yalnız teknik kontrol (clip, LUFS) yapar | Faz 8 dinleme testi |
| 3 | **Müzik lisansı** | Mevcut müzikler (Title Theme, Definitely Our Town, Goblins_*) 3. parti; lisansı belirsiz. ElevenLabs Music hesapta yoksa yerine geçecek müzik de belirsiz | Mevcut müziklerin lisansını doğrula veya yenisini seç; yayın öncesi karar ver |
| 4 | **Sanat tutarlılığı ve beğeni** | PixelLab çıktısını teknik kontrol eder, "güzel mi" yargısı sana ait | Gelen sanatı ekranda gör, olur/olmaz de |
| 5 | **PixelLab hızı** | Trial: ~20 üretim/gün, tek iş; müzik/SFX üretimi planda yok | İstersen plan yükselt (§1 madde 5) |
| 6 | **Gerçek donanımda performans** | Yalnız kendi ortamında ölçer | Faz 10'da build'i kendi PC'nde dene |
| 7 | **Gamepad / farklı klavye düzeni** | Fiziksel cihazı yok | Elindeki cihazla Faz 1 ve 7'de dene |
| 8 | **Steam/mağaza işleri** (hesap, sayfa, lisans, yaş derecelendirme) | Kapsam dışı ve hesap gerektirir | Yayın kararı verirsen ayrıca planlanır |
| 9 | **Metin kalitesi** (Türkçe replik tonu, esprili/küfürlü sertlik) | Zevk meselesi | Faz 5 ve 6'da replikleri oku, beğenmediğini yaz |

## Güncel notlar (2026-12-04, otonom çalışma gecesi)
1. **Silinemeyen gereksiz dosyalar** (güvenlik kuralı nedeniyle ajan silemedi; Unity Project penceresinde seçip Delete, ~1 dk): `Assets/_Recovery/`, `Assets/_Legacy/RootLoose/GİF.gif` (16 MB), `Assets/TextMesh Pro/Examples & Extras/`, `Assets/_Legacy/Scripts/Player/{InputSystem_Actions,Player Controllers,Player Controlls}.cs` (+ .meta). Hiçbiri yeni kod tarafından kullanılmıyor.
2. **Oynanış testi için**: Unity'de `Assets/_Project/Scenes/Run.unity` (varsa) veya `Test_Waves.unity` / `Test_Combat.unity` aç → Play. Kontroller: WASD hareket, fare nişan, Sol tık kılıç kombosu, Sağ tık dönen savuruş, Space dash, Q yetenek, E etkileşim.
3. **Odak notu**: Unity arka plandayken Play Mode ilerlemez; ajan testleri `EditorApplication.Step()` ile kare kare yapar. Gerçek his testi (vuruş hissi, shake, hitstop süresi) senin oynamanla doğrulanır.
4. **PixelLab bütçesi**: günlük ~20 üretim (gece +5). Düşman/boss sprite'ları günlere yayılarak üretiliyor; plan yükseltmesi süreci hızlandırır.
5. **ElevenLabs**: free plan aylık 10.000 kredi; müzik endpoint'i free planda kapalı → müzik için mevcut (lisansı belirsiz) parçalar geçici kullanılıyor.
