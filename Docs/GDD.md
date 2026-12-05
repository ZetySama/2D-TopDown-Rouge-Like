# EmberWick — Game Design Document (GDD)

> Yaşayan doküman. Kaynak: `ROGUELITE_MASTER_BRIEF.md` (§1, §4–§7) + mevcut proje gerçekliği (`audit_code`, `audit_assets`).
> Kod/identifier İngilizce, oyun içi metin Türkçe (EN ikinci dil). Tüm sayılar **başlangıç değeridir**; ScriptableObject config'ten ayarlanır ve Faz 10'da dengelenir.
> Sürüm: 0.1 (taslak) — Tarih: 2026-12-04

---

## 1. Künye

| Alan | Değer |
|---|---|
| Çalışma adı | **EmberWick** (stüdyo: *EmberWick Games*) |
| Tür | 2D top-down pixel art action roguelite |
| Motor | Unity 6.5, URP 2D, Yeni Input System, Cinemachine 3 |
| Platform | PC (Windows), klavye+fare birincil, gamepad tam destek, Steam'e hazır |
| Run süresi | 25–40 dk (hedef ortalama 32 dk) |
| İlerleme hedefi | İlk run: Bölge 1–2'de ölüm. 8–15 run → final boss. %100 + True Ending: 20+ saat |
| Ton | Karanlık, sert, küstah; hafif/orta argo serbest; küfür boss/düşman ağzından, nefret söylemi/hakaret yok |
| Referanslar | Hades (oda/ödül, boon, hub, anlatı), Dead Cells (vuruş hissi, silah çeşitliliği), Enter the Gungeon / Soul Knight (top-down okunabilirlik) |
| Piksel standardı | PPU 16, Point filter, sıkıştırmasız (projenin mevcut baskın değeri) |

### 1.1 Oyun adı önerileri

| # | TR | EN | Not |
|---|---|---|---|
| 1 | **Sönmeyen Kor** | *Unquenched Ember* | Temayı (ölümsüz kıvılcım) en net anlatan |
| 2 | **Küllerin Gezgini** | *Ashen Wanderer* | Kahramana odaklı, Steam'de aranabilir |
| 3 | **Fitilin Dibi** | *Wick Below* | Kısa, merak uyandırır, stüdyo adıyla oynar |
| — | Çalışma adı | **EmberWick** | Stüdyo markası; oyun adı olarak da kalabilir |

### 1.2 Hikâye özeti

Aşmor Krallığı'nın tüm ateşleri **Zindan Lordu Morvane** tarafından söndürüldü. Morvane, krallığın canlı kalbini (**Zindanın Kalbi**) toprağın derinine mühürledi ve kendini taht salonunda ölümsüz ilan etti. Zindana düşen herkes ölür; ama **Kor Gezgini** ölmez.

Kor Gezgini: kapüşonlu bir göçebe; **koyu kızıl pelerin**, kenarlarında **kor-turuncu parlayan şeritler**. Göğsünde, ateşi söndürülen köyünden kalan tek kıvılcımı (Kor) taşır. Her ölümünde bu kıvılcım onu **kamp ateşinde** yeniden uyandırır, ama zindan her seferinde biraz daha öğrenir ve alay eder. Amaç: Morvane'i yenmek, sonra Kalbin Çekirdeği'ne inip mührü kırmak ve ateşi geri getirmek.

| Anlatı çizgisi | Detay |
|---|---|
| Kahraman | Konuşmaz (sessiz); sadece hub'da kısa iç sesli tepkiler, NPC'lere cevaplar seçim kartı olarak değil sabit |
| Ölüm gerekçesi | Kor, bedeni kamp ateşinde yeniden kurar; Kor Parçaları ölümden devralınan güçtür |
| Ana sır | Morvane da bir zamanlar bir Kor taşıyıcısıydı; Kalbin Çekirdeği onun yarım kalmış kurtuluşu |
| Sonlar | Normal son: Morvane düşer, ateş kısmen geri gelir (acı-tatlı). True Ending: Kalp serbest, ateş tamamen döner |

### 1.3 Bölge ve boss lore'u

| Yer / Boss | Lore (1 paragraf) |
|---|---|
| **Çürükorman** | Aşmor'un odunluk ormanıydı. Köklerin zindana inen ilk boğumu burada; ağaçlar kendi dallarını silah, kuytuları pusu yapmayı öğrendi. Gün ışığı huzmeleri hâlâ sızar ama yaprakların altında mantarlar, balçık ve sporlar insanı yutmayı bekler. Ateş böcekleri, Morvane'in söndüremediği tek şey; Kor Gezgini'ne yol gösterirler. |
| **Grumhal — Kabuk Kral** | Eski bir odun kralı; ormanı korumak için kendi bedenini ağaç kabuğuna gömdü ve Morvane'in lanetiyle kuduz bir bekçiye döndü. Kendini ormanın sahibi sanır; her ziyaretçiyi gübre olarak görür. Kibirlidir, mizahı kaba ve kinayelidir. Zayıf noktası: öfkelenince kendi kabuğuna çarpar. |
| **Batık Mahzenler** | Krallığın eski tahıl ve şarap mahzenleri; kökler taşı çatlattı, yer altı suyu tabana sızdı. Meşale ışığı dışında zifiri karanlık. Zindanın "bahçıvanları" olan iskeletler burada nöbet tutar; her adım su sesi ve kemik şıkırtısıdır. |
| **Vharok — Kemik Bekçisi** | Mahzen anahtarlarının bekçisi, kendi kaburgalarından kapı yapmış devasa bir iskelet. Görevini bin yıl sorgulamadan yerine getirdi, bu yüzden "geçemezsin" cümlesinden başka bir şey bilmez. Sahibinin emri onun tek inancıdır; kırılırsa boşluğa düşer. |
| **Kül Derinlikleri** | Zindanın yanan karnı: erimiş taş, kor nehirleri, kıpkırmızı havada uçuşan kül. Burada ateş söndürülmemiş, **çalınmış**; Morvane krallığın ateşini bu derinliklerde hapsetti. Sıcaklık nefes kesicidir ve bu yüzden Gezgin'in Kor'u burada daha parlak yanar. |
| **Seraphel — Kör Rahibe** | Aşmor'un son ateş rahibesi; Morvane'e karşı koyarken gözlerini ateşe kurban etti. Şimdi koku, ses ve ısıyla görür, korkuyu "kokusundan" tanır. Trajik ama merhametsiz: kurtuluşu başkalarını yakmakta buldu. |
| **Taht Salonu** | Zindanın en üstü ve aynı zamanda en dibi; kırık ayna gibi bir mekân. Siyah mermer, kırmızı halılar, söndürülmüş binlerce mum ve ortada boş bir taht. Burada her adım yankılanır; Morvane misafir bekler. |
| **Morvane — Zindan Lordu** | Eski bir Kor taşıyıcısı; ölüme yenik düşmemek için ateşi kendine kapattı ve bir daha ısınamadı. Gururlu, soğuk ve küstahtır; her şeyin sahibi olduğunu söylerken aslında yalnızdır. Faz 3'te maskesi düşer. |
| **Kalbin Çekirdeği** | Gizli bölge. Zindanın gerçek kalbinin attığı, duvarların nabız gibi attığı canlı bir mağara. Gezgin'in Kor'u burada kendi sesini duyar. |
| **Zindanın Kalbi** (true boss) | Morvane'in mühürlediği, krallığın atan kalbi; yarım bilinçli, kırık bir varlık. Düşman değil, **hapsedilmiş acı**. Yenilgisi bir ölüm değil, serbest bırakılıştır. |

---

## 2. Core Loop, Run Yapısı, Oda Akışı

### 2.1 Core loop

```mermaid
flowchart TD
    A[Hub: Kamp ateşi] --> B[Silah + aspekt seç]
    B --> C[Run başlat: Çürükorman]
    C --> D[Odaya gir, kapılar kilitlenir]
    D --> E[Dalgalar: telegraph ile spawn]
    E --> F{Hepsi öldü?}
    F -- hayır --> E
    F -- evet --> G[Slow-mo + TEMİZLENDİ]
    G --> H[Ödül belirir]
    H --> I[3 kart / silah / altın / şifa]
    I --> J[Kapı seç: ödül ikonu görünür]
    J --> K{Boss odası?}
    K -- hayır --> D
    K -- evet --> L[Boss intro + 3 faz]
    L --> M{Son bölge mi?}
    M -- hayır --> N[Sonraki bölge]
    N --> D
    M -- evet --> O[Zafer]
    L -- ölüm --> P[Run özeti: Kor Parçası]
    D -- ölüm --> P
    O --> P
    P --> Q[Hub: Sunak / Silah / Kodeks]
    Q --> A
```

### 2.2 Run yapısı

| Parametre | Değer |
|---|---|
| Bölge sayısı | 4 (Çürükorman, Batık Mahzenler, Kül Derinlikleri, Taht Salonu) + 1 gizli |
| Bölge başına oda | 6–8 (boss hariç), dallanan graf; son oda boss |
| Toplam oda/run | ~28–32 (Taht Salonu kısa: 3 oda + Morvane) |
| Ortalama oda süresi | 60–90 sn (combat), 20–40 sn (shop/fountain/event) |
| Kapı seçimi | Odada 1–3 çıkış; her kapıda ödül ikonu (kart, silah, altın, şifa, shop, event, elit) |
| Seed | Run seed'i kaydedilir; oda grafı, dalga kompozisyonu, loot, boon teklifleri seed'li RNG |
| Otomatik kayıt | Oda temizlendiğinde ve kapı seçilmeden önce |

