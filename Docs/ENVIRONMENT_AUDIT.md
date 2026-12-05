# EmberWick: Çevre Sanatı ve Level Design Denetimi

> Tarih: 2026-12-05 · Kapsam: Bölge 1 (Çürükorman), 10 oda + Hub · Mod: **salt okunur** (hiçbir asset değiştirilmedi)
> Kaynaklar: `ForestRoomsBuilder*` (9 dosya, ~2.900 satır), MysticWoods + New Assets + `_Project/Art/Environment`, `Temp/RoomPreviews/*.png`, oyun içi ekran görüntüleri, `World Desing Referances/` (8 görsel).
> Durum: **onay bekliyor**. Skill'ler henüz yazılmadı.

---

## 1. Mevcut pipeline analizi

```mermaid
flowchart LR
    S[Specs.cs<br/>10 elle yazılmış RoomSpec] --> P[Layout.cs<br/>MakePlan: şekil + erozyon +<br/>kapı + göl + patika + scatter]
    P --> R[Rooms.cs<br/>Tilemap boyama + gölgeleme + ışık]
    A[Art.cs / Stone.cs<br/>sheet'ten piksel kırpma] --> R
    PR[Props.cs<br/>37 prop prefab] --> R
    R --> PF[Room_Forest_*.prefab]
    PF --> RT[Runtime: BiomeDefinition.PickRoom<br/>RoomGraphGenerator 6–8 oda]
    PF --> PV[Preview.cs → Temp/RoomPreviews]
```

| Katman | Nasıl çalışıyor | Kanıt |
|---|---|---|
| **Yerleşim** | Elle yazılmış spec + prosedürel yardımcılar: oval veya yuvarlatılmış kutu şekli, hash'li erozyon, `RemoveSpikes`, `FixDiagonals` | `Layout.cs:171-339` |
| **Oda boyutları** | Combat 29×17, Boss 29×21, küçük odalar 23×15; dış kenarda 8 hücrelik dolgu | `Specs.cs`, `Layout.cs:159` |
| **Çıkışlar** | Boss dışında her oda **Kuzey + Doğu + Batı**, ortada, 3 tile genişliğinde | `Specs.cs:23-27` |
| **Zemin** | **Tek bir 16×16 çim sprite'ı**; çeşitlilik yalnızca Perlin parlaklık (0.9–1.0) | `Rooms.cs:123-133, 245` |
| **Uçurum ve duvar** | MysticWoods `ForeGround` RuleTile: 13 kural, kural başına 1 sprite, rastgele dönüşüm yok, 6 komşu testi | `ForeGround.asset` |
| **Patika** | `Grass` RuleTile (16 kural, kural başına 1 sprite); daire fırçalı, sinüs dalgalı polyline | `Layout.cs:554-573` |
| **Taş döşeme** | `plains.png` kaya bloğundan 3×3 kenar seti; 4 komşuya bakılıyor, iç köşe yok | `Art.cs:113-116, 237-242` |
| **Su** | RuleTile + 4 fps animasyon; göl sinüsle bozulmuş elips; sığ geçitlerin %55'ine kaya serpiştiriliyor | `Layout.cs:457-472`, `Rooms.cs:229` |
| **Prop'lar** | 37 tür; tema kümeleri rastgele zarla seçiliyor; plato ağaçları shuffle + jitter ile, oda başına 60–130 ağaç | `Layout.cs:693-857` |
| **Sıralama** | Custom Axis (0,1,0); prop'lar SortingGroup + Pivot; **duvar tilemap'i Entities katmanında, Individual modda** | `Rooms.cs:77-86`, `Renderer2D.asset` |
| **Gölge** | Sprite'ın Y'de çevrilip ezilmiş, %30 siyah kopyası. `Shadows` katmanı kullanılmıyor | `Props.cs:170-179` |
| **Işık** | Global 0.75; meşale ve ateş Point light; oda başına 2 otomatik ışık havuzu; Light2D gölgeleri kapalı | `Props.cs:302-320`, `Rooms.cs:157-179` |
| **Post-process** | Bloom 0.35, Vignette 0.34, Saturation +6, Contrast +10; tüm biyom için tek profil; Hub'da yok | `RunSceneBuilder.cs:196+` |
| **Doğrulama** | Yalnızca bağlantı ve çarpışma kontrolü; görsel kalite, geçiş eksiği ve prop çakışması denetlenmiyor | `RoomValidator.cs:60-125` |

