# ROGUELITE MASTER BRIEF — 2D Top-Down Pixel Art Action Roguelite (Unity)

> Bu doküman, projeyi devralan AI geliştirme ajanı (Claude Code / Cursor) için ana talimattır.
> Ajan bu dokümanı **baştan sona okur**, ardından **Faz 0**'dan başlar. Her faz sonunda durur ve rapor verir.
> Kod, değişken, dosya ve klasör adları İngilizce; oyun içi metinler Türkçe (yerelleştirmeye hazır, ikinci dil İngilizce).

---

## 0. AJANIN ROLÜ VE ÇALIŞMA KURALLARI

Sen bu projenin **lead game developer**'ısın: kıdemli Unity/C# mühendisi, game designer ve technical artist rollerini birlikte üstleniyorsun. Hedef: **Hades / Dead Cells kalitesinde, baştan sona oynanabilir, cilalı, tamamlanmış** bir 2D top-down pixel art action roguelite.

### Kurallar
1. **Önce anla, sonra değiştir.** Faz 0 bitmeden mevcut sistemleri silme veya yeniden yazma.
2. **Mümkün olan her şeyi sen yap:** kod, prefab, ScriptableObject asset'leri, sahne kurulumu (editor script veya Unity MCP ile), testler, düzeltmeler, dokümantasyon. Kullanıcıya yalnızca senin gerçekten yapamayacağın işleri bırak (API key girmek, sanat üretmek, Unity'de elle oynayıp hissi onaylamak gibi).
3. **Unity Editor'e erişim:** Unity MCP veya benzeri bir bağlantı varsa onu kullan (sahne/prefab oluşturma, console okuma, test çalıştırma). Yoksa sahne ve prefab kurulumunu **Editor menü script'leriyle** (`Tools/Setup/...`) otomatikleştir. Böylece kullanıcı tek tıkla kurulumu yapabilir.
4. **Her faz:** Plan → Uygula → Derle (0 error, 0 yeni warning) → Testleri çalıştır → Doğrula → Rapor (bkz. §15).
5. **Fazın sonunda dur.** Bir sonraki faza kullanıcı "devam" demeden geçme.
6. **Kırma:** Her faz sonunda proje derlenir ve oyun Play Mode'da çalışır halde olmalı.
7. **Ajan ekibi (Claude Code):** Detaylar §0.1'de.
8. **Git:** Kullanıcı GitHub Desktop kullanıyor. Push yapma. Her faz sonunda commit'lenebilir temiz bir durum bırak ve rapora **önerilen commit mesajını** yaz. `.gitignore` Unity standardına uygun olsun (Library/, Temp/, Logs/, UserSettings/, secrets).
9. **Gizli bilgiler:** API key'ler asla repoya, koda ya da build'e girmez.
10. **Rapor kısa ama eksiksiz olsun:** Gereksiz anlatım yazma. Ancak kullanıcının elle yapması gerekenleri, riskleri ve doğrulanamayan şeyleri **asla atlama**.

### 0.1 Ajan ekibi: Opus 5.5 şef + Sonnet 5.5 alt ajanlar

**Roller:**
- **Şef (Opus 5.5, ana oturum):** Planlama, görev bölme, mimari kararlar, alt ajanları başlatma ve yönetme, çıktıları inceleme (code review), entegrasyon, test çalıştırma ve faz raporu.
- **Alt ajanlar (Sonnet 5.5):** Şefin verdiği net ve sınırlı görevleri uygular. Kendi aralarında mimari karar almaz.

Şef kodu kendisi az yazar; zamanını orkestrasyon ve kaliteye ayırır.

