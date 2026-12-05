# ART DIRECTION & LEVEL DESIGN — EmberWick

> Kaynak: `Assets/World Desing Referances/` (8 referans görsel) + Bahadır'ın geri bildirimi (2026-12-04): "kodla çizilen düşman/boss görselleri amatör; kapı zorla yapıştırılmış gibi; her şey aynı sanat tarzında, bütün durmalı."
> Bu doküman **bağlayıcıdır**: görsel/level işi yapan her ajan önce bunu okur.

## 1. Altın kurallar
1. **Kodla sanat çizme yok.** Texture2D ile "placeholder" karakter/düşman/boss/kapı çizimi yasak. Kaynaklar sırasıyla: (a) `Assets/New Assets/` ve `Assets/ThirdParty/MysticWoods/` hazır paketleri, (b) PixelLab üretimi (bütçe varsa), (c) son çare olarak mevcut sprite'ların düzenlenmesi (renk tonlama, kırpma).
2. **Tek stil:** koyu outline'lı, 16 px grid, PPU 16, top-down 3/4 görünüm. Side-scroller paketleri (Tileset Scroller Summer, SHADOW Series) zemin/duvar için KULLANILMAZ.
3. **Hiçbir şey "yapıştırılmış" durmaz:** her obje bir yüzeye oturur (gölge, zemin teması), çıkışlar mimarinin parçasıdır, prop'lar bir sebeple oradadır.
4. **Ölçek:** kahraman ~36 px figür (2.25 tile). Normal düşman 24–34 px, tank 40–48 px, boss 80–128 px. Ağaçlar ve yapılar kahramandan belirgin büyük (ağaç ≥ 3 tile).

## 2. Referanslardan çıkan level design ilkeleri
| İlke | Uygulama |
|---|---|
| **Çerçeveleme** | Oda sınırı düz duvar şeridi değil: yükseltilmiş çim kademesi + uçurum yüzü (MysticWoods plains cliff), sık ağaç hattı, kaya kümeleri, su. Sınırın kalınlığı ≥ 2–3 tile, iç kenar düzensiz (girinti-çıkıntı). |
| **Derinlik / kademe** | Her odada en az bir yükseklik farkı: arka planda yüksek plato, ön planda alçak zemin; merdiven veya rampa ile bağlı. Uçurum yüzleri (kahverengi) ve üst çim (yeşil) net okunur. |
| **Odak noktası** | Her odanın bir kalbi var: harabe sunağı, devrilmiş heykel, kamp ateşi, eski çeşme, büyük kütük. Odak genelde kuzey-orta, simetrik çerçevelenmiş (iki sütun/iki ağaç/iki meşale). |
| **Savaş alanı** | Merkez 10×7 tile civarı **boş ve okunaklı** (düz çim/toprak/taş döşeme). Engeller kenarlarda ve köşelerde kümelenir; ortada en fazla 1–2 siper (kaya, kütük). |
| **Zemin anlatımı** | Zemin katmanlı: çim → toprak patika (çıkışlara giden yollar) → harabe taş döşeme (odak çevresi) → dekor (çiçek, ot, taş). Patikalar çıkışlara **gider**; oyuncu yolu okur. |
| **Prop kümeleri** | Prop'lar tek tek serpiştirilmez; 3–5'li anlamlı gruplar: "terk edilmiş kamp" (kütük + fıçı + sönmüş ateş), "mezarlık köşesi" (mezar taşı + kafatası + mum), "oduncu" (kütük + balta + odun yığını). Duvar diplerine ve köşelere yaslanır. |
| **Işık** | Her odada 2–4 sıcak ışık kaynağı (meşale, mangal, kamp ateşi) + karanlık köşeler. Global ışık biraz kısık (0.75–0.85), ışık havuzları ruh hâlini taşır. Boss odası daha dramatik. |
| **Renk** | Oda başına sınırlı palet: koyu orman yeşili, kahverengi uçurum, gri harabe taşı, sıcak turuncu ışık. Doygunluk biraz düşük, kontrast oyuncu/düşman lehine. |

## 3. Çıkışlar