**Güçlü yanlar (korunacak):**
- Deterministik seed.
- Prefab tabanlı odalar.
- `RoomGraphGenerator` + `PickRoom` runtime'ı.
- `DoorView` kilit/ödül akışı.
- `OverheadFade`.
- Preview render aracı.
- Spawn noktaları için en-uzak-nokta örneklemesi.

Bunlar çalışıyor ve yeni sistemin altyapısı olacak.

---

## 2. Tespit edilen görsel zayıflıklar

Önem: 🔴 kritik · 🟠 yüksek · 🟡 orta

| # | Zayıflık | Önem | Kanıt / gözlem |
|---|---|---|---|
| 1 | **Asset tavanı (kısmen).** Orman uçurumu yalnızca **1 tile yüksekliğinde** ve sadece alt yüzü var. Yan yüz, merdiven ve rampa yok. Su için zincirlenebilir kıyı yok. *Düzeltme (§2b): taş duvar kiti (2 tile ön yüz) ve taş zemin seti aslında var, kullanılmıyor* | 🔴 | `plains.png` ve `water1.png` kendim büyütüp inceledim |
| 2 | **Tek çim tile'ı.** Büyük alanlar düz, tekrar eden yeşil; ton yamaları ve çim boyu farkı yok | 🔴 | `tile_forest_grass`; Combat_02 ve Boss önizlemeleri |
| 3 | **Kademe okunmuyor.** "Plato" aslında çalı saçaklı alçak bir blok. Referanslardaki 2–3 tile yüksek uçurum yüzü ve merdiven yok, bu yüzden derinlik hissi zayıf | 🔴 | Önizlemelerde ince koyu şerit; Referans 5 ve 7 ile karşılaştırma |
| 4 | **Scatter "tuz-biber" dağılımı.** Mantar, çiçek ve kaya tüm alana eşit serpilmiş. Mezarlar ve kütükler ızgara gibi düzenli dizilmiş. Odaklı yoğunluk gradyanı yok | 🟠 | Elite_01 mezarları, Boss kütükleri, Combat_02 su taşları |
| 5 | **Odak noktası zayıf veya yok.** Boss arenası boş bir toprak lekesi, ortada 2×2 çukur. Odaların "kalbi" yok | 🟠 | `Room_Forest_Boss.png` |
| 6 | **Odalar birbirine benziyor.** Hepsi aynı N/E/W kapı düzeni, aynı kapı sanatı, aynı 4 ağaç ve 2 çalı, aynı dış çerçeve | 🟠 | `Specs.cs:23`; 10 önizlemenin yan yana okunuşu |
| 7 | **Duvar kütleleri yapıştırılmış gibi.** Kule ve pier'lar düz bir taş dokusu dikdörtgeni; zemine düşen gölge yok. Oysa `walls.png`'de üst kapak + 2 tile ön yüz kiti **var**; builder bunu tilemap olarak değil, piksel kopyalayıp düz blok yaparak kullanıyor | 🟠 | `Stone.cs:62-69`; `walls.png` (§2b) |
| 8 | **Taş döşeme yanlış dokuda.** Kullanılan "taş", `plains.png`'nin iri kaya yığını dokusu; döşeme taşı değil. `carpet.png`'deki koyu taş zemin seti (kenar + iç köşe) hiç kullanılmıyor | 🟠 | `Art.cs:113`; `carpet.png` alt yarısı (§2b) |
| 9 | **Dış dolgu yapısız.** 8 hücre uçurum tile'ı karartılıp (0.3) üstü ağaçla kapatılıyor; arkada okunur bir yapı yok | 🟡 | `Rooms.cs:144-153` |
| 10 | **Sahte gölge.** Işık yönünü takip etmiyor; ağaçların baked gölgesiyle tutarsız | 🟡 | `Props.cs:170-179` |
| 11 | **Geometri tile'a uyduruluyor.** `FixDiagonals` RuleTile köşe boşluklarını gizlemek için oda şeklini değiştiriyor | 🟡 | `Layout.cs:335-339` |
| 12 | **Sıralama çakışması.** Duvarlar Entities katmanında Individual modda; uçurum ve ağaçlar oyuncuyla aynı çizim yarışında | 🟡 | `Rooms.cs:77-86` |
| 13 | **Işık tasarlanmamış.** Havuzlar en-uzak-nokta algoritmasıyla otomatik yerleşiyor; renk ritmi, sis ve tarama ışığı yok. Hub'da post-process yok | 🟡 | `Rooms.cs:157-179`, `FlowScenesBuilder:174-221` |
| 14 | **Rol karışması.** Diken bariyeri çalı sprite'ı, ödül kaidesi kaya sprite'ı | 🟡 | `Exits.cs:61`, `Props.cs:90` |
| 15 | **Stil riski.** New Assets paketleri PPU 100 + Bilinear içe aktarılıyor; Chests.png daha doygun; iki farklı sandık ölçeği var | 🟡 | `.meta` dosyaları |
| 16 | **Görsel regresyon güvencesi yok.** Önizlemeler `Temp/`'e yazılıyor; görsel QA kontrol listesi yok | 🟡 | `Preview.cs` |
| 17 | **İçerik azlığı.** 4 combat odası ve diğer tiplerin her birinden 1 oda olduğu için run'lar hızla tekrar ediyor | 🟡 | `Specs.cs` |