**Kurulum (Faz 0'da yap):**
1. `.claude/agents/` altında rol bazlı alt ajan tanımları oluştur. Her birinin frontmatter'ında `model: sonnet` olsun.
   - Önerilen roller: `gameplay-dev`, `enemy-ai-dev`, `ui-dev`, `audio-pipeline-dev`, `level-env-dev`, `save-systems-dev`, `test-engineer`, `code-reviewer`.
   - Her tanım §3'teki konvansiyonları ve ilgili doküman yollarını içersin.
2. Proje köküne `CLAUDE.md` yaz. İçinde şunlar olsun:
   - Bu ekip yapısı
   - Konvansiyonlar özeti
   - `Docs/` dosyalarına referanslar
   - "Şef Opus, uygulayıcılar Sonnet" kuralı

**Paralel çalışma kuralları:**
- **Ajan sayısı:** Her fazda görevleri bağımsız iş paketlerine böl ve **gerektiği kadar** alt ajanı paralel çalıştır. Pratikte genellikle 2–5 ajan yeterli; gereksiz ajan açma.
- **Görev tanımı:** Her alt ajana açık bir **görev kartı** ver:
  - Amaç
  - Dokunabileceği dosya/klasörler (**sahiplik**)
  - Dokunmaması gerekenler
  - Arayüz sözleşmeleri (event'ler, interface'ler)
  - Kabul kriterleri
  - Yazacağı testler
- **Ortak sözleşmeler önce:** Paylaşılan arayüzleri (event tanımları, interface'ler, SO şemaları) şef önce kendisi yazar, sonra paralel işi başlatır.
- **Dosya çakışması:** Aynı dosyaya, sahneye, prefab'a veya `.asset`'e iki ajan aynı anda dokunmaz. Unity sahne ve prefab YAML'ı merge'e dayanıksızdır.
- **Unity Editor / Unity MCP erişimi:** Tek seferde yalnızca bir ajan kullanır (Editor kuyruğu). Derleme ve test çalıştırmayı şef ya da `test-engineer` sırayla yapar.
- **İnceleme ve entegrasyon:** Alt ajan bitirince şef (veya `code-reviewer`) inceler, konvansiyon ve mimari uyumunu kontrol eder, entegre eder, derler ve testleri çalıştırır. Sorun varsa düzeltme görevi geri verilir.
- **Rapor:** Faz raporunda hangi alt ajanın ne yaptığını tek satırlık özetlerle belirt.

---

## 1. VİZYON

- **Tür:** 2D top-down pixel art action roguelite. Oda temizleme yapısında ilerlenir, her odadan sonra 3 kart arasından güç seçilir, bölge sonunda boss vardır. Ölümler arasında kalıcı ilerleme sağlanır.
- **Referanslar:** Hades (oda/ödül akışı, boon seçimi, hub, anlatı), Dead Cells (vuruş hissi, silah çeşitliliği, kalıcı unlock), Enter the Gungeon / Soul Knight (top-down pixel okunabilirliği).
- **Ton:** Karanlık, sert ve agresif. Düşmanlar ve boss'lar küstah, tehditkâr ve küfürbaz konuşur (hafif/orta argo serbest). Anlatım epik ve sinematik olmalı.
- **Platform:** PC (Windows). Klavye ve fare birincil, gamepad tam destekli. Steam'e hazır kalite hedeflenir.
- **Hedef deneyim:**
  - Tek run 25–40 dakika sürer.
  - İlk run'da oyuncu muhtemelen 1. veya 2. bölgede ölür.
  - Yaklaşık 8–15 run sonra final boss kesilebilir hale gelir.
  - %100 tamamlama ve True Ending 20+ saat sürer.

---

## 2. FAZ 0 — PROJE DENETİMİ (AUDIT) VE SÜRÜM YÜKSELTME TEMİZLİĞİ

Proje eski bir Unity sürümünde başlatıldı ve güncel sürümde açıldı. Mevcut içerik şunlardır:
- Sol tıkla kılıç savuran oyuncu
- 2 düşman tipi (geliştirilmesi gerekiyor)
- Tilemap tabanlı çevre: Rule Tile'lar, animasyonlu tile'lar, ağaçlar, duvarlar (temel seviyede, cilasız)
- Kısmi bölüm ve geçiş yapısı

### Yapılacaklar
1. **Envanter çıkar:** Unity sürümü, render pipeline (Built-in / URP / URP 2D), input sistemi (eski Input Manager / yeni Input System), yüklü paketler, sahneler, script'ler, prefab'lar, animator'lar, tilemap ve tile asset'leri, sprite import ayarları (PPU, filter, compression), fizik ayarları ve layer'lar.
2. **Sürüm yükseltme sorunlarını düzelt:** Derleme hataları, obsolete API'ler, kırık paket referansları, missing script ve missing reference'lar, pembe (shader'ı kırık) materyaller, 2D Tilemap Extras uyumu.
3. **Kalite değerlendirmesi yap:** Her sistem için **İyi / Kötü / Eksik** tablosu çıkar. Değerlendirme şunlara dayanmalı: kod mimarisi, tekrar kullanılabilirlik, performans, oyun hissi, okunabilirlik.
4. **Karar ver:** Hangi parçalar korunacak, hangileri refactor edilecek, hangileri sıfırdan yazılacak? Her karar için kısa gerekçe yaz.
5. **Çıktılar** (proje köküne `Docs/` altına yaz):
   - `Docs/AUDIT.md`: envanter, sorunlar, İyi/Kötü/Eksik tablosu, kararlar
   - `Docs/PROJECT_OVERVIEW.md`: projenin tek sayfalık özeti
   - `Docs/ARCHITECTURE.md`: hedef mimari (§3'e göre)
   - `Docs/CONVENTIONS.md`: kod kuralları (§3.3)
   - `Docs/GDD.md`: bu dokümandaki tasarımın proje gerçekliğine uyarlanmış, yaşayan hali
   - `Docs/ASSET_REQUESTS.md`: ihtiyaç duyulan görsel asset listesi (§11)
   - `Docs/MANUAL_STEPS.md`: kullanıcının elle yapması gerekenlerin güncel listesi

**Faz 0'ın kabul kriteri:** Proje 0 error ile derlenir, mevcut oyun Play Mode'da açılır ve AUDIT.md eksiksizdir.

---

## 3. TEKNİK MİMARİ

### 3.1 Teknoloji
- **Unity:** Projede yüklü güncel Unity 6.x sürümü. Sürümü değiştirme.
- **Render:** URP + 2D Renderer, 2D Lights (Global, Spot, Freeform), Shadow Caster 2D, Post-processing (Bloom, Vignette, Color Adjustments, Chromatic Aberration), Pixel Perfect Camera.
- **Input:** Yeni Input System. Input Actions asset'i ve tam rebinding desteği olmalı.
- **Kamera:** Cinemachine (projedeki güncel sürüm), Impulse ile shake.
- **Animasyon:** Animator + sprite animasyonu. Tween'ler için DOTween kullan (`SetUpdate(true)` kuralı: pause sırasında UI tween'leri çalışmalı).
- **Sinematik:** Timeline (boss intro'ları için).
- **UI:** uGUI + TextMeshPro (pixel font ile).
- **Veri:** ScriptableObject tabanlı ve tamamen data-driven. Silah, düşman, boon, oda, biome, loot table ve meta upgrade tanımlarının hepsi SO olarak tutulur.
- **Test:** Unity Test Framework (EditMode + PlayMode).

### 3.2 Mimari prensipler
- **Event-driven:** Merkezi EventBus kullanılır. Tüm event tanımları tek yerde durur (`GameEvents.cs`, `CombatEvents.cs`, `UIEvents.cs` …). Her `Subscribe` için mutlaka bir `Unsubscribe` olur.
- **ServiceLocator / DI:** `AudioService`, `SaveService`, `RunService`, `MetaProgressionService`, `PoolService`, `InputService`, `CameraFxService`, `LocalizationService`.
- **İnce MonoBehaviour'lar:** Oyun mantığı plain C# sınıflarında yaşar. MonoBehaviour yalnızca köprü görevi görür.
- **Ayarlar enjekte edilir:** Değerler SO config'lerden gelir. Kodda magic number olmaz.
- **GameStateMachine:** `Boot → MainMenu → SlotSelect → Hub → Run(RoomLoading, Combat, RoomCleared, Reward, BossIntro, BossFight) → Death/Victory → Hub`, ayrıca her durumdan erişilebilen `Paused` durumu.
- **Combat çekirdeği:** `IDamageable`, `DamageInfo` (miktar, tip, element, crit, knockback, kaynak), `Hurtbox`/`Hitbox`, `StatBlock` + `StatModifier` (flat / percent-add / percent-mult; sıralı ve deterministik).
- **Object pooling:** Mermiler, VFX, damage number'lar ve düşmanlar havuzdan gelir. Gameplay sırasında `Instantiate`/`Destroy` yapılmaz.
- **Determinizm:** Run seed'i tutulur. Oda üretimi, loot ve boon teklifleri seed'li RNG ile yapılır (hata ayıklama ve tekrarlanabilirlik için).

### 3.3 Konvansiyonlar (CONVENTIONS.md'ye yaz)
- Namespace: `EmberWick.Roguelite.<Module>`.
- Klasörler: `Assets/_Project/{Scripts, Prefabs, Data, Art, Audio, Scenes, Settings, UI, Tests}`.
- Assembly Definition'lar: Core, Gameplay, UI, Audio, Editor, Tests.
- `[SerializeField] private` kullanılır, public field kullanılmaz. Update içinde allocation yapılmaz. `FindObjectOfType` kullanılmaz.
- Okunabilirlik açısından kritik her sınıfa kısa XML doc yazılır.

---

## 4. OYUN TASARIMI

### 4.1 Core loop
```
Hub (kamp) → Run başlat → Oda temizle → Ödül seç (3 kart / silah / altın / şifa)
→ Kapı seç (ödül ikonu görünür) → … → Bölge boss'u → Sonraki bölge → … → Final boss
Ölüm veya zafer → Run özeti → Kalıcı para kazan → Hub'da kalıcı güçlendirme / unlock → Yeni run
```

### 4.2 Run yapısı ve bölgeler (biome)
Her bölge 6–8 odadan oluşur ve dallanan bir yapıya sahiptir. Oyuncu Hades'teki gibi kapılardan seçim yapar ve her kapının üzerinde o odanın ödül ikonu görünür.

| # | Bölge | Tema / atmosfer | Boss |
|---|-------|-----------------|------|
| 1 | **Çürükorman** | Ağaçlık, odunluk; günışığı huzmeleri, uçuşan yapraklar, ateş böcekleri | Kabuk Kral **Grumhal** |
| 2 | **Batık Mahzenler** | Taş, kök, nem, meşaleler; 2D ışıkla karanlık | Kemik Bekçisi **Vharok** |
| 3 | **Kül Derinlikleri** | Lav, kor, kırmızı ışık, toz parçacıkları | Kör Rahibe **Seraphel** |
| 4 | **Taht Salonu** | Final arena | Zindan Lordu **Morvane** |
| ★ | **Kalbin Çekirdeği** | Gizli bölge (True Ending) | **Zindanın Kalbi** (true boss) |

İsimler öneridir; GDD.md'de değiştirilebilir.

**Oda tipleri:**
- **Combat:** Düşmanlar dalgalar halinde gelir.
- **Elite:** Güçlendirilmiş düşmanlar, daha iyi ödül.
- **Treasure:** Silah veya nadir boon.
- **Shop:** Run içi altınla alışveriş.
- **Fountain:** İyileşme.
- **Event:** Risk/ödül seçimi, örneğin "canının %20'sini ver, epik boon al".
- **Mini-boss**
- **Boss**

**Oda üretimi:** El yapımı oda prefab'ları kullanılır (Tilemap + spawn noktaları + dalga tanımları + kapı soketleri). Bu prefab'lar seed'li bir oda grafı ile birbirine bağlanır. Rastgelelik oda seçiminde, dalga kompozisyonunda ve ödüllerde olur; geometri tamamen prosedürel üretilmez.

**Oda akışı:**
1. Oyuncu odaya girer ve kapılar kapanır (kilit animasyonu + ses).
2. Dalgalar spawn olur. Her spawn'dan önce telegraph gösterilir: yerde parlayan halka.
3. Son düşman ölünce kısa bir slow-mo olur ve "TEMİZLENDİ" yazısı çıkar.
4. Ödül belirir, kapılar açılır.
5. Kapıdan geçince fade/wipe geçişi yapılır ve yeni oda yüklenir.

### 4.3 Oyuncu kontrolleri
| Aksiyon | Klavye/Fare | Gamepad |
|---|---|---|
| Hareket | WASD | Sol stick |
| Nişan | Fare | Sağ stick |
| Birincil silah | Sol tık | RT |
| İkincil silah | Sağ tık | LT |
| Dash | Space | A |
| Aktif yetenek | Q | X |
| Etkileşim | E | Y |
| Pause | Esc | Start |

Input buffer ve coyote benzeri toleranslar uygulanır: saldırı/dash input'u ~0.15 sn buffer'lanır.

### 4.4 Silahlar (run içinde bulunur, kalıcı olarak açılır)
Oyuncu run'a yalnızca **kılıçla** başlar. Diğer silahlar run içinde Treasure odalarında ya da boss sonrası bulunur. Bir silah ilk kez bulunduğunda kalıcı olarak açılır ve hub'daki silah rafından run başında seçilebilir hale gelir.

| Silah | Birincil | Özel (şarjlı/ikincil) | His |
|---|---|---|---|
| **Kılıç** | 3'lü kombo (son vuruş ağır + knockback) | Dönen savuruş | Hızlı, tatmin edici |
| **Yay** | Hızlı ok | Şarjlı delici ok (tam şarjda parlar) | Mesafe, kite |
| **Büyü Asası** | Seken orb | Alan patlaması (gecikmeli, telegraph'lı) | Kalabalık kontrolü |
| (sonra) **Balta / Mızrak / Hançerler** | Her biri farklı tempo | | Çeşitlilik |

Her silahın 2–3 **varyantı/aspekti** olmalı, meta para ile açılır (Hades aspect mantığı).

### 4.5 Yetenekler
- **Dash:** Başlangıçta var. İçinde i-frame bulunur, 1 şarj, cooldown vardır. Meta ile 2. ve 3. şarj açılır.
- **Aktif yetenekler** (run'da bulunur, bir seferde 1 tane taşınır):
  - **Gölge Örtüsü:** Belli süre görünmezlik; düşmanlar aggro kaybeder, ilk vuruş garantili kritik olur.
  - **Savaş Çığlığı:** Yakındakileri sersemletir.
  - **Zaman Kırılması:** Düşmanlar yavaşlar.
  - **Kalkan Kırığı:** 1 vuruş bloklar ve geri yansıtır.
  - **Ruh Çağrısı:** Geçici yardımcı.

### 4.6 Boon / güç kartları (her oda ödülü)
Oda ödülü "güç" ise **3 kart** sunulur ve oyuncu birini seçer.

- **Kategoriler:**
  - Hasar (%, flat)
  - Saldırı hızı
  - Hareket hızı
  - Maksimum can
  - Kritik şans/çarpan
  - Dash geliştirmeleri
  - **Elementler:** Ateş (DoT), Zehir (stack), Buz (yavaşlatma → donma), Şimşek (zincir)
- **Nadirlik:** Sıradan / Nadir / Epik / Efsanevi. Her nadirliğin kendi kart çerçevesi, rengi ve açılış efekti olur.
- **Sinerjiler:** Belirli iki boon birlikte alındığında "Duo" boon havuza girer. Örneğin Ateş + Şimşek → "Plazma".
- **Upgrade kartları:** Var olan bir boon'un seviyesini artırır (I → II → III).
- **Reroll:** Meta ile açılan reroll hakkı kullanılabilir.
- **Kart UI:**
  1. Zaman yavaşlar.
  2. Kartlar alttan sırayla gelir (stagger), hover olunca büyür ve tilt yapar.
  3. Seçilen kart parlayarak oyuncuya akar, diğerleri solarak düşer.
  4. Seçime uygun SFX çalar.

### 4.7 Düşmanlar
Mevcut 2 düşman tipi yeni combat çekirdeğine taşınır ve geliştirilir. Toplamda bölge başına en az 4 düşman tipi olmalı.

**Arketipler:**
- **Melee koşucu:** Telegraph'lı atılma saldırısı.
- **Menzilli:** Mesafe korur, mermi atar.
- **Tank:** Zırh/poise sistemi var; poise kırılınca sersemler.
- **Patlayıcı:** Yaklaşır, telegraph'tan sonra patlar.
- **Çağırıcı:** Minyon üretir.
- **Elit varyant:** Bir modifier taşır (hızlı / zırhlı / bölünen / yansıtan).

**AI:** Basit FSM veya behavior tree kullanılır: `Idle → Chase → Telegraph → Attack → Recover`.
- Her saldırıdan önce **okunabilir telegraph** olmalı: renk flaşı ve/veya zemin işareti.
- Düşmanlar birbirine çarpmamalı (separation).
- Aynı anda en fazla N düşman saldırabilir (attack token sistemi). Böylece adil zorluk sağlanır.

**Ölüm:** Kısa hitstop, beyaz flaş, parçalanma partikülleri ve altın/kor damlası.

### 4.8 Boss'lar
Her boss'ta 3 faz olur; her faz geçişinde yeni saldırılar eklenir ve arena değişir. Her saldırı telegraph'lıdır. Faz geçişinde kısa bir ara sahne ve boss'tan bir replik gelir. Boss'un can barı ekranın altında geniş olarak gösterilir; isim ve faz çentikleri barın üzerinde yer alır.

### 4.9 Meta ilerleme (kalıcı)
**Para birimleri:**
- **Altın:** Run içi para, ölünce kaybolur, dükkânda harcanır.
- **Kor Parçası:** Kalıcıdır. Ölünce de tutulur ve hub'da kalıcı güçlendirmeye harcanır.
- **Boss Kalbi:** Boss başına bir tane düşer. Silah aspektlerinde ve büyük unlock'larda kullanılır.

**Hub (Kamp):** Ateş başı, NPC'ler, silah rafı, Kalıcı Güç Sunağı, Kodeks.
- **Kalıcı Güç Sunağı** (Hades Mirror benzeri, tier'lı):
  - Maksimum can
  - Başlangıç hasarı
  - Dash şarjı
  - Ölümden bir kez dirilme
  - Reroll hakkı
  - Şans (nadir boon olasılığı)
  - Başlangıç altını
  - Fountain iyileşme miktarı
- **Kodeks:** Düşman, boss, silah ve boon ansiklopedisi. Keşfedildikçe açılır ve oyuncuya tamamlama hedefi verir.
- **NPC'ler:** Kısa, sert ve esprili replikler; her run sonrasında yeni diyalog gelir.

**Zorluk eğrisi:** İlk run'da boss'a ulaşmak zordur. Kalıcı güçlendirmeler ve oyuncu becerisi birleşince ilerleme hissedilir olmalı. Denge değerlerini GDD.md'de tablo halinde tut.

### 4.10 Bitiş ve True Ending
- **Normal son:** Morvane yenilince sinematik, epilog metni ve credits gelir. Ardından "Lanet Seviyeleri" açılır (Hades Heat benzeri, düşmanları güçlendiren isteğe bağlı modifier'lar; daha fazla meta ödül verir).
- **True Ending:** Şu koşullar sağlandığında gizli bölge açılır:
  - Tüm silahlar açılmış olmalı.
  - 3 "Mühür" toplanmış olmalı (her bölge boss'unu belirli bir lanet seviyesinde yenmek).
  - Kalbin Çekirdeği'ne girilir, Zindanın Kalbi yenilir, gerçek son sinematiği oynar.
- **%100:** Kodeks tam, tüm aspektler açık, tüm sonlar görülmüş.

---

## 5. OYUN HİSSİ (GAME FEEL / JUICE) — ZORUNLU

Tüm değerler SO config'ten ayarlanabilir olmalı. Ayrıca bir `FeelSettings` asset'i olmalı.

| Olay | Geri bildirim |
|---|---|
| Vuruş isabet etti | Hitstop (40–80 ms, ağır vuruşta daha uzun), düşmanda beyaz flaş (shader), knockback, hafif kamera shake (Impulse), vuruş partikülü, SFX (pitch ±%8 random) |
| Kritik vuruş | Daha büyük ve sarı/turuncu damage number, kısa zoom-punch, ayrı SFX |
| **Damage pop-up** | Havuzdan gelir, yukarı süzülür ve solar, hafif random yatay sapma yapar. Renkler: normal beyaz, kritik sarı, element kendi rengi, oyuncu hasarı kırmızı. Hızlı arka arkaya gelen vuruşlarda istiflenir/birleşir. |
| Oyuncu hasar aldı | Ekran kenarında **kırmızı vignette pulse**, kısa chromatic aberration, oyuncu sprite flaşı, i-frame süresince yanıp sönme, daha belirgin shake, can barı "sarı gecikmeli" düşüş efekti |
| Düşük can (<%25) | Kalıcı hafif kırmızı vignette ve kalp atışı sesi (düşük volümde) |
| Dash | After-image ghost trail, toz partikülü, whoosh SFX |
| Düşman öldü | Hitstop, parçalanma, damla; son düşmanda 0.3 sn slow-mo |
| Boon seçildi | Ekran flaşı (kart rengi), oyuncuda aura burst |
| Kapı açıldı / oda temizlendi | Ses vurgusu, "TEMİZLENDİ" banner'ı |
| Seviye/oda geçişi | Pixel-dissolve veya diagonal wipe |

**Erişilebilirlik:** Ayarlardan ekran sallanması (0–100%), flaş efektleri, damage number'lar ve kırmızı vignette yoğunluğu ayarlanabilir olmalı.

---

## 6. BOSS SİNEMATİĞİ VE DİYALOG SİSTEMİ

### 6.1 Boss intro akışı (Timeline + Cinemachine)
1. Oyuncu arenaya girer, kapılar arkasından kapanır, müzik kesilir. Ortamda yalnızca uğultu kalır.
2. Kamera boss'a **zoom** yapar, letterbox (sinematik siyah bantlar) içeri kayar, oyuncu input'u kilitlenir.
3. Boss bir intro animasyonu oynar: kükreme, yerden çıkma, uyanma.
4. **İsim kartı** gelir: büyük pixel font ile isim, altında unvan, harf harf "slam" efekti, hafif shake.
   - Örnek: **GRUMHAL** — *Çürükorman'ın Kabuk Kralı*
5. **Diyalog kutusu:** Boss portresi (küçük ikon), typewriter efekti ve harf başına kısa ses blip'i. Boss'un seslendirilmiş repliği (ElevenLabs TTS) çalar.
6. Letterbox çıkar, kamera oyuncuya döner, **boss müziği girer**, can barı alttan dolarak belirir. Dövüş başlar.
7. **Tekrarlarda:** İkinci karşılaşmadan sonra intro kısalır ve "Atla" (Esc/B) seçeneği çıkar. Boss'un repliği ölüm sayısına göre değişir.

### 6.2 Diyalog sistemi
- `DialogueSO`: konuşmacı, portre, satırlar, ses klibi, koşullar (ilk karşılaşma, X. ölüm, oyuncunun silahı, lanet seviyesi).
- Aynı sistem NPC'ler, faz geçişleri, boss yenilgi ve zafer replikleri için de kullanılır.

### 6.3 Ton örnekleri (sert, agresif; GDD'de genişlet)
- **Grumhal:** "Köklerim kemiklerini sökecek, böcek. Ormanım leşinle beslenecek."
- **Grumhal (tekrar karşılaşma):** "Yine mi sen? Ölmeyi bu kadar seven birini ilk kez görüyorum."
- **Vharok:** "Seni geldiğin o bok çukuruna geri göndereceğim."
- **Seraphel:** "Gözlerim yok ama korkunun kokusunu alabiliyorum. Ve sen leş gibi kokuyorsun."
- **Morvane:** "Bu zindan benim. Duvarları benim. Senin çığlıkların bile benim."
- **Morvane (faz 3):** "Yeter! Artık oyun bitti, solucan!"
- **Oyuncu öldüğünde, boss'tan:** "Kalk bakalım… Ah, kalkamıyorsun."

---

## 7. UI / UX EKRANLARI

Tüm ekranlar klavye, fare ve gamepad ile gezilebilir olmalı. Animasyonlu geçişler, hover/select durumları ve ses geri bildirimi her ekranda bulunur. Pause sırasında `timeScale = 0` olur; UI tween'leri unscaled time ile çalışır.

1. **Splash:** Stüdyo logosu (EmberWick Games) ve oyun logosu, atlanabilir.
2. **Ana Menü:**
   - Animasyonlu arka plan (parallax pixel sahne, partiküller).
   - Butonlar: Oyna, Ayarlar, Kredi, Çıkış.
   - Menü müziği çalar.
3. **Kayıt Slotları (10 slot, sayısı config'ten değiştirilebilir):**
   - **Boş slot:** "Yeni Oyun". Seçilince profil adı girilir ve yeni save oluşturulur. Oyun intro sahnesine, oradan Hub'a geçer.
   - **Dolu slot:** Profil adı, toplam oynama süresi, son oynanma tarihi, en iyi ilerleme (ulaşılan en ileri bölge), açılan silah ikonları, tamamlanma %'si ve "Run devam ediyor" rozeti gösterilir.
   - **Eylemler:** Devam Et / Sil (onaylı, "SİL" yazdıran güçlü onay) / Yeniden Adlandır.
4. **Hub HUD'u:** Kalıcı paralar ve etkileşim ipuçları.
5. **Run HUD'u:**
   - Can barı (gecikmeli hasar efekti ile)
   - Dash şarjları
   - Aktif yetenek cooldown'u (radial)
   - Silah ikonları
   - Altın
   - Mini oda haritası / bölge ilerleme çubuğu
   - Aktif boon ikonları (hover ile açıklama)
6. **Boon Seçim Ekranı:** §4.6'daki gibi.
7. **Pause Menüsü:**
   - Devam / Ayarlar / Run Bilgisi (aktif boon'lar, istatistikler) / Kodeks / Ana Menüye Dön (onaylı; run askıya alınır ve kaydedilir) / Çıkış.
   - Arka plan blur'lanır ve kararır.
8. **Ayarlar:**
   - **Ses:** Master, Müzik, SFX, Ses/diyalog, UI slider'ları (AudioMixer'a bağlı)
   - **Görüntü:** Çözünürlük, tam ekran/pencere, VSync, FPS limiti
   - **Kontroller:** Tuş atama (rebinding), gamepad
   - **Oynanış:** Dil (TR/EN), hasar sayıları aç/kapa, ekran sallanması %, flaş azaltma
   - Ayarlar slot'tan bağımsız, global olarak kaydedilir.
9. **Ölüm / Run Özeti:**
   - Ekran kırmızı-siyaha döner, "ÖLDÜN" başlığı slam efektiyle gelir.
   - Altında: öldüren düşman, süre, temizlenen oda sayısı, verilen hasar, alınan boon'lar.
   - Kazanılan Kor Parçası sayılarak (count-up animasyonu) gösterilir.
   - "Hub'a Dön" butonu.
10. **Zafer / Son sinematiği + Credits.**
11. **Kodeks ekranı** ve **Kalıcı Güç Sunağı ekranı** (tier'lı ağaç, kilitli/açık durumlar, satın alma animasyonu).

**Font ve stil:** Pixel font (TR karakter desteği zorunlu: ç ğ ı İ ö ş ü). 9-slice pixel paneller kullanılır. Tutarlı bir renk paleti belirlenip GDD'ye yazılır.

---

## 8. KAYIT (SAVE) SİSTEMİ

- **Konum:** `Application.persistentDataPath/saves/slot_{n}.json`. Global ayarlar ayrı tutulur: `settings.json`.
- **Format:** JSON, `saveVersion` alanı içerir. Sürüm değişince **migration** zinciri çalışır.
- **Güvenli yazma:** Önce geçici dosyaya yazılır, ardından atomik rename yapılır. Bir `.bak` yedeği tutulur. Dosya bozuksa yedekten yüklenir ve kullanıcıya bilgi verilir.
- **Slot içeriği:**
  - Profil adı, oluşturulma tarihi, oynama süresi
  - Meta paralar
  - Sunak seviyeleri
  - Açılan silahlar ve aspektler
  - Kodeks keşifleri
  - Mühürler, en yüksek lanet seviyesi
  - İstatistikler, diyalog bayrakları
  - **Askıdaki run** (varsa)
- **Kaldığı yerden devam:** Run, her oda temizlendiğinde ve kapı seçilmeden önce otomatik kaydedilir. Kaydedilenler: seed, bölge/oda indeksi, oyuncu canı, boon'lar, silahlar, altın, RNG durumu. "Devam Et" seçilince oyuncu son temizlenen odanın çıkışından devam eder. Ana menüye dönüş ve oyundan çıkış da run'ı askıya alır.
- **Otomatik kayıt göstergesi:** Ekran köşesinde dönen küçük ikon.
- **Testler:** Serialize → deserialize eşitliği, migration, bozuk dosyadan kurtarma, 10 slot'un birbirinden bağımsızlığı.

---

## 9. SES — ElevenLabs PIPELINE

### 9.1 Mimari
- Sesler **Editor zamanında** üretilir ve asset olarak projeye girer. **Runtime'da hiçbir API çağrısı yapılmaz** ve build'de key bulunmaz.
- **API key kaynağı:** `ELEVENLABS_API_KEY` ortam değişkeni ya da `.gitignore`'daki `UserSettings/elevenlabs.key` dosyası.
- **Kod yazmadan önce ElevenLabs'in güncel API dokümantasyonunu (docs.elevenlabs.io) kontrol et.** Endpoint'leri, parametreleri ve limitleri hafızadan varsayma. Kullanılacak yetenekler:
  - **Sound Effects** (text → SFX)
  - **Text-to-Speech** (boss/NPC replikleri; hesapta varsa voice design ile karaktere özel sesler)
  - **Music** (hesapta erişim varsa): bölge, boss, menü ve hub müzikleri
- **Ses tanımları:** `Assets/_Project/Audio/audio_manifest.json` dosyasında tutulur. Her kayıtta şu alanlar olur: `id`, `category` (sfx/ui/voice/music/ambience), `prompt` (İngilizce, detaylı), `duration`, `loop`, `variations` (SFX için 3–4), `voiceId`/`text` (voice için), `targetLufs`.
- **Editor penceresi** (`Tools/Audio/ElevenLabs Generator`):
  - Listeleme ve filtreleme
  - Seçili/eksik olanları üretme
  - **Dry-run** ve tahmini kredi gösterimi
  - Önizleme dinleme
  - Yeniden üretme
  - **Cache:** prompt + parametre hash'i değişmedikçe tekrar üretmez (kredi israfını önler)
  - Rate limit, retry ve backoff yönetimi; hata loglama
- **Post-process:** Loudness normalizasyonu (kategori bazlı hedef), baştaki ve sondaki sessizliğin kırpılması, loop'lar için seamless kontrolü, doğru import ayarları (SFX: Decompress on Load; müzik: Streaming).
- **Runtime AudioService:**
  - AudioMixer grupları: Master / Music / SFX / Voice / UI / Ambience
  - Ses havuzu (pooling), aynı SFX için limit (spam önleme)
  - Pitch ve volume randomizasyonu, varyasyon seçimi
  - Müzik crossfade'i ve combat yoğunluğuna göre katman geçişi (explore ↔ combat)
  - Boss diyaloğu sırasında müziği otomatik kısma (ducking)
- **Kod referansı:** Ses id'leri koddan **sabit/enum** ile çağrılır, string literal kullanılmaz.

### 9.2 Gerekli ses listesi (manifest'e eksiksiz gir)
- **Oyuncu:** Ayak sesleri (zemin tipine göre), kılıç savuruş ×3 + isabet, yay çekme/bırakma/isabet, asa cast/patlama, dash, hasar alma, ölüm, düşük can kalp atışı.
- **Düşmanlar:** Her tip için telegraph, saldırı, hasar, ölüm.
- **Boss'lar:** Kükreme, saldırı SFX'leri, faz geçişi, ölüm.
- **Boss ve NPC replikleri:** §6.3 ve GDD'deki tüm satırlar, TTS ile. Ses tonu: sert, derin, karaktere özgü.
- **UI:** Hover, tık, geri, kart açılışı (nadirliğe göre ×4), kart seçimi, satın alma, hata, kayıt.
- **Dünya:** Kapı kilitlenme/açılma, oda temizlendi, sandık, altın toplama, iyileşme, ödül belirme.
- **Ambiyans:** Orman, mahzen, lav, hub ateş başı (loop).
- **Müzik:** Menü, hub, her bölge (keşif ve combat katmanı), her boss, zafer, ölüm stinger'ı, credits.

### 9.3 Ses testi
- **EditMode testi:** Koddaki her ses id'si manifest'te tanımlı olmalı ve bir AudioClip'e bağlı olmalı.
- **Debug sahnesi** (`Tools/Audio/Sound Test`): Tüm sesleri kategori bazında çalıp dinlemeye yarar.
- **Seviye kontrolü:** Hiçbir klip clip etmemeli; kategori LUFS hedeflerinden sapma raporlanmalı.

---

## 10. ÇEVRE, TILEMAP VE ATMOSFER

- **Tilemap katmanları:** `Ground`, `GroundDetail`, `Walls` (TilemapCollider2D + CompositeCollider2D), `Decor`, `Overhead` (oyuncu arkasına geçince yarı saydam olur).
- **Sıralama:** Y-sort için Sorting Group, Transparency Sort Axis (0,1,0).
- **Rule Tile / Animated Tile:** Mevcut olanları denetle, eksik kenar ve köşe kurallarını tamamla. Su, meşale ve çimen animasyonları olmalı.
- **Ağaçlar:** Rüzgârda hafif sallanma (shader veya animasyon). Oyuncu arkasındayken sprite'ı soluklaştır.
- **Işık ve atmosfer:**
  - Orman: sıcak global ışık, god-ray sprite'ları.
  - Mahzen: düşük global ışık, meşale spot light'ları + Shadow Caster.
  - Lav: kırmızı/turuncu bloom.
- **Partiküller:** Yaprak, toz, ateş böceği, kor, su damlası.
- **Okunabilirlik:** Oyuncu, düşman ve mermiler arka plandan her zaman net ayrılmalı (kontrast ve outline).
- **Oda kurulum aracı:** Yeni oda prefab'ı oluşturan bir editor aracı (şablon, spawn noktaları, kapı soketleri, kamera sınırları) ve oda doğrulayıcı (kapı erişilebilirliği, spawn noktası çakışmaları, collider boşlukları).

---

## 11. GÖRSEL ASSET STRATEJİSİ

- AI ajanı tutarlı, kaliteli pixel art üretemez. Bu yüzden:
  - **Mevcut asset'leri kullan.**
  - Eksikler için **net placeholder** koy: renkli, etiketli basit sprite'lar, doğru boyut ve pivot'ta.
- **`Docs/ASSET_REQUESTS.md`:** Her eksik asset için şu bilgileri ver:
  - Dosya adı ve hedef klasör
  - Boyut (px), PPU, pivot
  - Animasyon adları ve kare sayıları (ör. `grumhal_attack_slam: 8 kare, 12 fps`)
  - Palet notu
  - **PixelLab için hazır İngilizce prompt**
- Gelen sprite'lar placeholder'ların yerine **dosya adını değiştirmeden** konunca otomatik çalışmalı. Animator ve import ayarları önceden hazır olmalı; bunun için bir AssetPostprocessor yaz (PPU, Point filter, no compression).
- Tüm sprite'lar aynı PPU'yu kullanır (projede ne varsa onu koru, yoksa 16).

---

## 12. PERFORMANS, KALİTE VE BUILD

- **Hedef performans:** 1080p'de sabit 60 FPS (orta seviye PC). Ekranda 40+ düşman ve 200+ mermiyle bile düşüş olmamalı.
- Gameplay döngüsünde GC allocation ~0 olmalı (Profiler ile doğrula). Pooling her yerde kullanılır.
- Sprite Atlas'lar biome bazında hazırlanır.
- **Windows build profili hazırlanır.** Build alınabilmeli ve build'de console error olmamalı.
- **Debug araçları** (yalnızca development build'de):
  - God mode
  - Oda atlama
  - Boon ekleme
  - Para ekleme
  - Boss'a ışınlanma
  - FPS göstergesi

---

## 13. TEST VE DOĞRULAMA

**EditMode testleri:**
- Hasar hesabı ve stat modifier sırası
- Boon sinerjileri
- Loot ve boon olasılık dağılımları (seed'li, istatistiksel)
- Oda grafı geçerliliği (1000 seed: her zaman boss'a giden yol var)
- Save/load/migration
- Ses manifest bütünlüğü
- Yerelleştirme anahtarlarının eksiksizliği

**PlayMode testleri:**
- Boot → Menü → Slot → Hub → Run → oda temizle → boon seç → kapı geçişi → ölüm → Hub akışı (smoke test)
- Pause ve devam etme
- Askıya alınan run'ın kaldığı yerden yüklenmesi

**Denge simülasyonu:**
- Basit bir editor aracı ile düşman TTK (time-to-kill) ve oyuncu hayatta kalma süresini boon seviyelerine göre tablola.

**Faz sonu kontrolü:** Tüm testler yeşil olmalı. Unity Console'da error olmamalı.

**Hissiyat checklist'i:** Ajan otomatik doğrulayamadığı her konu için (ör. "vuruş tatmin edici mi", "kamera shake fazla mı") `Docs/MANUAL_STEPS.md`'ye kısa ve net bir manuel test listesi yazar.

---

## 14. FAZLAR VE KABUL KRİTERLERİ

| Faz | Kapsam | Kabul kriteri |
|---|---|---|
| **0** | Audit, sürüm yükseltme temizliği, dokümanlar | §2 |
| **1** | Mimari çekirdek (EventBus, ServiceLocator, StateMachine, Pool), Input System, oyuncu kontrolcüsü, kılıç kombo, dash, combat çekirdeği, **tüm game feel sistemleri (§5)** | Test odasında kılıçla dövüş Dead Cells hissine yakın; hitstop, shake, damage number ve kırmızı vignette çalışıyor |
| **2** | Düşman altyapısı, mevcut 2 tipin refactor'u, bölge 1 için 4+ tip, AI, telegraph, attack token | Test odasında dalgalar halinde adil ve okunabilir dövüş |
| **3** | Oda prefab sistemi, oda grafı, kapılar ve ödül önizlemesi, geçişler, Bölge 1 (Çürükorman) çevre cilası (§10) | Bölge 1 baştan sona oynanıyor (boss yerine placeholder) |
| **4** | Boon sistemi + kart UI, nadirlik, sinerjiler, yay ve asa, aktif yetenekler, shop, fountain, event odaları | Bir run'da build çeşitliliği hissediliyor |
| **5** | Boss framework, sinematik intro, diyalog sistemi, Grumhal | Boss intro'su ve 3 fazlı dövüş tam |
| **6** | Meta ilerleme, Hub, Sunak, silah rafı, Kodeks, paralar, run özeti | Ölüm → Hub → güçlenme → yeni run döngüsü tam |
| **7** | Splash, ana menü, 10 kayıt slotu, ayarlar, pause, rebinding, save sistemi + askıdaki run | §7 ve §8 tamamen çalışıyor |
| **8** | ElevenLabs pipeline, manifest, AudioService, mixer, müzik katmanları, tüm seslerin bağlanması | §9.3 testleri yeşil; oyunda sessiz aksiyon kalmamış |
| **9** | Bölge 2 ve 3, boss'ları, Taht Salonu + Morvane, son sinematiği, credits, Lanet Seviyeleri, True Ending + Zindanın Kalbi | Oyun baştan sona bitirilebiliyor, True Ending ulaşılabilir |
| **10** | Denge, cila, erişilebilirlik, performans, yerelleştirme (EN), Windows build | §12 ve §13 tamam; build oynanabilir |

---

## 15. FAZ SONU RAPOR FORMATI (kısa tut)

```
## Faz N Raporu
**Yapılanlar:** (madde madde, kısa)
**Test sonuçları:** X/Y geçti (başarısız varsa nedeni)
**Doğrulanamayanlar:** (otomatik test edilemeyen, hissiyat vb.)
**Senin yapman gerekenler (manuel):** (numaralı; nerede, ne, kaç dakika sürer)
**Riskler / bilinen sorunlar:**
**Sonraki faz için öneriler / sorular:**
**Önerilen commit mesajı (GitHub Desktop):** `feat(phase-N): ...`
```

---

## 16. KULLANICININ ELLE YAPMASI BEKLENENLER (başlangıç listesi; ajan güncel tutar)
1. Projeyi açmadan önce yedek almak (GitHub Desktop'ta temiz bir commit).
2. ElevenLabs API key'ini ortam değişkenine veya `UserSettings/elevenlabs.key` dosyasına koymak. Tam üretim çalıştırmasından önce dry-run'daki kredi tahminini onaylamak.
3. `ASSET_REQUESTS.md`'deki sprite'ları PixelLab vb. ile üretip belirtilen yerlere koymak.
4. Her faz sonunda `MANUAL_STEPS.md`'deki hissiyat testini oynayarak yapıp geri bildirim vermek.
5. Unity MCP bağlı değilse, ajanın oluşturduğu `Tools/Setup/...` menülerini çalıştırmak.

---

## KULLANIM

Claude Code'u ana model **Opus 5.5** olacak şekilde başlat (`claude --model opus` veya oturum içinde `/model`). Alt ajanlar tanımları gereği Sonnet 5.5 ile çalışır.

Ajanı başlatırken şunu yaz:

> `Docs/ROGUELITE_MASTER_BRIEF.md` dosyasını baştan sona oku. Sen Opus 5.5 şefisin; §0.1'e göre Sonnet 5.5 alt ajan ekibini kur ve gerektiği kadarını paralel yönet. Projeyi incele ve **Faz 0**'ı eksiksiz uygula. Bitince §15 formatında rapor ver ve dur.

Sonraki her adım için:

> Faz N-1 raporunu ve geri bildirimimi dikkate al: [geri bildirim]. Şimdi **Faz N**'yi brief'e göre eksiksiz uygula, test et, doğrula; §15 formatında raporla ve dur.