> Revizyon (2026-12-05, Bahadır): ana çıkış ve Hub'daki "Zindana İn" girişi **kale kapısı** kompozisyonudur (iki kule + lento + içe doğru kararan geçit). Yapıştırılmış tekil kapı sprite'ı yine yasak; kapı mimarinin parçası olarak kurulur. PixelLab kale kapısı sprite'ı gelince `DoorView._gateSprite` ile değiştirilir. Etkileşim alanı kapı açıklığının tamamı.

- **Çıkış = mimari açıklık:** ağaç hattında/uçurumda 3 tile genişliğinde boşluk + oraya giden toprak patika + iki yanında **harabe taş sütunları** (MysticWoods walls.png parçalarından) ve sütunlarda meşale.
- **Ödül önizlemesi:** boşluğun önünde, yerden 1 tile yukarıda süzülen ödül ikonu (Icons paketinden 32 px ikon, yumuşak parıltı + yavaş yukarı-aşağı salınım) — ikon bir **rün taşı kaidesi** üzerinde.
- **Kilit:** savaş sırasında boşluğu **diken/kök bariyeri** kapatır (çalılar/sarmaşık yerden büyür — MysticWoods çalı sprite'larının yoğun kümesi + yeşil-mor partikül; ileride PixelLab "thorny root barrier" objesi). Oda temizlenince bariyer sönerek geri çekilir (scale + alpha + toz partikülü + SFX).
- **Giriş tarafı:** oyuncunun geldiği açıklık kapanmaz ama görünür bir "geri dönüşü yok" işareti (yıkılmış yol/çöken köprü) taşır — ileride.

## 4. Biyom paletleri ve tileset
| Bölge | Zemin/duvar kaynağı | Prop kaynağı | Işık |
|---|---|---|---|
| 1 Çürükorman (orman harabeleri) | MysticWoods plains (çim, patika, kademe), walls.png (harabe taş), water | MysticWoods objects (ağaç, kütük, fıçı, mezar, kafatası), Animated Chests, Tileset Summer'dan sadece ağaç/çalı (kontrol et) | Sıcak gün batımı, meşale |
| 2 Batık Mahzenler | walls.png + flooring (karartılmış), su | MP40 iskeletleri, kafatası, mum | Soğuk mavi + meşale |
| 3 Kül Derinlikleri | (ileride PixelLab tileset) | — | Kırmızı/turuncu |

## 5. Düşman kadrosu (Bölge 1)
| Rol | Asset (yol) | Not |
|---|---|---|
| Melee koşucu | `New Assets/Enemy_Single_Winter_Canines/` — **Kara Kurt** (Black) | yan görünüm, flip ile sol |
| Menzilli | `New Assets/Monster_Pack_40/` — İskelet (Skill animasyonu fırlatmaya uygunsa) veya Cadı Hekim | 4 yön, 128 hücre |
| Tank / poise | `New Assets/Enemy_Galore_I/Golem` — Zırhlı → ArmorBreak → Zırhsız | poise kırılması = zırh düşer |
| Patlayıcı | `New Assets/Enemy_Galore_I/Skull` — Uçan Kafatası | küçük, hızlı, kırmızı göz |
| Çağırıcı | `New Assets/Monster_Pack_40/` — Cadı Hekim | Skill = çağırma |
| Minyon | `New Assets/Enemy_Galore_I/Rat` | küçük |
| Elit hücumcu | `New Assets/Monster_Pack_21/` — Yaban Domuzu (Updated) | Charge animasyonu |
| Boss Grumhal | PixelLab (bütçe gelince); geçici: Golem 2× + yosun/kabuk renk tonu | kodla çizim YOK |

Lisans: paketlerde lisans dosyası yok → yayın öncesi itch/Patreon sayfalarından teyit (MANUAL_STEPS).

## 6. Kontrol listesi (her oda/sahne için ekran görüntüsüyle)
- [ ] Sınır ≥ 2 tile, iç kenar düzensiz, en az 1 kademe/uçurum.
- [ ] Odak noktası var ve çerçeveli.
- [ ] Merkez savaş alanı boş ve okunaklı.
- [ ] Patikalar çıkışlara gidiyor; çıkışlar sütun + patika + ödül ikonu; kapı sprite'ı YOK.
- [ ] Prop'lar kümeler halinde, duvara/köşeye yaslı, gölgeli.
- [ ] 2–4 ışık kaynağı, global ışık kısık.
- [ ] Tüm sprite'lar aynı paletten/stilden; side-scroller parçası yok.