### 2.3 Oda tipleri

| Tip | Sıklık (Bölge 1) | İçerik | Ödül |
|---|---|---|---|
| Combat | %50 | 2–3 dalga, 3–6 düşman | Boon kartı (3'lü) / altın / şifa |
| Elite | %10 (oda 3+) | 1 elit + 2–4 yardımcı | Nadir+ boon garantili + 40 altın |
| Treasure | %10 | Sandık: silah veya nadir boon (sandık, düşmansız veya tuzaklı) | Silah / Nadir boon |
| Shop | %8 | 3 ürün + 1 reroll | Altın harcama |
| Fountain | %8 | Çeşme: %35 maks can şifa (meta ile +) | Şifa |
| Event | %10 | Risk/ödül seçimi | Örn. "canın %20'si → Epik boon" |
| Mini-boss | %4 (Bölge 2+ garanti 1) | Güçlendirilmiş elit tek | Boss Kalbi parçası / boon |
| Boss | Bölge sonu | 3 fazlı boss | Boss Kalbi + silah açma + Kor |

### 2.4 Oda akışı

| # | Adım | Süre / Kural |
|---|---|---|
| 1 | Oyuncu girer, kapılar kilitlenir | Kilit animasyonu 0.4 s + SFX |
| 2 | Spawn telegraph: yerde parlayan halka | 0.8 s (elit 1.2 s); halka rengi düşman tipine göre |
| 3 | Dalga 1 → temizlendikten 1.2 s sonra Dalga 2 | Aynı anda max 3 saldıran (attack token) |
| 4 | Son düşman ölünce slow-mo | timeScale 0.25, 0.3 s |
| 5 | "TEMİZLENDİ" banner | 1.2 s, slam + ses |
| 6 | Ödül belirir, kapılar açılır | Ödül zeminden yükselir, 0.6 s |
| 7 | Kapıdan geçiş: diagonal wipe | 0.5 s çıkış + 0.5 s giriş; oda async additive yüklenir |

---

## 3. Kontroller

| Aksiyon | Klavye / Fare | Gamepad | Not |
|---|---|---|---|
| Hareket | WASD | Sol stick | 8 yön, normalize |
| Nişan | Fare imleci | Sağ stick | Fare imleci oyuncuya göre açı; gamepad aim assist ±12° |
| Birincil silah | Sol tık | RT | Basılı tut = otomatik tekrar |
| İkincil / özel | Sağ tık | LT | Şarjlı silahlarda basılı tut |
| Dash | Space | A | Hareket yönüne; hareket yoksa nişan yönünün tersine değil, **nişan yönüne** |
| Aktif yetenek | Q | X | |
| Etkileşim | E | Y | |
| Pause | Esc | Start | UI Cancel ile aynı |
| Hızlı boon bilgisi | Tab (basılı) | Select | Aktif boon listesi |
| UI gezinme | Fare / WASD + Enter | D-pad + A / B | Hover=select |

Mevcut projedeki 1–5 silah slot tuşları kaldırılır (silah hub'da seçilir, run içinde bulunan silah değiştirme E ile).

### 3.1 Input buffer kuralları

| Kural | Değer |
|---|---|
| Saldırı buffer | 0.15 s (recovery sırasında basılan saldırı, bitince tetiklenir) |
| Dash buffer | 0.15 s (dash şarjı yoksa ve cooldown 0.15 s içinde dolacaksa kuyruğa girer) |
| Özel saldırı buffer | 0.15 s |
| Kombo penceresi | Vuruş bitiminden sonra 0.35 s (kılıç 3'lü) |
| Dash ile iptal | Saldırı recovery'sinin son %60'ında dash iptal edebilir; aktif (hasar veren) karelerde iptal edemez |
| Saldırı ile dash iptali | Dash'in son 0.06 s'sinde saldırı buffer'dan tetiklenir (dash-attack) |
| Duvar kenarı toleransı | Köşe kayma: oyuncu collider'ı köşede 0.15 u içinde takılırsa kayar (coyote benzeri) |
| Girdi kilidi | Boss intro, kart seçimi ve diyalog sırasında oyun input'u kapalı, UI input'u açık |

---

## 4. Oyuncu

### 4.1 Hareket, dash, can, i-frame (NUMERIC baseline)

| Parametre | Yeni değer | Eski (projeden) | Gerekçe |
|---|---|---|---|
| Hareket hızı | **6.0 u/s** (96 px/s @16PPU) | 4 (sahne), kod varsayılan 1 | Oda 18×11 u civarı; 4 u/s kovalamacada ağır kalıyordu. 6 u/s hem kite hem dash ile ayrışmayı mümkün kılar |
| Hızlanma / durma | 0.06 s / 0.04 s | anlık | Hafif ivme "yapışkan olmayan" his verir |
| Dash mesafesi | **3.5 u** | 3.2 u (16×0.2) | Boss telegraph'larını geçmeye yeter, oda boyunun %20'si |
| Dash süresi | **0.18 s** (~19.4 u/s) | 0.20 s | Biraz daha sert/hızlı |
| Dash i-frame | **0.22 s** (dash başlamadan 0.02 s önce, bittikten 0.02 s sonra) | yok | Biraz cömert pencere (affedici) |
| Dash şarjı | **1** (meta ile 2, 3) | 1 | Brief §4.5 |
| Dash cooldown (şarj başına) | **0.6 s** | 0.25 s | Şarj sayısıyla spam engellenir; 0.25 çok spam'di |
| Dash arası kilit | Hareket yönü dash sırasında kilitli | yok | Net, öngörülebilir |
| Maks can | **100** | yok | Tek hane; hasar sayıları 5'in katları |
| Can yenilenmesi | Yok (fountain, boon, şifa pickup) | yok | |
| Hasar sonrası i-frame | **0.8 s** (yanıp sönme) | yok | Çoklu vuruşa karşı koruma |
| Hurtbox yarıçapı | 0.3 u (sprite'tan küçük) | — | Adil his; "hitbox sprite'tan küçük" kuralı |
| Pickup mıknatıs yarıçapı | 2.0 u | yok | |
| Kritik şansı (baz) | %5, çarpan ×1.75 | yok | Boon ile artar |
| Knockback direnci | 0 | — | Oyuncu hasarda 1.5 u itilir (0.1 s) |

### 4.2 Başlangıç statları ve sınırlar

| Stat | Baz | Alt sınır | Üst sınır |
|---|---|---|---|
| Hasar çarpanı | ×1.0 | ×0.5 | ×4.0 |
| Saldırı hızı | ×1.0 | ×0.6 | ×2.2 |
| Hareket hızı | 6.0 | 4.0 | 9.0 |
| Maks can | 100 | 30 | 400 |
| Kritik şansı | %5 | %0 | %75 |
| Dash şarjı | 1 | 1 | 3 |

Stat modifier sırası: flat → yüzde-toplam → yüzde-çarpan (deterministik).

---

## 5. Silahlar

Run'a Kılıç ile başlanır. Yay ve Asa Bölge 1–2'de Treasure odalarından bulunur; ilk bulunuşta kalıcı açılır. Balta/Mızrak/Hançer Boss Kalbi ile açılır. Her silahın 3 **aspekti** vardır (Aspekt I = varsayılan, ücretsiz).

Birim: hasar (puan), süre (s), menzil (u), knockback (u itme mesafesi, 0.2 s).

### 5.1 Silah özet tablosu

| Silah | Birincil | Özel | Hasar | Saldırı hızı | Menzil | Knockback | Açılma |
|---|---|---|---|---|---|---|---|
| **Kılıç** | 3'lü kombo | Dönen savuruş (şarj 0.5 s) | 20 / 20 / 34 | ~2.5 vuruş/s | 1.4 / 1.4 / 1.8 | 1.0 / 1.0 / 3.0 | Başlangıç |
| **Yay** | Hızlı ok | Şarjlı delici ok (1.0 s) | 14 / 60 | 2.2 ok/s | 12 / 14 | 0.5 / 1.5 | Treasure (Bölge 1–2) |
| **Büyü Asası** | Seken orb | Gecikmeli alan patlaması | 12 / 45 | 1.7 orb/s | 9 / alan r2.5 | 0.4 / 2.5 | Treasure (Bölge 1–2) |
| **Balta** (sonra) | Yavaş geniş savuruş | Havadan vurma | 38 / 55 | 1.2 vuruş/s | 1.6 | 3.5 / 4.5 | 1 Boss Kalbi (Grumhal) |
| **Mızrak** (sonra) | İleri saplama | Fırlatma + geri çağırma | 24 / 40 | 2.0 vuruş/s | 2.4 | 1.2 / 2.0 | 1 Boss Kalbi (Vharok) |
| **Hançerler** (sonra) | Çift hızlı kesik | Arkadan geçiş (blink) | 9 / 30 | 5.5 vuruş/s | 0.9 | 0.2 / 1.0 | 1 Boss Kalbi (Seraphel) |

Eski değerlerle uyum: eski kılıç hasar 1, CD 0.5 s; slime HP 3 → ölçek ×20 (slime HP 60 = 3 vuruş). Eski silah cooldown'ları (Kılıç 0.5, Asa 0.6, Yay 1.2) yeni hızlara çevrildi; Yay 1.2 s'den 0.45 s'ye hızlandı çünkü şarjlı özel artık yavaş seçenek.

### 5.2 Kılıç: kombo ve zamanlama

| Vuruş | Hasar | Windup | Aktif | Recovery | Menzil / yay | Knockback | Lunge (öne atılma) |
|---|---|---|---|---|---|---|---|
| 1 (sağdan) | 20 | 0.06 s | 0.08 s | 0.14 s | 1.4 u / 120° | 1.0 u | 0.3 u |
| 2 (soldan) | 20 | 0.06 s | 0.08 s | 0.14 s | 1.4 u / 120° | 1.0 u | 0.3 u |
| 3 (ağır) | 34 (×1.7) | 0.12 s | 0.10 s | 0.30 s | 1.8 u / 160° | 3.0 u | 0.6 u |
| Özel: Dönen savuruş | 26 | şarj 0.5 s | 0.25 s (360°) | 0.30 s | r 1.8 u | 2.0 u | — (cooldown 3 s) |

Hitstop: vuruş 1–2: 45 ms, vuruş 3: 80 ms, dönen savuruş: 60 ms (vuruş başına).

### 5.3 Yay ve Asa detayı

| Silah | Birincil | Özel | Not |
|---|---|---|---|
| Yay | Ok: 14 hasar, hız 18 u/s, 0.45 s aralık, menzil 12 u | Şarj 1.0 s: 60 hasar, hız 26 u/s, 3 hedef deler, tam şarjda parlar, şarj sırasında yavaşlama %30 | Şarj tamamlanınca 0.8 s tutulabilir, sonra otomatik kaybolur |
| Asa | Orb: 12 hasar, hız 12 u/s, 2 seken (duvar veya düşman), 0.6 s aralık | Alan patlaması: 0.7 s telegraph (yerde halka), r 2.5 u, 45 hasar, cooldown 4 s | Telegraph oyuncuya da görünür; düşman kaçabilir |

### 5.4 Aspektler

Maliyetler: **Kor Parçası** (KP) ve **Boss Kalbi** (BK).

| Silah | Aspekt | Efekt | Açma maliyeti |
|---|---|---|---|
| Kılıç | I — Küllenmiş Kılıç | Standart | Ücretsiz |
| Kılıç | II — Kor Dişi | 3. vuruş hedefi yakar (Ateş, 3 s); dönen savuruş yarıçap −%10 | 150 KP |
| Kılıç | III — Gölge Biçer | Dash sonrası ilk vuruş ×1.5 hasar ve 0.3 s i-frame; kombo 2 vuruşa düşer (24/40) | 300 KP + 1 BK |
| Yay | I — Avcı Yayı | Standart | Ücretsiz (bulununca) |
| Yay | II — Kıvılcım Oku | Şarjlı ok hedefte patlar (r 1.2, 20 hasar) | 150 KP |
| Yay | III — Yağmur Çağrısı | Özel: 5 ok yelpaze (her biri 25), şarj 0.7 s | 300 KP + 1 BK |
| Asa | I — Çıralı Asa | Standart | Ücretsiz (bulununca) |
| Asa | II — Kor Küresi | Orb seken yerine yavaş 2 s sonra patlar (r 1.5, 30) | 150 KP |
| Asa | III — Kıyamet Halkası | Alan patlaması 3 halka (peş peşe, r 1.5/2.5/3.5, toplam 60) | 300 KP + 1 BK |
| Balta | I — Odun Baltası | Standart | BK ile açılışta |
| Balta | II — Kral Dişi | Her 3. vuruş yer sarsar (cone 3 u, 30 hasar) | 200 KP |
| Balta | III — Kuduz Balta | Düşük canda (<%40) saldırı hızı +%35, hasar −%15 | 350 KP + 1 BK |
| Mızrak | I — Bekçi Mızrağı | Standart | BK ile açılışta |
| Mızrak | II — Zincirli Ağız | Fırlatılan mızrak düşmanı 2 u kendine çeker | 200 KP |
| Mızrak | III — Kor Mızrak | Saplama sonrası 3 s Ateş | 350 KP + 1 BK |
| Hançer | I — Gece Çifti | Standart | BK ile açılışta |
| Hançer | II — Zehir Dilimi | Her vuruş 1 Zehir stack | 200 KP |
| Hançer | III — Perde Arkası | Blink sonrası 1.5 s "arkadan vuruş" ×2 kritik | 350 KP + 1 BK |

---

## 6. Yetenekler

Dash ayrıdır (§4). **Aktif yetenek** run'da bulunur; aynı anda 1 tane taşınır (Q). Yeni bulununca değiştirme seçimi çıkar.

| # | Yetenek | Etki | Süre | Cooldown | Sayısal detay | Meta ile geliştirme |
|---|---|---|---|---|---|---|
| 1 | **Gölge Örtüsü** | Görünmezlik: düşmanlar aggro kaybeder, ilk vuruş garantili kritik | 3.0 s (saldırınca biter) | 18 s | Hareket hızı +%15; ilk vuruş ×1.75 + %100 kritik | Süre +0.5 s |
| 2 | **Savaş Çığlığı** | Yakındakileri sersemletir | stun 1.5 s | 14 s | r 4.0 u, 5 hasar, elit stun 0.8 s, boss etkilenmez (poise −%10) | r +0.5 u |
| 3 | **Zaman Kırılması** | Düşmanlar yavaşlar | 4.0 s | 22 s | Düşman hız ve saldırı hızı −%50; oyuncu −%0; boss −%25 | Süre +0.5 s |
| 4 | **Kalkan Kırığı** | 1 vuruş bloklar, yansıtır | 1.5 s pencere | 12 s | Gelen hasarı sıfırlar; yansıtma %150, projektilleri geri çevirir | Pencere +0.3 s |
| 5 | **Ruh Çağrısı** | Geçici yardımcı | 8.0 s | 25 s | 1 ruh, 10 hasar / 0.8 s, hız 5 u/s, hedefe saldırır; ölümsüz | Ruh sayısı 2 (Efsanevi) |

Cooldown kısaltma: boon + meta ile en fazla %40.

---

## 7. Boon Sistemi

### 7.1 Kategoriler ve nadirlik

| Kategori | Örnek stat |
|---|---|
| Hasar | % ve flat hasar |
| Saldırı hızı | Saldırı süresi |
| Hareket | Hareket hızı |
| Can | Maks can, iyileşme |
| Kritik | Şans / çarpan |
| Dash | Şarj, mesafe, i-frame, dash hasarı |
| Element | Ateş / Zehir / Buz / Şimşek uygulama |
| Duo | İki elementin sinerjisi (§7.4) |

**Nadirlik oranları (derinliğe göre)**, "Şans" sunağı her kademe +%4 puanı Sıradan'dan Nadir+'ya kaydırır.

| Derinlik | Sıradan | Nadir | Epik | Efsanevi | Kart çerçeve rengi |
|---|---|---|---|---|---|
| Bölge 1 | %70 | %25 | %5 | %0 | Gri-bej / Mavi / Mor / Altın |
| Bölge 2 | %55 | %32 | %11 | %2 | |
| Bölge 3 | %40 | %36 | %18 | %6 | |
| Bölge 4 | %30 | %38 | %22 | %10 | |
| Elit odası | Nadir+ garantili (Nadir %60 / Epik %30 / Efsanevi %10) | | | | |

Nadirlik çarpanı efekt gücüne: Sıradan ×1.0, Nadir ×1.5, Epik ×2.0, Efsanevi ×2.75. Aşağıdaki "etki I/II/III" **Sıradan değerinin seviye basamaklarıdır**; yükseltme kartı seviyeyi artırır.

### 7.2 Element mekanikleri

| Element | Etki | Sayılar | Mekanik |
|---|---|---|---|
| **Ateş** (#FF7A1F) | DoT | Saniyede 5 hasar (0.5 s tick), 3 s; yeniden uygulama süreyi yeniler (stack yok) | Yanan düşman ölünce r 1.5 alanı 2 s yakar (boon ile) |
| **Zehir** (#8BD936) | Stack | Stack başına 1.5 hasar/s, 5 s, maks 10 stack (15 hasar/s); her yeni stack süreyi yeniler | 10 stack'te düşman %15 yavaşlar |
| **Buz** (#7FD8F5) | Yavaşlatma → donma | Stack başına −%12 hız (maks 3 stack = −%36 → 3. stack'te **Don**: 1.2 s hareketsiz) | Donmuş düşmana vuruş ×1.5 hasar ve donmayı kırar; don sonrası 4 s buz bağışıklığı |
| **Şimşek** (#F6F063) | Zincir | Vuruştan sonra 3 hedefe zincir, menzil 4 u, hedef başına hasar %60 → %40 → %25 | Islak/buzlu hedeflere zincir hasarı +%25 |

Element hasarı oyuncu hasar çarpanından %50 etkilenir (stat çarpanları element tick'ine yarı uygulanır). Boss'lar Don'a %50 dirençlidir (1.2 s yerine 0.6 s).

### 7.3 Boon listesi (24 boon)

Etki sütunu: seviye I / II / III (Sıradan değer). `%` toplanır (percent-add), flat önce uygulanır.

| ID | Ad | Nadirlik (min) | Etki I / II / III |
|---|---|---|---|
| `B_DMG_01` | Keskin Kenar | Sıradan | +%10 / +%18 / +%26 hasar |
| `B_DMG_02` | Kor Pazısı | Nadir | +8 flat / +14 / +20 flat hasar (birincil) |
| `B_DMG_03` | Yalnız Kurt | Epik | Çevrede 5 u içinde düşman yoksa +%30 / +%45 / +%60 hasar |
| `B_AS_01` | Çevik Bilek | Sıradan | +%8 / +%14 / +%20 saldırı hızı |
| `B_AS_02` | Öfke Dansı | Nadir | Art arda 3 vuruş (2 s içinde) +%10 / +%18 / +%26 saldırı hızı (5 s) |
| `B_MS_01` | Hafif Adım | Sıradan | +%6 / +%11 / +%16 hareket hızı |
| `B_MS_02` | Rüzgâr Yoldaşı | Nadir | Dash sonrası 2 s +%15 / +%25 / +%35 hız |
| `B_HP_01` | Kalın Deri | Sıradan | +10 / +20 / +30 maks can (ve aynı kadar şifa) |
| `B_HP_02` | Kor Nefesi | Nadir | Oda temizlenince %5 / %8 / %12 maks can yenilenir |
| `B_HP_03` | Son Kıvılcım | Epik | Ölümcül vuruşta 1 kez can 1'de kal, 2 s dokunulmaz (run başına 1) |
| `B_CR_01` | Keskin Göz | Sıradan | +%8 / +%14 / +%20 kritik şansı |
| `B_CR_02` | Kan Kokusu | Nadir | Kritik çarpanı +0.25 / +0.45 / +0.7 |
| `B_CR_03` | Kader Zarı | Epik | Her 5. vuruş garantili kritik / her 4. / her 3. |
| `B_DA_01` | İkinci Soluk | Nadir | +1 dash şarjı (I'de yalnızca bu run) / şarj cooldown −%15 / −%25 |
| `B_DA_02` | Kor İzi | Sıradan | Dash yolu yanar: 5 hasar/s, 2 s / 8 / 12 hasar |
| `B_DA_03` | Hayalet Adım | Epik | Dash i-frame +0.05 / +0.10 / +0.15 s |
| `B_EL_FIR` | Kor Vuruşu | Sıradan | Vuruşlar %25 / %35 / %50 ihtimalle Ateş uygular |
| `B_EL_POI` | Çürük Diş | Sıradan | Vuruş başına 1 / 1 / 2 Zehir stack (%100 / %100 / %100) |
| `B_EL_ICE` | Kırağı Dokunuşu | Sıradan | Vuruş %30 / %45 / %60 ihtimalle 1 Buz stack |
| `B_EL_LIG` | Kıvılcım Zinciri | Sıradan | Vuruş %20 / %30 / %40 ihtimalle Şimşek zincirler |
| `B_UT_01` | Altın Diş | Sıradan | Düşman %10 / %18 / %26 fazla altın bırakır |
| `B_UT_02` | Fırsatçı | Nadir | Boss'a ve elitlere +%8 / +%14 / +%20 hasar |
| `B_UT_03` | Soğuk Kan | Epik | Cooldown'lar (dash, yetenek) −%10 / −%18 / −%25 |
| `B_UT_04` | Kor Yağmuru | Efsanevi | Her 8. saniye 3 ateş meteoru (30 hasar, r 1.2) / 6. s / 4. s |

Efsanevi sadece Bölge 2+ havuzuna girer; Duo boon'lar Efsanevi'den ayrı değerlendirilir.

### 7.4 Duo boon'lar (6)

Koşul: ilgili iki element boon'u da run'da bulunmalı (herhangi seviye). Duo kartı havuza Epik olarak girer.

| ID | Ad | Koşul | Efekt |
|---|---|---|---|
| `D_FIR_LIG` | **Plazma** | Ateş + Şimşek | Zincir hedefleri de yanar; zincir +1 hedef, zincir hasarı %80 → %55 → %35 |
| `D_FIR_ICE` | **Buharlaşma** | Ateş + Buz | Buzlu hedefe Ateş vurursa buhar patlaması (r 1.8, 40 hasar), Don kırılır |
| `D_FIR_POI` | **Veba Alevi** | Ateş + Zehir | Yanan düşmanın Zehir stack'leri 2 katı hasar verir; ölünce stack'ler komşulara geçer |
| `D_ICE_POI` | **Kırağı Çürüğü** | Buz + Zehir | Donma süresi +0.6 s; Don kırılınca Zehir stack'leri yok olmaz, 5 stack dağıtır |
| `D_LIG_POI` | **Statik Çürüme** | Şimşek + Zehir | Zincir her hedefe 2 Zehir stack bırakır |
| `D_ICE_LIG` | **Kış Fırtınası** | Buz + Şimşek | Zincir yeni hedefleri yavaşlatır; donmuş hedefe zincir ×2 hasar |

### 7.5 Reroll kuralları

| Kural | Değer |
|---|---|
| Reroll hakkı | Meta (Sunak) ile run başına 0–3; Shop'ta 25 altın (+25 her kullanımda) satın alınabilir |
| Reroll kapsamı | 3 kartın hepsi yenilenir; yeni 3 kart seed'li RNG'den bir sonraki dilimden |
| Kilit | Reroll sonrası eski kartlara geri dönülmez |
| Garanti | İlk Bölge 1 boon kartında en az 1 element kartı (ilk run'u sinerjiye yönlendirir) |
| Tekrar | Aynı oda içinde reroll aynı boon'u tekrar sunmaz; yükseltme kartları seviyesini gösterir |

### 7.6 Kart UI akışı

| # | Adım | Süre / Detay |
|---|---|---|
| 1 | Oda ödülü alınır | Zaman yavaşlar: timeScale 0.1, 0.25 s |
| 2 | Kartlar alttan sırayla gelir | Stagger 0.1 s aralık, kart başına 0.35 s, DOTween `SetUpdate(true)` |
| 3 | Nadirlik açılış efekti | Çerçeve rengi parlaması 0.3 s; Sıradan sessiz, Efsanevi kameraya ışık |
| 4 | Hover | Kart ×1.08 büyür, ±4° tilt, parlaklık +%15, hover SFX |
| 5 | Seçim | Kart parlar, oyuncuya doğru akar (0.4 s); diğer 2 kart solar ve düşer (0.3 s) |
| 6 | Sonuç | Ekran flaşı (kart renginde, 0.15 s), oyuncuda aura burst, seçim SFX (nadirlik bazlı) |
| 7 | Devam | timeScale 1'e 0.2 s'de döner, kapılar açılır |

---

## 8. Düşmanlar

### 8.1 Bölge 1 — Çürükorman (6 tip + elit)

Kadro hazır asset paketlerinden kurulur (ART_DIRECTION §5; kaynak eşlemesi ASSET_REQUESTS §3.4). Eski rol eşlemesi: Balçık Atılgan → **Kara Kurt** (atılan koşucu), Dikenli Nişancı → **Kemik Atıcı**, Kabuk Bekçisi → **Taş Golem**, Mantar Bombası → **Alev Kafatası**, Spor Ana → **Cadı Hekim**, Filiz → **Fare**; elit olarak **Yaban Domuzu** eklendi. Rol değerleri (HP/hasar/hız/telegraph) değişmedi. Tüm düşmanlar ortak FSM: `Idle → Chase → Telegraph → Attack → Recover`. Düşman hasarı oyuncu maks canı 100 üzerinden.

| # | Ad | Rol | HP | Hasar | Hız (u/s) | Telegraph | Saldırı | Recover | Ölüm |
|---|---|---|---|---|---|---|---|---|---|
| 1 | **Kara Kurt** | Melee koşucu | 60 | 12 | 3.0 (chase) / lunge 5 u 0.25 s | 0.5 s (kırmızı parlama + yerde ok) | Hedefe doğru atılma, çarpınca hasar | 0.8 s savunmasız | Yere yığılır, 2–3 altın |
| 2 | **Kemik Atıcı** | Menzilli | 40 | 10 (mermi) | 2.5, mesafe korur 6 u | 0.6 s (asa parlar) | 1 mermi, hız 8 u/s | cooldown 2.0 s | Yere çöker, 1 altın |
| 3 | **Taş Golem** | Tank / poise | 160 (poise 60) | 18 (ezme) | 2.0 | 0.8 s (yerde r 1.8 halka) | Yer ezme r 1.8, knockback 2 u | 1.2 s | Taşlar dağılır, 6 altın; poise kırılınca 1.5 s sersem (ZırhKır animasyonu), +%25 hasar alır |
| 4 | **Alev Kafatası** | Patlayıcı | 30 | 25 (patlama r 3.0) | 4.5 | 0.9 s (kafatası titrer, kırmızı yanıp söner) | Oyuncuya yaklaşınca sabitlenir ve patlar | — | Ölürken de 0.4 s sonra patlar (r 3.0) → öldürülünce uzağa kaçılmalı |
| 5 | **Cadı Hekim** | Çağırıcı | 70 | 6 (Fare) | 2.2 (kaçınma) | 1.0 s (yeşil halka yerde) | 2 **Fare** çağırır (HP 15, hız 4, hasar 6), maks 4 aynı anda | cooldown 6 s | Fareler kaçışır, 8 altın |
| 6 | **Fare** (minyon) | Minyon koşucu | 15 | 6 | 4.0 | 0.5 s | Kısa atılma 3 u | 0.6 s | — |
| 7 | **Yaban Domuzu** (elit) | Hücumcu | 120 | 20 | 3.5 chase / charge 7 u 22 u/s | 0.7 s (sarı ok, uzun yükleme) | Uzun mesafeli hücum, çarpınca hasar | 1.2 s savunmasız | Yere devrilir, 5 altın |

Kod/asset kimlikleri (ASSET_REQUESTS.md ile aynı): Kara Kurt = `black_wolf` · Kemik Atıcı = `bone_thrower` · Taş Golem = `stone_golem` · Alev Kafatası = `flame_skull` · Cadı Hekim = `witch_doctor` · Fare = `rat` · Yaban Domuzu = `boar`. (Eski kimlikler `moss_slime`, `thorn_spitter`, `bark_brute`, `boom_shroom`, `spore_mother`, `sprout_minion` emekli.)

Attack token: aynı anda en fazla 3 düşman saldırıya geçebilir (elit odası 4). Separation yarıçapı 0.8 u.

### 8.2 Elit modifier'lar

Elit: HP ×2.2, hasar ×1.25, boyut +%15, turuncu aura. Bir veya iki modifier taşır (Bölge 3+ iki).

| Modifier | Etki | Karşı hamle |
|---|---|---|
| **Hızlı** | Hız +%40, saldırı aralığı −%20, telegraph −%10 | Dash i-frame ile geç |
| **Zırhlı** | Poise ×2, önden gelen hasar −%30 | Arkadan veya poise kır |
| **Bölünen** | HP %50'ye düşünce 2 kopyaya bölünür (her biri yarı HP) | Alan hasarı |
| **Yansıtan** | Projektilin %100'ünü, melee hasarın %10'unu geri verir | Yakın dövüş veya dash ile kaçın |

### 8.3 Bölge 2 — Batık Mahzenler (taslak, 4 tip)

| Ad | Rol | Kısa tanım |
|---|---|---|
| **İskelet Okçu** | Menzilli | 3'lü ok yelpazesi, 0.7 s telegraph |
| **Zincir Cellat** | Tank/poise | Zincir savurur (çizgi), 220 HP, poise 90 |
| **Meşale Hayaleti** | Patlayıcı/zone | Meşale ışığı söndürünce karartı; ışık alanında hasar azalır |
| **Köstebek Kazıcı** | Melee koşucu | Yer altından çıkar; 0.7 s toprak telegraph |
| **Kemik Rahip** | Çağırıcı | 3 iskelet yavrusu çağırır, ölüleri dirilter |

### 8.4 Bölge 3 — Kül Derinlikleri (taslak, 4 tip)

| Ad | Rol | Kısa tanım |
|---|---|---|
| **Kor Salamandırı** | Melee koşucu | Lav izi bırakarak koşar |
| **Kül Gölgesi** | Menzilli | Işınlanıp ateş küresi atar; Buz'a savunmasız |
| **Magma Golemi** | Tank | Poise 150; ölünce lav havuzu |
| **Patlayan Kor** | Patlayıcı | Zincirleme patlama; yanındaki düşmanları da patlatır |
| **Küllenmiş Rahip** | Çağırıcı | Ateş ruhları çağırır |

---

## 9. Bosslar

Boss'larda 3 faz; her fazda yeni saldırılar, arena değişimi, ara replik. Tüm saldırılar telegraph'lıdır. Boss barı: ekranın altında geniş, isim + faz çentikleri barın üstünde. İlk karşılaşma: tam sinematik intro (§ brief 6.1); tekrarlarda kısalır, Esc/B ile atlanır.

### 9.1 Grumhal — Kabuk Kral (Çürükorman)

| Özellik | Değer |
|---|---|
| HP | **2800** (faz eşikleri %100–66 / 66–33 / 33–0 → 933 / 933 / 934) |
| Boyut | 96–128 px, arena 20×14 u |
| Hedef süre | 2–3 dk (ilk deneme), 70–100 sn (usta) |
| Ödül | Boss Kalbi ×1, 60 Kor Parçası (ilk), Balta aspekti ipucu, 120 altın |
| Müzik | Ağır orman davulları, 3 katman (faz başına yeni katman) |

**Faz 1 — "Ormanın Sahibi" (100–66%)**

| Saldırı | Telegraph | Detay | Hasar |
|---|---|---|---|
| **Kök Darbesi** | 1.0 s, yerde uzun dikdörtgen (10×1.5 u) | Kökler yerden çıkar, çizgi boyunca | 25 |
| **Dal Savurma** | 0.8 s, yerde yarım daire r 3.5 | Önünden süpürme; knockback 3 u | 20 |
| **Yaprak Yağmuru** | 0.6 s, boss üstü parıltı | 5'li mermi yelpazesi (hız 8 u/s) | 10/mermi |

Boss bekleme: saldırılar arası 1.2 s. Arena: 4 kökü sütun (siper), sakin yeşil ışık.

**Faz 2 — "Kabuğu Kalın" (66–33%)** — yeni: Kabuk Zırhı, Çağırma, Kök Ağı

| Saldırı | Telegraph | Detay | Hasar |
|---|---|---|---|
| **Kabuk Zırhı** | 0.8 s, boss etrafında kahverengi halka | 3 s boyunca poise kalkanı; 120 hasarla kırılır, kırılınca boss 2 s sersem | — |
| **Filiz Çağır** | 1.0 s, 3 yeşil halka | 3 Filiz (HP 15) | 6 |
| **Kök Ağı** | 0.9 s, 6 daire sırayla yanar (0.2 s aralık) | Dairelerde kökler çıkar, yavaşlatma alanı 3 s | 18 |

Faz geçişi: boss kendi kabuğunu sarsar, 2 s dokunulmaz, replik. **Arena değişimi:** Kökler kenarları kapatır (alan %20 küçülür), ışık loşlaşır, 2 sütun kırılır. Faz 1 saldırıları %25 daha hızlı.

**Faz 3 — "Kuduz Kabuk" (33–0%)** — yeni: Kabuk Patlaması, Kök Ormanı, Devrilme

| Saldırı | Telegraph | Detay | Hasar |
|---|---|---|---|
| **Kabuk Patlaması** | 1.2 s, boss kırmızıya döner | 360° 12 mermi, ikinci halka 0.4 s sonra (açılar kaydırılmış) | 14/mermi |
| **Kök Ormanı** | 1.0 s, ızgara parlar | 3 dalga (her 0.5 s), rastgele kareler | 20 |
| **Devrilme** | 1.2 s, uzun çizgi ve geri sayım | Boss 8 u hızla hücum eder, duvara çarpınca **2 s sersem** (en büyük hasar penceresi, ×1.5 hasar alır) | 35 |

Faz geçişi: boss'un kabuğu çatlar, dev yaprak yangını, ışık kızıl. **Arena değişimi:** Zemin ateş böcekleri yerine kor; kenarlarda ateş duvarı (hasar 5/s). Boss hızı +%25, saldırı arası 0.8 s. Sersem sırasında yaylar/büyüler kritik.

**Grumhal replikleri**

| Durum | Replik |
|---|---|
| İlk intro | "Köklerim kemiklerini sökecek, böcek. Ormanım leşinle beslenecek." |
| Tekrar | "Yine mi sen? Ölmeyi bu kadar seven birini ilk kez görüyorum." |
| Faz 2 geçişi | "Kabuğumu çatlatan sen misin? Bu kabuk ağaçlardan eski, solucan." |
| Faz 3 geçişi | "Yeter! Yeter artık! Seni toprakla birlikte yutacağım!" |
| Oyuncu öldü | "Toprağa karış, böcek. Yarın bir başka fidan yeşerir." |
| Yenilgi | "Kökler... çekiliyor. Hâlâ... benim orman... mı?" |

### 9.2 Diğer bosslar (taslak)

| Boss | Bölge / Tema | HP | Faz gimmick'leri | Signature saldırı |
|---|---|---|---|---|
| **Vharok — Kemik Bekçisi** | Batık Mahzenler; kemik, anahtar, su | 3600 | **F1:** Kemik Kapılar — arenada kapı duvarları açılıp kapanır, geçiş şart. **F2:** Su baskını — zemin yükselir, hareket −%20, platformlar. **F3:** Anahtar Kıyameti — Vharok kendi kaburgalarını mermi yapar, kafatası taraması | **Kaburga Kafesi:** 1.2 s telegraph ile arenayı kaburga çizgileriyle böler; dash ile geçilir (35 hasar) |
| **Seraphel — Kör Rahibe** | Kül Derinlikleri; ateş, koku/ses, kör | 4400 | **F1:** Ses algısı — oyuncu hareket ederse Seraphel'in saldırısı hedef alır, durursa kaçırır. **F2:** Ateş sütunları — arenada hareketli alevler, "ısı görüşü" ile 1 s önceden işaret. **F3:** Gözlerini açar — kör olmayı bırakır, kızıl göz, tüm atakları hızlanır | **Işık Cezası:** 1.5 s telegraph, ekran beyazlaşır, oyuncu hareketsizse hasar almaz (hareket cezası) |
| **Morvane — Zindan Lordu** | Taht Salonu; ayna, ihanet, taht | 5200 | **F1:** Kılıç düellosu — kombolar, parry penceresi. **F2:** Gölge klonları — 2 klon (yarım hasar) ve ayna salonu. **F3:** Maske düşer — zindanın duvarları çöker, Morvane ışınlanır, arena darbe alır | **Sönük Mum:** Salondaki mumları söndürür, karanlıkta yalnızca oyuncunun Kor'u görünür (1.0 s telegraph, alan hasarı 30) |
| **Zindanın Kalbi** (true) | Kalbin Çekirdeği; nabız, acı | 6000 | **F1:** Nabız — 1.2 s aralıkla yer nabzı, ritme dash. **F2:** Damar ağı — duvardan çıkan damarlar. **F3:** Serbest bırakılış — saldırıları azalır, oyuncu Kor ile yavaşça iyileştirir (saldırmama sınavı) | **Atım:** Büyük halka dalga, 0.9 s telegraph, dash ile geçilir (30 hasar); üç atım sonra sersem |

Boss hasar çarpanları: Vharok ×1.3, Seraphel ×1.6, Morvane ×2.0, Kalp ×2.2 (§11).

---

## 10. Meta İlerleme

### 10.1 Para birimleri

| Para | Kaynak | Kalıcı mı | Harcama |
|---|---|---|---|
| **Altın** | Düşman, sandık, event | Hayır (ölünce kaybolur) | Shop |
| **Kor Parçası (KP)** | Düşman elit/boss, oda tamamlama, run sonu bonusu | Evet | Sunak, silah aspekti |
| **Boss Kalbi (BK)** | Her boss 1 (ilk kez) | Evet | Silah açma, aspekt III, büyük unlock |

### 10.2 Kalıcı Güç Sunağı (tier tablosu)

| Güç | Tier | Etki (tier başına) | Maliyet (KP) | Toplam |
|---|---|---|---|---|
| **Maks Can** | 5 | +10 can | 30 / 60 / 100 / 160 / 250 | 600 |
| **Başlangıç Hasarı** | 5 | +%4 hasar | 40 / 80 / 130 / 200 / 300 | 750 |
| **Dash Şarjı** | 2 | +1 şarj (2. ve 3.) | 150 / 400 (+1 BK) | 550 + 1 BK |
| **Ölümden Dirilme** | 2 | Run başına 1 kez, %30 / %50 canla dirilir | 300 + 1 BK / 700 + 3 BK | 1000 + 4 BK |
| **Reroll Hakkı** | 3 | +1 reroll / run | 80 / 200 / 400 | 680 |
| **Şans** | 5 | Rarity kaydırma +%4 puan | 50 / 100 / 170 / 260 / 400 | 980 |
| **Başlangıç Altını** | 5 | +20 altın | 20 / 40 / 70 / 110 / 170 | 410 |
| **Fountain İyileşmesi** | 4 | +%10 fountain iyileşmesi | 30 / 70 / 130 / 220 | 450 |
| | | | **Toplam** | **5420 KP + 5 BK** |

Önerilen erken satın alma: Maks Can 1–2, Reroll 1, Dash Şarjı 1. İlk 5 run bu paketi açar.

### 10.3 Silah ve Kodeks

| Konu | Kural |
|---|---|
| Silah açma | Kılıç başlangıç; Yay/Asa run'da bulununca; Balta/Mızrak/Hançer ilgili boss'tan Boss Kalbi harcayarak |
| Silah rafı | Hub'da, run başında silah ve aspekt seçimi |
| **Kodeks** | Düşman, boss, silah, boon, NPC sekmeleri; ilk karşılaşmada kayıt, 3. karşılaşmada ek ipucu; %100 = tüm girdiler |
| Kodeks ödülü | Sekme tamamlanınca 100 KP + kozmetik (pelerin rengi) |

### 10.4 Hub NPC'leri

| NPC | Rol | Örnek replikler (3) |
|---|---|---|
| **Külbaba** (demirci / silah rafı) | Silah ve aspekt açma | "Yine kırmışsın. Yağlayıp geri vereceğim, ama canın benden değil." / "Balta mı? Tamam. Ama kolun yetmezse benden sorma." / "Yay iyi silah, korkaklara." |
| **Sönük Mira** (Sunak rahibesi) | Kalıcı Güç Sunağı | "Kor sana güç verir, sen de bana sonsuz iş çıkarırsın." / "Daha fazla can mı? Zindan daha fazlasını alacak, hatırlat bana." / "Ölmen bir özellik, gezgin. Utanma." |
| **Fitil** (tüccar / Kodeks tutucusu) | Kodeks, run sonu istatistik, ipucu | "Yeni bir leş hakkında yazdın mı? Yaz ki ben de kafa tasayım." / "Grumhal'ı gördün mü? Yakından? Ne diyorsun, kaç boyda?" / "Her ölüm bir sayfa. Güzel bir kitap oluyorsun." |

NPC replikleri her run sonrasında değişir; en az 6 farklı satır/NPC hedefi (şimdilik 3).

### 10.5 Lanet Seviyeleri (Zafer sonrası)

Morvane yenilince açılır. Her seviye **toplanabilir modifier**'dır; seçim hub'da yapılır. Her aktif seviye KP kazancına +%10 ekler.

| Lanet | Modifier | Detay |
|---|---|---|
| L1 | **Kalın Deri** | Tüm düşman HP +%10 |
| L2 | **Elit Çağrısı** | Elit odası oranı ×1.5, elit modifier sayısı +%25 |
| L3 | **Hızlı Kan** | Düşman hız +%10 |
| L4 | **Kısa Uyarı** | Telegraph süreleri −%15 |
| L5 | **Kuru Çeşme** | Fountain iyileşmesi −%50 |
| L6 | **Cimri Zindan** | Altın −%20, shop fiyatı +%20 |
| L7 | **Yeni Diş** | Her boss +1 ek saldırı (faz 3'te) |
| L8 | **Gevşek Kor** | Dash i-frame −%25 |

### 10.6 Mühür ve True Ending

| Koşul | Detay |
|---|---|
| Tüm silahlar açık | 6 silah + her birinde en az 1 aspekt II |
| **3 Mühür** | Mühür I: Grumhal'ı L2'de yen. Mühür II: Vharok'u L4'te yen. Mühür III: Seraphel'i L6'da yen |
| Morvane | En az 1 kez yenilmiş |
| Kodeks | %70 doluluk |
| Sonuç | Kalbin Çekirdeği geçidi taht salonunda açılır; Zindanın Kalbi yenilir; gerçek son sinematiği |
| %100 | Kodeks %100, tüm aspektler, tüm sonlar, L8 tamamlanmış |

---

## 11. Zorluk ve Denge

### 11.1 TTK ve süre hedefleri (baz silah, boonsuz, Kılıç ~50 DPS)

| Hedef | TTK | Not |
|---|---|---|
| Sıradan düşman (HP 30–70) | 0.6–1.6 s | 2–4 vuruş |
| Tank (HP 160) | 3.2 s | poise kırınca 2 s |
| Elit | 6–10 s | poise + modifier |
| Mini-boss | 18–25 s | |
| Boss | 70–150 s (usta), 150–240 s (ilk deneme) | Boon'lu DPS ~100 |
| Oyuncu hayatta kalma | Boss'a ulaşmak: ilk run %20, 5. run %50, 15. run %85 | |
| Oda süresi | Combat 60–90 s | |

### 11.2 Düşman sayısı (oda başına)

| Bölge | Dalga sayısı | Toplam düşman | Aynı anda max |
|---|---|---|---|
| Bölge 1 | 2–3 | 4–7 | 5 |
| Bölge 2 | 2–3 | 6–10 | 7 |
| Bölge 3 | 3 | 8–13 | 9 |
| Bölge 4 | 3 | 10–15 | 10 |
| Elit odası | 2 dalga | 1 elit + 3–5 | 6 |

### 11.3 Hasar ve HP ölçekleme

| Bölge | Düşman HP | Düşman hasarı | Boss hasar çarpanı |
|---|---|---|---|
| 1 Çürükorman | ×1.00 | ×1.00 | ×1.0 (Grumhal) |
| 2 Batık Mahzenler | ×1.50 | ×1.35 | ×1.3 (Vharok) |
| 3 Kül Derinlikleri | ×2.10 | ×1.70 | ×1.6 (Seraphel) |
| 4 Taht Salonu | ×2.80 | ×2.10 | ×2.0 (Morvane) |
| Gizli | ×3.20 | ×2.40 | ×2.2 (Kalp) |

Oyuncu hasarının tipik run-sonu yükselişi (boon'larla): ×3–×5. Tek vuruşta oyuncu canının %30'undan fazlası kaybedilmez (hasar tavanı, boss hariç).

### 11.4 Ekonomi

| Kaynak | Bölge 1 | Bölge 2 | Bölge 3 | Bölge 4 | Not |
|---|---|---|---|---|---|
| Altın / combat odası | 25–40 | 35–55 | 50–75 | 70–100 | Boon `Altın Diş` +%10–26 |
| Altın / elit | 40 | 60 | 80 | 110 | |
| Toplam altın / bölge | 180–260 | 260–380 | 380–520 | 300–420 | |
| Shop fiyatları | Küçük şifa 30, Nadir boon 90, Epik boon 160, reroll 25+25 | | | | |
| KP / run (ortalama) | 20–40 (ölüm Bölge 1) | 50–90 | 100–160 | 160–240 | Boss ödülü ilk kez +60 |
| KP bonusu | Oda başına 3, elit +10, boss +30, zafer +80 | | | | |

Sunak toplam 5420 KP; ortalama run 90 KP → tüm sunak ~60 run (~30 saat) → 20+ saat %100 hedefi ile uyumlu.

### 11.5 Hedef run sayıları

| Aşama | Run |
|---|---|
| Bölge 1 boss'una ilk ulaşma | 2–3 |
| Grumhal ilk yenme | 4–6 |
| Morvane'e ulaşma | 8–12 |
| Morvane yenme | 10–15 |
| L1–L4 | +10 run |
| True Ending | 35–50 run |

---

## 12. Diyalog

### 12.1 Ton kuralları

| Kural | Açıklama |
|---|---|
| Sert, küstah, tehditkâr | Boss'lar üstten bakar, oyuncuyu alçak hayvanlara benzetir (böcek, solucan, leş) |
| Argo | Hafif/orta serbest ("bok çukuru", "leş", "salak"); ağır küfür sınırlı, boss karakterine göre |
| Yasaklar | Etnik/ırk/cinsiyet/din/engelli nefret söylemi yok; hakaret oyuncunun **eylemine** ve karaktere dönük; gerçek kişi/kurum yok |
| Hümor | NPC'ler kara mizah; küfür az, alay çok |
| Uzunluk | Replik ≤ 2 cümle, ≤ 80 karakter hedefi (altyazı + TTS) |
| Değişim | Replik ölüm sayısına, silaha, Lanet seviyesine göre değişir (`DialogueSO` koşulları) |
| TTS | Karakter başına tek ses: Grumhal derin/ağır; Vharok metalik/boş; Seraphel fısıltılı/kısık; Morvane soğuk/yumuşak; NPC'ler canlı |

### 12.2 Boss repliği tablosu

| Karakter | Durum | Replik |
|---|---|---|
| Grumhal | Intro | "Köklerim kemiklerini sökecek, böcek. Ormanım leşinle beslenecek." |
| Grumhal | Tekrar | "Yine mi sen? Ölmeyi bu kadar seven birini ilk kez görüyorum." |
| Grumhal | Faz 2 | "Kabuğumu çatlatan sen misin? Bu kabuk ağaçlardan eski, solucan." |
| Grumhal | Faz 3 | "Yeter! Yeter artık! Seni toprakla birlikte yutacağım!" |
| Grumhal | Oyuncu öldü | "Toprağa karış, böcek. Yarın bir başka fidan yeşerir." |
| Grumhal | Yenilgi | "Kökler... çekiliyor. Hâlâ... benim orman... mı?" |
| Vharok | Intro | "Seni geldiğin o bok çukuruna geri göndereceğim." |
| Vharok | Tekrar | "Anahtar yine bende. Sen yine boşuna buradasın." |
| Vharok | Faz 2 | "Su yükseliyor. Boğulmak güzel bir ölüm, dene." |
| Vharok | Faz 3 | "Kaburgalarım seni kıracak. Tek tek, yavaş yavaş." |
| Vharok | Oyuncu öldü | "Geçemedin. Hiçbiri geçemez." |
| Vharok | Yenilgi | "Kapı... açıldı mı? Kim açtı... beni?" |
| Seraphel | Intro | "Gözlerim yok ama korkunun kokusunu alabiliyorum. Ve sen leş gibi kokuyorsun." |
| Seraphel | Tekrar | "Geri geldin. Bu sefer daha çok yanık kokuyorsun." |
| Seraphel | Faz 2 | "Isınıyorsun. Çok yakında pişeceksin." |
| Seraphel | Faz 3 | "Gözlerimi açtım, solucan. Şimdi seni gerçekten göreceğim." |
| Seraphel | Oyuncu öldü | "Küllerin güzel kokuyor. Biraz da bende kalsın." |
| Seraphel | Yenilgi | "Ateş... hâlâ... bende mi? Sönüyorum..." |
| Morvane | Intro | "Bu zindan benim. Duvarları benim. Senin çığlıkların bile benim." |
| Morvane | Tekrar | "Yine mi çığlık atmaya geldin? Güzel, kulaklarım özlemişti." |
| Morvane | Faz 2 | "Gölgelerim seni çok sever. Hepsi senin için burada." |
| Morvane | Faz 3 | "Yeter! Artık oyun bitti, solucan!" |
| Morvane | Oyuncu öldü | "Kalk bakalım… Ah, kalkamıyorsun." |
| Morvane | Yenilgi | "Sönmüş bir mum mu oldum... Ben de... bir zamanlar... yanıyordum." |
| Zindanın Kalbi | Intro | "Nabzımı duyuyor musun? Her atışım bir çığlık." |
| Zindanın Kalbi | Faz 3 | "Dokunma... ama bırakma da beni." |
| Zindanın Kalbi | Yenilgi | "Işık. Bu mu ısınmak? Bu... çok güzel." |

### 12.3 Düşman ve NPC replikleri

| Kim | Durum | Replik |
|---|---|---|
| Balçık Atılgan | Spawn / öfke | "Şlap! Şlap!" (ses efekti, metin yok) |
| Elit (genel) | Spawn | "Seni ezmeyi sabırsızlıkla bekliyordum!" |
| Mini-boss | Spawn | "Bu yol bana ait, gezgin. Çekil." |
| Külbaba | Hub (ilk) | "Yine kırmışsın. Yağlayıp geri vereceğim, ama canın benden değil." |
| Külbaba | Yeni silah | "Balta mı? Tamam. Ama kolun yetmezse benden sorma." |
| Külbaba | Ölüm sonrası | "Yine mi? Bu sefer kılıcı suçlama, elini suçla." |
| Sönük Mira | Hub (ilk) | "Kor sana güç verir, sen de bana sonsuz iş çıkarırsın." |
| Sönük Mira | Sunak | "Daha fazla can mı? Zindan daha fazlasını alacak, hatırlat bana." |
| Sönük Mira | Ölüm sonrası | "Ölmen bir özellik, gezgin. Utanma." |
| Fitil | Hub (ilk) | "Yeni bir leş hakkında yazdın mı? Yaz ki ben de kafa tasayım." |
| Fitil | Boss sonrası | "Grumhal'ı gördün mü? Yakından? Ne diyorsun, kaç boyda?" |
| Fitil | Zafer sonrası | "Morvane düştü mü? Ben de böyle şeylerin kitabını yazıyorum." |
| Gezgin (iç ses) | Ölüm | "Yine mi... Kor hâlâ yanıyor." |
| Gezgin (iç ses) | Zafer | "Bitmedi. Daha derinde bir şey atıyor." |

---

## 13. Game Feel (Varsayılan Değerler)

Tümü `FeelSettings` SO'dan ayarlanır; erişilebilirlik slider'ları ile çarpılır.

| Olay | Parametre | Varsayılan |
|---|---|---|
| Vuruş isabeti | Hitstop (hafif / orta / ağır / öldürme) | 45 / 60 / 80 / 70 ms |
| | Beyaz flaş süresi | 80 ms (shader `_FlashAmount` 1→0) |
| | Knockback (bkz. §5) | silah tablosuna göre |
| | Kamera shake (Impulse) amplitüd / süre | 0.15 / 0.12 s (hafif), 0.25 / 0.15 s (ağır) |
| | SFX pitch randomizasyonu | ±%8 |
| | Vuruş partikülü | 6–10 parçacık, ömür 0.25 s |
| Kritik | Damage number ölçeği | ×1.5, sarı-turuncu (#FFC233) |
| | Zoom-punch | +%3 orthographic, 0.10 s ease-out |
| | Ek SFX | Ayrı kritik "ping" |
| **Damage number** | Yaşam süresi | 0.7 s |
| | Hareket | Yukarı 1.2 u, ease-out; yatay sapma ±0.3 u |
| | Alfa solma | Son 0.25 s |
| | Birleştirme penceresi | Aynı hedefe 0.15 s içinde gelen sayılar toplanır |
| | Renkler | Normal beyaz, kritik sarı, element kendi rengi, oyuncu hasarı kırmızı (#E23C3C) |
| Oyuncu hasar aldı | Kırmızı vignette pulse | 0.35 s, alfa 0.45 → 0 |
| | Chromatic aberration | 0.20 s, değer 0.6 → 0 |
| | Sprite flaşı | 100 ms beyaz-kırmızı |
| | İ-frame yanıp sönme | 8 Hz, alfa 0.4/1.0, 0.8 s |
| | Shake | 0.5 amp / 0.25 s |
| | Can barı "sarı gecikme" | Gecikme 0.3 s, ardından 0.6 s'de yakınsar |
| Düşük can <%25 | Kalıcı vignette | alfa 0.25, nabız 1 Hz |
| | Kalp atışı SFX | −18 dB, 1 Hz |
| Dash | After-image | 4 hayalet, 0.04 s aralık, alfa 0.5 → 0, 0.25 s |
| | Toz partikülü | 5 parçacık / başlangıç |
| | Whoosh SFX | Pitch ±%5 |
| Düşman öldü | Hitstop | 70 ms |
| | Parçalanma | 12–18 parçacık |
| | Son düşman slow-mo | timeScale 0.25, 0.3 s, ease-in/out |
| Boon seçildi | Ekran flaşı | Kart rengi, 0.15 s, alfa 0.35 |
| | Aura burst | 0.4 s, oyuncuda halka |
| Oda temizlendi | Banner | 1.2 s, slam 0.15 s |
| Oda geçişi | Diagonal wipe | 0.5 s çıkış + 0.5 s giriş |
| Erişilebilirlik | Shake % (0–100), flaş azaltma, damage number aç/kapa, vignette yoğunluğu | Varsayılan 100% / kapalı / açık / 100% |

---

## 14. Görsel Stil

### 14.1 Palet (16 renk)

| # | Hex | Rol |
|---|---|---|
| 1 | `#14101A` | Outline / en koyu gölge (tüm sprite'larda ortak) |
| 2 | `#B3202A` | Kahraman pelerini (koyu kızıl) |
| 3 | `#FF7A1F` | Kor-turuncu şerit, **Ateş**, UI vurgu rengi |
| 4 | `#2A1418` | Kahraman kapüşonu / iç gölge |
| 5 | `#1B1522` | UI arka plan |
| 6 | `#2E2438` | UI panel |
| 7 | `#F2E8D5` | UI metin (kırık beyaz) |
| 8 | `#6B4A2B` | Düşman: çürük odun/kabuk (Bölge 1) |
| 9 | `#4F8F3A` | Düşman: spor/orman yeşili |
| 10 | `#8BD936` | **Zehir** |
| 11 | `#7FD8F5` | **Buz** |
| 12 | `#F6F063` | **Şimşek** |
| 13 | `#D8D2C4` | Nadirlik: **Sıradan** |
| 14 | `#3FA7FF` | Nadirlik: **Nadir** |
| 15 | `#B452F0` | Nadirlik: **Epik** |
| 16 | `#FFB020` | Nadirlik: **Efsanevi** (animasyonlu parıltı ile Şimşek'ten ayrışır) |

Ek durum renkleri (palet dışı, sadece UI): hasar kırmızı `#E23C3C`, şifa yeşil `#4CD97B`.

### 14.2 Boyutlar ve kurallar

| Konu | Kural |
|---|---|
| PPU | 16; Point filter; sıkıştırmasız; mipmap kapalı |
| Kahraman tuvali | **40×40 px** (içerik ~28–32 px); 4 yön (üst/alt/yan; sol = flip) |
| Düşman boyut sınıfları | Küçük 24–32, Orta 40, Büyük 64, Boss 96–128 |
| Outline | 1 px, `#14101A` dış, **selektif** (iç gölge renkleri paletten); elit düşmanlar +1 px turuncu dış çizgi |
| Işık yönü | Sol-üst; ışık sprite tarafında açık, sağ-alt koyu |
| Silüet okunabilirliği | Oyuncu pelerini (kızıl/turuncu) arka planın (yeşil/gri) karşısında yüksek kontrast; düşman mermileri parlak ve kısa |
| Tile | 16×16, 47-blob Rule Tile hedefi |
| Hero sprite | Zaten üretildi (kapüşonlu, koyu kızıl pelerin, turuncu şerit); animasyon seti: idle 4, walk 6, dash 3, attack 7, hit 3, death 8 |

### 14.3 Biome aydınlatma

| Bölge | Global ışık | Ek ışık | Post-processing |
|---|---|---|---|
| Çürükorman | Sıcak yeşil-amber, yoğunluk 0.85 | Yaprak arası god-ray sprite'ları, ateş böceği ışıkları | Bloom düşük, vignette 0.2 |
| Batık Mahzenler | Soğuk mavi-gri, 0.35 | Meşale spot (turuncu, r 5) + Shadow Caster 2D, su yansıması | Bloom orta, vignette 0.35 |
| Kül Derinlikleri | Kırmızı-turuncu, 0.55 | Lav emisyonu, ember partikülleri | Bloom yüksek, chromatic aberration hafif |
| Taht Salonu | Siyah-bordo, 0.4 | Mum ışıkları (söndürülebilir), beyaz-kırmızı spot | Vignette 0.45, kontrast artışı |
| Kalbin Çekirdeği | Kırmızı-mor, nabız animasyonlu | Nabız halkaları | Bloom yüksek |
| Hub | Sıcak turuncu, 0.7 | Ortada kamp ateşi, titreşimli spot | Bloom orta |

---

## 15. Ses Yönü

ElevenLabs prompt'ları için İngilizce yönerge: format `[genre], [tempo/BPM], [instrumentation], [mood], [loop], [length]`.

### 15.1 Müzik

| Parça | Stil | Tempo | Enstrüman | Ruh hali | Katman |
|---|---|---|---|---|---|
| Ana menü | Dark ambient folk, synth drone | 70 BPM | Düşük bas, ince gitar, çan | Kasvetli, davetkâr | Loop, 90 s |
| Hub | Sıcak akustik, çıtırtılı ateş | 85 | Gitar, hafif flüt, davul | Sığınak | Loop, 120 s |
| Çürükorman (keşif/combat) | Folk metal-lite, organik | 90 / 125 | Ağaç davul, tahta flüt, çello | Ürkütücü doğa | 2 katman (keşif + combat) |
| Batık Mahzenler | Dark ambient + dungeon synth | 75 / 110 | Org, su damlası, zincir perküsyon | Boğucu | 2 katman |
| Kül Derinlikleri | Industrial + choir | 100 / 140 | Distorted bas, koro, anvil | Yoğun ısı | 2 katman |
| Taht Salonu | Orkestral gothic | 80 / 130 | Org, keman, koro | Görkemli korku | 2 katman |
| Boss: Grumhal | Heavy folk, tribal | 115 | Orman davulları, boynuz, düşük koro | Vahşi, kral | 3 katman (faz başı +1) |
| Boss: Vharok | Metalik, ritmik | 105 | Metal perküsyon, zincir, düşük org | Sonsuz nöbet | 3 katman |
| Boss: Seraphel | Ritüel koro + ateş | 95 | Soprano, gong, çıtırdayan ateş | Trajik | 3 katman |
| Boss: Morvane | Dramatik orkestral | 120 | Tam orkestra, org, koro | Gurur ve yalnızlık | 3 katman |
| Boss: Kalp | Ambient-pulse | 60 (kalp atışı ile senkron) | Kalp atışı, ses sentezi | Kırılgan | 3 katman |
| Zafer | Kısa fanfar | 90 | Org, boru | Acı-tatlı | 20 s |
| Ölüm stinger | Düşen tonlama | — | Çan, sub bas | Çaresiz | 4 s |
| Credits | Folk balad | 70 | Gitar, keman, ses | Hüzünlü umut | 120 s |

### 15.2 SFX kuralları

| Kural | Değer |
|---|---|
| Üslup | Tok, düşük frekanslı vuruşlar; pixel dünyaya uyan "chunky" ses; abartılı sub yok |
| Varyasyon | Her SFX için 3–4 varyasyon, pitch ±%8, volume ±%10 |
| Aynı SFX limiti | 0.05 s içinde 1 (spam önleme), eşzamanlı ≤ 4 |
| Boss sesleri | Her saldırı için ayırt edici "tell" sesi (telegraph başı) |
| Telegraph | Her tehdit için kısa, yükselen tonlu uyarı sesi, 0.3–0.5 s |
| LUFS hedefi | SFX −16, Müzik −18, Voice −14, UI −20 |
| Ambiyans | Hub: ateş çıtırtısı; Orman: rüzgâr + kuş; Mahzen: su damlası + yankı; Lav: kaynama + gürleme |
| Sessizlik kullanımı | Boss intro'da müzik kesilir; yalnızca uğultu |

---

## 16. UI Ekran Listesi

| # | Ekran | Özet |
|---|---|---|
| 1 | Splash | EmberWick Games + oyun logosu, atlanabilir |
| 2 | Ana menü | Parallax pixel sahne; Oyna / Ayarlar / Kredi / Çıkış |
| 3 | Kayıt slotları | 10 slot; boş: Yeni Oyun; dolu: profil, süre, ilerleme, silah ikonları, %, Devam/Sil("SİL" yaz)/Yeniden Adlandır |
| 4 | Hub HUD | Kor/BK sayacı, etkileşim ipuçları |
| 5 | Run HUD | Can barı (gecikmeli), dash şarjları, yetenek radial, silah, altın, mini harita, boon ikonları |
| 6 | Boon seçimi | 3 kart, reroll, nadirlik çerçevesi |
| 7 | Pause | Devam / Ayarlar / Run Bilgisi / Kodeks / Ana Menü / Çık |
| 8 | Ayarlar | Ses, Görüntü, Kontroller (rebinding), Oynanış (dil, shake, flaş) |
| 9 | Ölüm / run özeti | "ÖLDÜN", kaynak, süre, oda, hasar, boon'lar, Kor sayımı |
| 10 | Zafer + credits | Sinematik + credits |
| 11 | Kodeks | Sekmeli ansiklopedi |
| 12 | Kalıcı Güç Sunağı | Tier ağacı, kilit/açık, satın alma animasyonu |
| 13 | Boss intro | Letterbox, isim kartı, diyalog kutusu |
| 14 | Shop / Event / Fountain | Seçim paneli, fiyat etiketi |
| 15 | Silah rafı (Hub) | Silah + aspekt seçimi |

Font: pixel font + Türkçe glif zorunlu (BoldPixels'e ç ğ ı İ ö ş ü eklenecek veya yeni TMP atlas).

---

## 17. Açık Sorular (Sahip Kararı)

| # | Soru | Öneri |
|---|---|---|
| 1 | Final oyun adı? | "Sönmeyen Kor" veya "Küllerin Gezgini" |
| 2 | Kahraman konuşsun mu? | Sessiz kalsın, iç ses hub'da yeterli |
| 3 | Küfür seviyesi (Steam yaş sınırı)? | Hafif/orta; sansür modu ayarı eklensin mi? |
| 4 | Bölge 4 (Taht Salonu) kaç oda? | 3 oda + boss (kısa) |
| 5 | Run içi silah değiştirme serbest mi? | Evet, ama E ile ve slot başına tek silah + bulunan |
| 6 | İkinci silah yuvası var mı? | Hayır, tek silah (basitlik) |
| 7 | Sunak maliyetleri çok mu yüksek? | Faz 10'da telemetriyle |
| 8 | Co-op? | Kapsam dışı (v1.0 sonrası) |
| 9 | Dil: yalnızca TR+EN mi? | Başlangıçta TR/EN |
| 10 | Müzik: ElevenLabs Music erişimi var mı? | Yoksa mevcut 3 lisanslı parça geçici |
| 11 | Mevcut müzik lisansları belirsiz | Doğrulanana kadar geçici; ElevenLabs ile değiştir |
| 12 | Lanet seviyesi 8 sayısı doğru mu? | Evet, 3 mühür L2/L4/L6 |
| 13 | Boss'lar için seslendirme dil/aksan? | Derin erkek/kadın tonları, TR |
| 14 | Mevcut `mystic_woods` orman tile'ları son görsel dil olarak kalsın mı? | Bölge 1'de kalsın, diğer bölgeler PixelLab |
| 15 | Hub boyutu ve NPC sayısı genişleyebilir mi? | 3 NPC ile başla, 5'e çıkabilir |