---

## 2b. Ek inceleme: `ThirdParty/MysticWoods/tilesets` (Bahadır'ın isteğiyle, sheet sheet görsel inceleme)

Her sheet 5–10× büyütülüp 16 px ızgarayla incelendi. Koordinatlar sheet'in sol üstünden px cinsinden.

| Sheet | Gerçek içerik | Şu an kullanımı | Fırsat |
|---|---|---|---|
| **walls/walls.png** (128×128) | **16 grid'e oturan taş duvar kiti.** (a) y0–47, x0–63: üst kapak halkası (üst, sol, sağ, alt kenar ve **iç köşe**, x16,y32). (b) y48–95, x0–63: kapak sırası + **2 tile yüksek koyu tuğla ön yüz** (Gungeon tarzı 3/4 duvar). (c) x64–95: 1 tile genişlikte sütun ve kolon parçaları (kapak + gövde) | Yalnızca piksel kopyalanarak kule, gate ve pier blokları yapılıyor; Unity'de 4 düzensiz dilim, 16 grid değil | **Harabe duvarları, çıkış mimarisi ve sütunlar tilemap ile kurulabilir**; #7 doğrudan çözülür |
| **floors/carpet.png** (96×128) | Üst yarı (y0–63): kırmızı halı 3×3 + şeritler + iç köşe. **Alt yarı (y64–127): koyu arduvaz taş zemin**, açık taş çerçeveli 3×3 set, 1 genişlikte dikey/yatay şerit, tek parça ve x64–95'te **iç köşe/delik** parçaları | `Carpet` RuleTile yalnızca kırmızı halıyı kullanıyor (Shop odası); taş zemin hiç kullanılmıyor | **Harabe meydanı, sunak çevresi, Boss arena zemini**; #8 ve #5 için |
| **water1–6.png** (96×64, 6 kare animasyon) | 3×3 gölet: üst kenarda **toprak kıyı yüzü** (su zeminden alçak, derinlik okunuyor), x64–95'te 2×2 adacık | Su RuleTile olarak kullanılıyor | Kıyı yüzü var ama **zincirlenebilir kıyı yok**; büyük göl için hâlâ eksik |
| **fences.png** (64×64) | **4×4 tam çit seti**: tek direk, sol/orta/sağ uç × üst/orta/alt/tek satır, yatay ve dikey bağlantılar | Unity'de yalnızca 4 dilim; kullanılmıyor | Hub, kamp, mezarlık sınırı, oyuncuyu yönlendiren bariyer |
| **decor_8x8.png** (32×32) | 8 px küçük kaya, çim tutamı, çiçek ve **toprak benek dokuları** (alt sıra) | 1 dilim (kesilmemiş), kullanılmıyor | Patika ve zemin varyasyonu (#2'ye kısmi çözüm) |
| **decor_16x16.png** (64×80) | 4 çim tutamı, 4 kaya-çim, 4 çiçek, 4 mantar/meyve (beyaz, kırmızı, mavi, turuncu), 4 toprak lekesi | Çiçekler `Random Plant` ile serpiştiriliyor; toprak lekeleri kullanılmıyor | Toprak lekeleri ile çim ↔ patika yumuşak geçiş; mantarlar küme anlatımı için |
| **water_decorations.png** (96×32) | 6 suda kaya (farklı boy), 6 nilüfer (2'si çiçekli) | Sığ geçitte rastgele kaya | Göl kompozisyonu: kıyıya yakın nilüfer kümeleri, tasarlanmış basamak taşları |
| **floors/flooring.png**, **wooden.png** | Kırmızı halı çerçevesi + yuvarlak kilim; ahşap döşeme | Kullanılmıyor | İç mekân / Hub barınağı için |
| **objects/objects.png** (256×208) | Listelenenlere ek: 2 fidan, saksı bitkisi, yatak, kitaplık, masa, mektup/tabak, mantar, 2 büyük kütük | Çoğu prop olarak kullanılıyor | Fidanlar ile ağaç ölçek çeşitliliği |

> **Faz 1 düzeltmesi (2026-12-05, katalog sonrası):**
> - `walls.png`: duvar kiti yalnızca **güneye bakan** yüze sahip. Kapak 7 px, yüz 2 tile; tek orta sütun var. Halka sabit boyutlu (yanlar 9 px). İç köşe değil, tek köşede pah var. Sütun 18 px genişliğinde, ızgaraya oturmuyor.
> - `carpet.png` taş zemin: 9-slice olarak dikişsiz uzuyor (şef testi). İç köşe yok, bu yüzden yalnızca dikdörtgen meydan yapılabiliyor.
> - Tüm kısıtlar: `Docs/Environment/Catalog/CONSTRAINTS.md`.

**Ne değişti?**
- Yüksek uçurum, merdiven ve zincirlenebilir su kıyısı hâlâ eksik; bunlar için PixelLab gerekiyor.
- Ama **taş duvar kiti, taş zemin seti, tam çit seti ve zemin doku detayları projede zaten var**. Faz 2'deki (PixelLab) yük azalır, Faz 5'te hemen kullanılabilirler.
- Ön koşul: `walls.png`, `fences.png` ve `decor_8x8.png` 16 (decor için 8) px grid ile **yeniden dilimlenmeli**. Bu bir import ayarı değişikliği, onayla yapılır.

---

## 3. Kalite farkı (kompozisyon ilkeleri; sanat kopyalanmaz)

| İlke | Hades / Dead Cells / Gungeon'daki uygulama | EmberWick şu an | Fark |
|---|---|---|---|
| **Çerçeveleme** | Arena, koyu boşluk veya yüksek mimariyle net sınırlanır; sınır silüeti güçlü | Düzensiz ağaç duvarı, bulanık sınır | 🟠 |
| **Okunabilir zemin** | Savaş alanı orta tonlu ve az dokulu; detay kenarlara toplanır | Düz yeşil, detay her yere eşit | 🟠 |
| **Yükseklik** | Gungeon: 2+ tile duvar ve üst kapak. Hades: kenarlarda yüksek platformlar, ön planda kapatıcılar | 1 tile, okunmuyor | 🔴 |
| **Odak ve hiyerarşi** | Her odada bir "kahraman obje" (heykel, sunak, kapı); ışık ve kontrast onu işaretler | Çoğu odada yok | 🟠 |
| **Detay dağılımı** | Yoğunluk gradyanı: odak çevresi ve kenarlar yoğun, merkez sakin | Düz rastgele | 🟠 |
| **Çevresel anlatım** | Prop kümeleri bir olay anlatır (kamp, savaş artığı, ayin) | Tema kümeleri var ama rastgele zarla | 🟡 |
| **Işık dili** | Sıcak ve soğuk kontrastı; ışık oyuncuyu yönlendirir; çıkışlar parlak | Meşaleler var, ritim yok | 🟡 |
| **Oda çeşitliliği** | Elle tasarlanmış çok sayıda oda ve farklı çıkış konumları | 10 oda, sabit N/E/W | 🟠 |
| **Ön plan katmanı** | Dead Cells ve Hades: kamera önünde dallar ve sütunlar derinlik verir | `Overhead` tilemap'i boş | 🟡 |

**Sonuç:** Kodun kalitesi değil, **asset eksikliği (1 tile uçurum, tek çim)** ve **rastgele scatter + tasarlanmamış kompozisyon** kaliteyi sınırlıyor. Doğru sıra:
1. Eksik tile setlerini tamamla.
2. Tile ilişkilerini veri olarak kayda geçir.
3. Kompozisyonu elle tasarla; yardımcı araçlar bu tasarımı hizalasın ve doğrulasın.

---

## 4. Önerilen Skill mimarisi

Bir şef skill (orkestratör) ve 8 uzman skill. Her skill dar bir işi yapar, ortak **veri sözleşmeleri** üzerinden konuşur. Hiçbiri "rastgele yerleştir" çıktısı üretmez.

```mermaid
flowchart TD
    O[ew-env-director<br/>şef / iş akışı] --> AD[ew-art-direction]
    O --> TA[ew-tileset-analysis]
    TA --> TM[ew-tile-relations]
    AD --> RC[ew-env-composition]
    TM --> RC
    RD[ew-room-design] --> RC
    ES[ew-env-storytelling] --> RC
    RC --> TI[ew-tilemap-impl]
    TI --> QA[ew-visual-qa]
    QA -- red --> RC
```

| Skill | Amaç | Girdi | Çıktı (sözleşme) | Kural |
|---|---|---|---|---|
| **ew-env-director** | Akışı yönetir, sırayı ve onay kapılarını uygular | Görev | Görev planı, hangi skill'in çağrılacağı | Asset değiştirmeden önce Bahadır onayı |
| **ew-art-direction** | Palet, outline, ölçek, ışık dili; ART_DIRECTION'ı uygular | `ART_DIRECTION.md`, referanslar | `art-rules.json` (palet, max doygunluk, PPU, outline, gölge yönü) | Stile uymayan asset reddedilir |
| **ew-tileset-analysis** | Sheet'leri **görsel olarak inceler**, her hücreyi etiketler | PNG + `.meta` | `tileset-catalog.json` (her sprite için id, rect, rol, kenar soketleri, varyant grubu, animasyon) | Görülmeden etiket yok; her giriş ekran görüntüsü kanıtı taşır |
| **ew-tile-relations** | Hangi tile hangisinin yanına gelir: kenar soketleri, köşe tabloları, eksik geçitler | Katalog | `tile-relations.json` (soket eşleşmeleri, autotile şablonu, eksik parça listesi) | Eksik parça uydurulmaz → `ASSET_REQUESTS`'e |
| **ew-room-design** | Oynanış: savaş alanı ölçüsü, siper, kapı konumu, akış, oda tipi kuralları | GDD, oda tipi | `room-brief` (savaş çekirdeği, çıkışlar, tehlikeler, okunabilirlik hedefleri) | Merkez ≥10×7 boş; tüm kapılar ulaşılabilir |
| **ew-env-storytelling** | Odanın hikâyesi: tema, prop anlatı kümeleri, odak objesi | Bölge lore'u, room-brief | `story-beats` (kahraman obje, 2–4 anlatı kümesi, yerleri) | Her küme bir olay anlatır |
| **ew-env-composition** | Katmanlı oda kompozisyonu: zemin bölgeleri, kademe, patika, yoğunluk haritası, ışık planı | Brief + story + relations + art-rules | `room-layout` (semantik katmanlar: ASCII ızgara + YAML) | Rastgelelik yalnızca **seçilmiş varyantlar arasında**, kurala bağlı |
| **ew-tilemap-impl** | Layout'u Unity'ye çevirir: tilemap katmanları, RuleTile ve varyant, prop prefab, sıralama, ışık | room-layout + katalog | Room prefab; mevcut `RoomController` ve `DoorView` korunur | Mevcut builder'ı genişletir, kırmaz |
| **ew-visual-qa** | Ekran görüntüsü + otomatik kontroller + kontrol listesi | Prefab | `qa-report.md` + baseline PNG'ler | Geçmeyen oda yayına çıkmaz |

**Otomatik QA kontrolleri** (`ew-visual-qa`):
- Tanımsız komşuluk (katalogda olmayan kenar çifti).
- Aynı tile'ın 4+ kez yan yana tekrarı.
- Prop–patika ve prop–kapı çakışması.
- Kapılar arası ulaşılabilirlik.
- Savaş çekirdeğinin boş olması.
- Işık havuzu sayısı.
- Odak objesi var mı?
- Sıralama katmanı doğru mu?
- Oyun kamerasından ekran görüntüsü + önizleme ızgarası.

---

## 5. Önerilen klasör ve dosya yapısı

```
.claude/skills/
  ew-env-director/        SKILL.md · workflow.md · approval-gates.md
  ew-art-direction/       SKILL.md · references/{palette.md, lighting-language.md, scale.md}
  ew-tileset-analysis/    SKILL.md · scripts/render_sheet_grid.py · references/labeling-guide.md
  ew-tile-relations/      SKILL.md · references/{socket-model.md, autotile-templates.md}
  ew-room-design/         SKILL.md · references/{combat-space.md, room-types.md, exits.md}
  ew-env-storytelling/    SKILL.md · references/{story-clusters.md, biome-chukurorman.md}
  ew-env-composition/     SKILL.md · references/{layering.md, density-gradients.md, focal-points.md}
  ew-tilemap-impl/        SKILL.md · references/{unity-tilemap.md, sorting.md, builder-api.md}
  ew-visual-qa/           SKILL.md · scripts/{qa_checks.md}, references/checklist.md

2D Top Down RPG/Assets/_Project/
  Data/Environment/
    Catalog/   tileset-catalog.json, tile-relations.json, art-rules.json
    Layouts/   Forest/<RoomId>.layout.yaml   (+ .txt ASCII katmanları)
  Art/Environment/Forest/   (yeni ve eksik tile'lar: PixelLab veya düzenlenmiş)
  Scripts/Editor/Environment/
    LayoutImporter.cs        (YAML/ASCII → plan; ForestRoomsBuilder'ı besler)
    CatalogValidator.cs      (katalog ↔ sprite tutarlılığı)
    VisualQaRunner.cs        (otomatik kontroller + ekran görüntüsü)
Docs/
  ENVIRONMENT_AUDIT.md (bu dosya) · QA/RoomBaselines/*.png (commit'lenen görsel baseline)
```

**Uyum:**
- `ForestRoomsBuilder` silinmez. Spec'ler yerine layout dosyalarını okuyacak bir yol eklenir; mevcut 10 oda geçiş sürecinde çalışmaya devam eder.
- Skill'ler yalnızca plan ve veri üretir. Unity Editor'e dokunan adımlar (derleme, kurulum, ekran görüntüsü) her zaman şef oturumda sırayla yapılır (CLAUDE.md kuralı).

---

## 6. Önceliklendirilmiş uygulama yol haritası

| Faz | İş | Neden önce | Çıktı / kabul kriteri | Risk |
|---|---|---|---|---|
| **0** | Onay: bu rapor | — | Bahadır onayı | — |
| **1** | `ew-tileset-analysis` + `ew-tile-relations` → **katalog ve eksik parça listesi** | Diğer her şey buna dayanır; tahmin yasağı | Tüm orman sheet'leri için katalog JSON + kanıt görselleri + eksik listesi | Düşük |
| **2** | **Asset boşluğu.** (a) Önce eldekiler: `walls.png`, `fences.png` ve `decor_8x8.png` yeniden dilimlenir; taş duvar kiti, taş zemin ve çit kataloğa girer (§2b). (b) Sonra PixelLab `create_topdown_tileset` ile yalnızca gerçekten olmayanlar: 2–3 tile yüksek orman uçurumu (köşeler ve merdiven), 3–4 çim varyantı + ton yaması, taş zemin ↔ çim geçişi, zincirlenebilir su kıyısı | 🔴 tavanı kaldırır | Kataloga eklenmiş, stil kontrolünden geçmiş tile setleri | PixelLab günlük kotası (bütçe takibi `ASSET_REQUESTS`) |
| **3** ✅ | `ew-art-direction` + `ew-visual-qa` (otomatik kontroller + baseline) — 2026-12-05: `Docs/QA/visual-qa-report.md`, mevcut 10 oda puanlandı | Sonraki her odanın ölçüsü olur | `art-rules.json`, QA runner, mevcut 10 odanın baseline'ı ve puanı | Düşük |
| **4** | `ew-room-design` + `ew-env-storytelling` + `ew-env-composition` | Kompozisyon kalitesi | Layout formatı + 1 pilot oda (Combat_01) baştan tasarım | Orta |
| **5** | `ew-tilemap-impl`: LayoutImporter, varyantlı RuleTile, Shadows ve Overhead katmanları, duvarlar ayrı katmanda, tasarlanmış ışık | Pilotu oyuna taşır | Pilot oda QA'dan geçer; önce/sonra ekran görüntüsü | Orta: mevcut sistemi koru |
| **6** | Kalan 9 oda + 4–6 yeni oda (farklı çıkış konumları), Hub'a post-process | Tekrarı kırar | ≥14 oda, hepsi QA'dan geçmiş | Zaman |
| **7** | `ew-env-director` ile akışın skill'leşmesi; Bölge 2 (Batık Mahzenler) için tekrar kullanım | Ölçeklenme | Yeni biyomun aynı hatla üretilmesi | — |

**Hemen alınabilecek düşük riskli kazanımlar** (Faz 5'e kadar beklemeden, onayla):
- Hub'a Volume ve ateş böceği ekle (#13).
- New Assets import ayarlarını PPU 16 + Point yap (#15).
- Önizlemeleri `Docs/QA/RoomBaselines`'e kaydet (#16).
