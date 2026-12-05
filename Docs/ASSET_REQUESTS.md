# ASSET_REQUESTS — Görsel Asset Listesi ve PixelLab Üretim Planı

> Üretici: AI lead, PixelLab MCP üzerinden. Sahip (Bahadır) sanat üretmez; yalnızca sonuçları görüp onaylar.
> Bu dosya yaşayan bir listedir: durum sütunu her üretimden sonra güncellenir.
> Kaynak: `ROGUELITE_MASTER_BRIEF.md` §4, §6, §7, §10, §11 ve `audit_assets.md`.

**Durum simgeleri:** ✅ hazır · ⏳ kuyrukta · ⬜ bekliyor · 🟨 placeholder var (eski/geçici sprite ile çalışıyor)

---

## 1. Kurallar

### 1.1 Teknik
| Konu | Kural |
|---|---|
| Birim | PPU **16**, Point (no filter), Compression **None**, mipmap kapalı, Sprite (2D) |
| Import | `AssetPostprocessor` yolu `_Project/Art/**` için bu ayarları zorlar; elle ayar yok |
| Ham dosyalar | PixelLab çıktısı `ArtSource/PixelLab/<asset>/` (repo kökü, Unity dışı); art pipeline editor script'i `Assets/_Project/Art/...` altına kopyalar/paketler |
| Kaynak yön stratejisi | Karakter: **south, east, north** üretilir; **west = east aynası** (Animator'da `flipX`) |
| Düşman yön stratejisi | Bölge 1 düşmanları **tek yön (east)** üretilir, sola bakış flip ile. Gerekçe: bütçe (bkz. §2). Elit/boss'ta gerekirse sonradan N/S eklenir |

### 1.2 Pivot kuralları
| Tür | Pivot |
|---|---|
| Karakter / düşman / boss | **Bottom-center**, ayakların hizası (Y-sort ve gölge için) |
| Silah (elde tutulan) | **Kavrama (grip) noktası**; sprite sağa (+X) bakacak şekilde çizilir, dönüş koddan |
| Mermi | Merkez (ok: kuyruk-merkezi ile gövde ortası arası, ok ucu +X) |
| VFX | Merkez; yön gerektiren yaylar (slash) için başlangıç noktası (merkez-sol) |
| Prop / zemin objesi | Bottom-center |
| UI ikon / panel | Merkez (9-slice'ta border değerleri meta'da) |
| Kapı | Bottom-center, duvar hizasında |

### 1.3 İsimlendirme (snake_case, İngilizce)
- Kare dosyaları: `<asset>_<anim>_<dir>_<NN>.png` — örn. `hero_run_e_00.png`, `moss_slime_attack_e_07.png`.
- Yönsüz asset: `<asset>_<anim>_<NN>.png` — örn. `slash_light_01_02.png`.
- Tek kare: `<asset>.png` — örn. `sword_held.png`, `icon_boon_fire_dot.png`.
- Tileset: `<biome>_<ground|wall>_tileset.png` (+ varsa `.json` metadata).
- Placeholder ile gerçek sanat **aynı dosya adını** taşır (bkz. §6).
- `dir`: `s`, `e`, `n` (w = flip). Düşmanlar için yalnız `e`.

### 1.4 Boyut sınıfları (tuval)
| Sınıf | Tuval | Kullanım |
|---|---|---|
| XS | 8–16 px | ikon, parçacık, mermi, damla |
| S | 24–32 px | küçük düşman, silah, sandık, prop |
| M | **40 px** | **kahraman** (kural), orta düşmanlar |
| L | 56–64 px | tank / elit düşman |
| Boss | 96–128 px | boss'lar |
| VFX | 32 / 48 / 64 / 96 px | efekt tuvali (merkez pivot) |
| Portre | 48×48 | diyalog portresi |

### 1.5 Palet ve outline
| Konu | Not |
|---|---|
| Genel ton | Karanlık fantezi, düşük doygunluk, yüksek kontrast zemin/karakter ayrımı |
| Kahraman | **Crimson** (#9b1c2e civarı) + **kor turuncusu** (#e8742a civarı); koyu deri/metal nötrleri |
| Düşman — Bölge 1 | Doygunluğu düşük **yeşil / kahve / çürük sarı**; düşman olduğu kırmızıdan değil siluetten anlaşılır (kırmızı oyuncuya ayrılmış) |
| Bölge 2 | Soğuk gri-mavi taş, soluk kemik beyazı, sönük turkuaz nem |
| Bölge 3 | Kömür siyahı + lav kırmızı/turuncu vurgu |
| Bölge 4 | Mor-siyah taht, altın/solgun kırmızı detay |
| Element renkleri | Ateş turuncu, zehir yeşil (#7fd13b), buz açık mavi, şimşek sarı-beyaz |
| Nadirlik renkleri | Sıradan gri-beyaz, Nadir mavi, Epik mor, Efsanevi altın |
| Outline | **Tek piksel siyah dış çizgi** (karakter, düşman, silah, mermi, prop). VFX'te outline yok (parlak çekirdek + koyu kenar tonu). Tile'larda dış outline yok |
| Işık yönü | Üst-sol, hafif; gölge elle çizilmez (oyunda blob gölge + 2D light) |
| Dithering | Yok; en fazla 1 ton ara gölge (cel shading) |

**Ortak stil etiketi (tüm prompt'larda geçer):**
`dark fantasy pixel art, low top-down view, single black outline, limited palette, soft cel shading, no dithering`

---

## 2. Bütçe planı (PixelLab)

**Plan:** trial; havuz ~20 üretim/gün (gece +5, tavan 20); aynı anda **1 iş**. Müzik/SFX üretimi bu planda yok (ses ElevenLabs'te).

**Maliyet varsayımları:** create_character v3 (≤90 px) = 2 · şablon animasyon = 1/yön · v3 custom animasyon ≈ ceil(w·h·kare/65536)/yön · standart karakter = 1 · tek obje / UI ikon ≈ 1 · tileset ≈ 2 (üretimde doğrulanacak).
**Ücretsiz:** `pixelart_workbench` ve `vfx_workbench` (AI kendisi çizer) → VFX'lerin çoğu **0 maliyet**.

> Dürüst not: havuz yalnız gece +5 doluyorsa, ilk günden sonra pratik hız ~5/gün'e düşer ve takvim ~4× uzar. Plan "üretim sırası" olarak okunmalı; hız istenirse plan yükseltmesi en büyük kaldıraçtır.

### 2.1 Gün gün plan (≤20/gün)
| Gün | Faz | İçerik | Gen |
|---|---|---|---|
| 1 | F1 + F2 | Kahraman: swing_light ×3 yön (3), swing_heavy ×3 (3), death E/N (2), spawn S (2) · kılıç held + ikon (2) · **Moss Slime** (koşucu) create + idle/move/attack/hurt/death (8) | 20 |
| 2 | F2 | **Spore Spitter** (8) · **Bark Brute** tank 64 px (10) · tampon/yeniden deneme (2) | 20 |
| 3 | F2 | **Boom Shroom** (8) · **Root Shaman** (9) · tampon (3) | 20 |
| 4 | F2 + F3 | **Sprout Minion** (6) · spit mermisi (1) · kapı closed/open + kilit animasyonu (3) · orman duvar tileseti (2) · sandık, dükkân, çeşme, sunak, silah rafı, kodeks sehpası (6) · tampon (2) | 20 |
| 5 | F4 | Yay held + ikon + ok + şarjlı ok (4) · asa held + ikon + orb (3) · kahraman cast ×3 (3) · aim_bow ×3 (3) · element ikonları (2) · boon ikonları sheet 1 (3) | 18 (+2 tampon) |
| 6 | F4 | Boon ikonları sheet 2–6 (kalan 20 ikon, 4'lü sheet) (5) · rarity çerçeve ×4 (4) · rarity gem (1) · 9-slice panel + buton durumları (3) · HP bar çerçevesi (1) · dash pip (1) · ability radial (1) · tampon (4) | 20 |
| 7 | F4/F6/F7 | Para ikonları (1) · minimap ikonları (1) · kapı ödül ikonları (2) · imleç/crosshair (1) · logo EmberWick + oyun logosu (3) · font denemesi (1) · portre: Grumhal (1), NPC ×3 (3) · tampon (2) | 15 (+5 tampon) |
| 8 | F5 | **Grumhal** create 128 px (4) · idle (2) · walk (2) · intro/uyanma (3) · tampon (3) · portre doğrulama (1) | 15 |
| 9 | F5 | Grumhal attack_slam (2) · attack_sweep (2) · attack_summon (2) · attack_root_burst (2) · hurt (1) · tampon (3) | 12 |
| 10 | F5 | Grumhal phase_transition (2) · death (3) · tampon/rötuş (3) | 8 |
| 11+ | F9 | Bölge 2: tileset ground+wall (4), 5 düşman (≈45), boss Vharok (≈25) | ≈75 → ~4 gün |
| sonra | F9 | Bölge 3 (aynı kalıp ≈75) → Bölge 4 + Morvane (≈80) → Zindanın Kalbi (≈25) → ek silahlar: balta/mızrak/hançer held+ikon (6) | ≈185 → ~9 gün |

**Toplam:** Faz 1–5 ≈ 10 gün (havuz 20/gün varsayımıyla), Faz 9 sanatı ≈ +13 gün.

### 2.2 Öncelik kuralı
`Faz 1 kahraman + kılıç VFX` → `Faz 2 Bölge 1 düşmanları` → `Faz 3 çevre` → `Faz 4 yay/asa/boon ikonları/UI` → `Faz 5 Grumhal` → `Faz 9 diğer bölge/boss'lar`. Üretim, ilgili kod fazından **bir adım önde** tutulur; ihtiyaç anında placeholder devrededir.

---

## 3. Asset tabloları

Tüm hedef klasörler `2D Top Down RPG/Assets/_Project/` köküne göredir.
Kısaltma: STYLE = *dark fantasy pixel art, low top-down view, single black outline, limited palette, soft cel shading, no dithering*.

### 3.1 Kahraman (Ember Wanderer — PixelLab id `65fded34-a03f-47a2-8c79-ad1ad3c0604a`, 40×40, 8 rotasyon, silahsız)

> **Üretim durumu (2026-12-04, Faz 0):** 2 + 13 = 15 üretim harcandı. Ham dosyalar: `ArtSource/PixelLab/hero/Idle/{rotations,animations/<anim>/<dir>/frame_NNN.png}`.
>
> | Animasyon | Grup id | Yönler | Kare | Kalite |
> |---|---|---|---|---|
> | idle (breathing-idle) | `a4bdecd7-9365-43a3-9cf8-229dd16c8f4a` | S, E, N | 4 | ✅ iyi |
> | run (running-6-frames) | `584d1366-de93-43f4-b7ce-75ff73ce5001` | S, E, N | 6 | ✅ iyi (E'de bacak tonu mavimsi, kabul) |
> | dash (running-slide) | `a451f1f0-6cd8-46e3-a071-02c9cb1e5b19` | S, E, N | 6 | ⚠️ E kare 3–4'te kafa iki kez çizilmiş; Faz 1'de dash run karesi + after-image ile kurulacak, gerekirse E yönü v3 ile yeniden üretilecek |
> | hurt (taking-punch) | `6c8b3ee3-6d10-46fc-bf4a-370e1bb145fc` | S, E, N | 6 | ✅ iyi |
> | death (falling-back-death) | `78f01633-1b3c-4cf1-adba-797df9d1ffa0` | S | 7 | ✅ (E/N eksik) |
>
> Batı yönü = doğu aynası (`flipX`).

| Dosya adı | Hedef klasör | Boyut | Pivot | Animasyonlar (ad: kare @ fps) | Araç + maliyet | Prompt | Durum |
|---|---|---|---|---|---|---|---|
| `hero_base_{8 yön}.png` | Art/Characters/Hero | 40×40 | bottom-center | — (statik rotasyonlar) | create_character v3 · 2 (yapıldı) | Ember Wanderer: hooded wanderer with crimson cloak and glowing ember-orange accents, dark leather armor, no weapon in hands. STYLE | ✅ |
| `hero_idle_{s,e,n}_NN.png` | Art/Characters/Hero | 40×40 | bottom-center | idle: 4 @ 6 (şablon sayısı teyit) | template `breathing-idle` · 3 | (şablon) breathing-idle | ⏳ |
| `hero_run_{s,e,n}_NN.png` | Art/Characters/Hero | 40×40 | bottom-center | run: 6 @ 12 | template `running-6-frames` · 3 | (şablon) running-6-frames | ⏳ |
| `hero_dash_{s,e,n}_NN.png` | Art/Characters/Hero | 40×40 | bottom-center | dash: 4–6 @ 14 | template `running-slide` · 3 | (şablon) running-slide | ⏳ |
| `hero_hurt_{s,e,n}_NN.png` | Art/Characters/Hero | 40×40 | bottom-center | hurt: 4–6 @ 12 | template `taking-punch` · 3 | (şablon) taking-punch | ⏳ |
| `hero_death_s_NN.png` | Art/Characters/Hero | 40×40 | bottom-center | death: 7–9 @ 10 | template `falling-back-death` · 1 | (şablon) falling-back-death | ⏳ |
| `hero_death_{e,n}_NN.png` | Art/Characters/Hero | 40×40 | bottom-center | death: 7–9 @ 10 | template `falling-back-death` · 2 | (şablon) falling-back-death, east and north directions | ⬜ |
| `hero_swing_light_{s,e,n}_NN.png` | Art/Characters/Hero | 40×40 | bottom-center | swing_light: 4 @ 16 (öne eğilme, hafif kol savuruşu; silah ayrı sprite) | template `cross-punch` (veya v3 custom) · 3 | Hero leans forward and swings right arm in a quick horizontal slash, weapon-less pose, cloak flutters. STYLE | ⬜ |
| `hero_swing_heavy_{s,e,n}_NN.png` | Art/Characters/Hero | 40×40 | bottom-center | swing_heavy: 6 @ 14 (geri çekiş 2 + vuruş 2 + toparlanma 2) | v3 custom · ≈3 | Hero winds up with both arms raised back, then slams forward with full body lunge, weapon-less pose, strong anticipation. STYLE | ⬜ |
| `hero_cast_{s,e,n}_NN.png` | Art/Characters/Hero | 40×40 | bottom-center | cast: 5 @ 12 (asa/aktif yetenek için kolu uzatma) | template `fireball` veya v3 custom · 3 | Hero thrusts one hand forward channeling magic, ember glow on palm, other arm back for balance. STYLE | ⬜ |
| `hero_aim_bow_{s,e,n}_NN.png` | Art/Characters/Hero | 40×40 | bottom-center | aim_bow: 3 @ 8 (çekiş), son kare tutuş | v3 custom · 3 | Hero in archer stance, arms extended forward holding invisible bow and drawing back, side-on body, weapon-less. STYLE | ⬜ |
| `hero_spawn_s_NN.png` | Art/Characters/Hero | 40×40 | bottom-center | spawn: 8 @ 12 (kor kıvılcımlarıyla belirme / ışınlanma) | v3 custom · ≈2 | Hero materializes from rising ember sparks and a vertical light column, fading from glowing silhouette into full colors. STYLE | ⬜ |

### 3.2 Silahlar

Elde tutulan silah sprite'ları **sağa bakar**, pivot = grip. Hero silahsız çizildiği için silah ayrı döner.

| Dosya adı | Hedef klasör | Boyut | Pivot | Animasyonlar | Araç + maliyet | Prompt | Durum |
|---|---|---|---|---|---|---|---|
| `sword_held.png` | Art/Weapons/Sword | 32×16 | grip (sol-orta) | — | create_1_direction_object · 1 | A short ember-forged broadsword pointing right, dark steel blade with faint orange glowing edge, leather-wrapped grip at left, side view. STYLE | ⬜ (🟨 eski `Player/Sword.png`) |
| `icon_weapon_sword.png` | Art/Weapons/Sword | 16×16 | merkez | — | create_ui_asset · 1 | Icon of an ember-forged broadsword, diagonal, dark steel with orange edge glow. STYLE | ⬜ |
| `bow_held.png` | Art/Weapons/Bow | 24×32 | grip (orta) | — (çekiş: `bow_draw` 4 @ 10) | create_1_direction_object · 1 | A curved dark-wood short bow with faint ember-orange string glow, facing right, grip in the middle. STYLE | ⬜ (🟨 `Bow.png`) |
| `icon_weapon_bow.png` | Art/Weapons/Bow | 16×16 | merkez | — | create_ui_asset · 1 | Icon of a curved wooden bow with a nocked arrow, diagonal. STYLE | ⬜ |
| `arrow_basic.png` | Art/Weapons/Bow | 16×8 | merkez | — | create_1_direction_object · 1 | A small wooden arrow with iron tip and dark fletching, pointing right. STYLE | ⬜ (🟨 `Arrow.png`) |
| `arrow_charged_NN.png` | Art/Weapons/Bow | 24×12 | merkez | glow: 4 @ 12 (döngü) | create_1_direction_object + vfx_workbench · 1 | A large glowing arrow engulfed in orange ember aura with a bright white core, pointing right, piercing energy trail. STYLE | ⬜ |
| `staff_held.png` | Art/Weapons/Staff | 32×32 | grip (alt-orta) | — | create_1_direction_object · 1 | A twisted dark-wood staff topped with a floating ember crystal, glowing orange, diagonal pointing up-right. STYLE | ⬜ (🟨 `Staff.png`) |
| `icon_weapon_staff.png` | Art/Weapons/Staff | 16×16 | merkez | — | create_ui_asset · 1 | Icon of a twisted wooden staff with a glowing orange crystal. STYLE | ⬜ |
| `orb_bounce_NN.png` | Art/Weapons/Staff | 12×12 | merkez | spin: 4 @ 12 (döngü) | vfx_workbench · 0 | A small bouncing magic orb, bright orange core with violet outer rim, tiny trailing sparks. STYLE | ⬜ |
| `staff_blast_telegraph_NN.png` | Art/Weapons/Staff | 64×64 | merkez | telegraph: 6 @ 10 (yere çöken halka, döngü) | vfx_workbench · 0 | A ground rune circle slowly filling with orange-violet energy, warning mark for delayed blast. no outline. pixel art, top-down | ⬜ |
| `staff_blast_explosion_NN.png` | Art/VFX/Weapons | 64×64 | merkez | explosion: 8 @ 16 | vfx_workbench · 0 | An arcane explosion burst, bright white-orange flash expanding into a violet-orange ring with debris sparks. pixel art, top-down | ⬜ |
| `axe_held.png` + `icon_weapon_axe.png` | Art/Weapons/Axe | 32×32 / 16×16 | grip / merkez | — | 2 obje · 2 | A heavy double-bit battle axe, dark iron with ember-orange rune engraved on blade, facing right. STYLE | ⬜ (sonra) |
| `spear_held.png` + `icon_weapon_spear.png` | Art/Weapons/Spear | 48×16 / 16×16 | grip / merkez | — | 2 obje · 2 | A long dark-wood spear with leaf-shaped iron head and red cloth tassel, pointing right. STYLE | ⬜ (sonra) |
| `daggers_held.png` + `icon_weapon_daggers.png` | Art/Weapons/Daggers | 20×12 / 16×16 | grip / merkez | — | 2 obje · 2 | A pair of curved dark daggers with green-tinted blades, pointing right. STYLE | ⬜ (sonra) |

### 3.3 VFX

Merkez pivot. Tümü `vfx_workbench` (ücretsiz, AI çizer) ile; tuval renkleri paletle uyumlu. Outline yok, parlak çekirdek + koyu kenar.

| Dosya adı | Hedef klasör | Boyut | Pivot | Animasyonlar | Araç + maliyet | Prompt | Durum |
|---|---|---|---|---|---|---|---|
| `slash_light_01_NN.png` | Art/VFX/Slash | 64×64 | merkez-sol | 5 @ 24 | vfx_workbench · 0 | A crescent sword slash arc sweeping left to right, white core fading to orange edge, quick and sharp. pixel art | ⬜ (🟨 `Slash Effect.png`) |
| `slash_light_02_NN.png` | Art/VFX/Slash | 64×64 | merkez-sol | 5 @ 24 | vfx_workbench · 0 | A crescent sword slash arc sweeping right to left, mirrored second-combo hit, white core and orange edge. pixel art | ⬜ |
| `slash_light_03_NN.png` | Art/VFX/Slash | 64×64 | merkez-sol | 6 @ 24 | vfx_workbench · 0 | A wide downward-forward finishing slash arc, thicker, white core with bright orange and a few ember sparks. pixel art | ⬜ |
| `slash_heavy_NN.png` | Art/VFX/Slash | 96×96 | merkez-sol | 7 @ 20 | vfx_workbench · 0 | A huge heavy sword slash, thick arc with shockwave ring on impact, white-hot center, deep orange edge. pixel art | ⬜ |
| `slash_spin_NN.png` | Art/VFX/Slash | 96×96 | merkez | 8 @ 24 | vfx_workbench · 0 | A full 360 degree spinning blade ring around the center, white-orange swirling arc with ember trails. pixel art, top-down | ⬜ |
| `hit_spark_NN.png` | Art/VFX/Hit | 32×32 | merkez | 4 @ 24 | vfx_workbench · 0 | A small white impact spark burst with four short radiating lines and tiny orange flecks. pixel art | ⬜ |
| `hit_crit_NN.png` | Art/VFX/Hit | 48×48 | merkez | 5 @ 24 | vfx_workbench · 0 | A big star-shaped yellow-orange critical hit flash with sharp rays and a white center. pixel art | ⬜ |
| `dash_ghost.png` | Art/VFX/Dash | 40×40 | bottom-center | — (hero karesinin tint'li kopyası, kodla) | kod/materyal · 0 | (sprite gerekmez: hero karesi kırmızı-turuncu tint + alfa) | 🟨 kodla |
| `dash_dust_NN.png` | Art/VFX/Dash | 32×32 | merkez | 5 @ 16 | vfx_workbench · 0 | A small ground dust puff kicked up by quick movement, pale brown, expanding and fading. pixel art, top-down | ⬜ |
| `fx_fire_burn_NN.png` | Art/VFX/Element | 32×32 | merkez | 6 @ 12 (döngü) | vfx_workbench · 0 | Small flames licking upward, orange to yellow with dark red base, looping burn effect on a creature. pixel art | ⬜ |
| `fx_poison_cloud_NN.png` | Art/VFX/Element | 32×32 | merkez | 6 @ 10 (döngü) | vfx_workbench · 0 | A bubbling toxic green gas cloud with rising droplets, looping. pixel art | ⬜ |
| `fx_ice_frost_NN.png` | Art/VFX/Element | 32×32 | merkez | 6 @ 10 + `fx_ice_freeze` 1 kare | vfx_workbench · 0 | Frost crystals forming and spreading, pale cyan and white, with a tiny sparkle. pixel art | ⬜ |
| `fx_lightning_chain_NN.png` | Art/VFX/Element | 48×16 | sol-merkez | 5 @ 24 | vfx_workbench · 0 | A jagged yellow-white lightning bolt segment between two points, bright flicker with blue edge. pixel art | ⬜ |
| `fx_spawn_telegraph_NN.png` | Art/VFX/Enemy | 48×48 | merkez | 8 @ 10 (halka dolar) | vfx_workbench · 0 | A glowing ground ring warning of an enemy about to appear, red-orange pulsing runes inside a circle, top-down. pixel art | ⬜ |
| `fx_enemy_death_NN.png` | Art/VFX/Enemy | 48×48 | merkez | 7 @ 20 | vfx_workbench · 0 | A burst of fragments and dark smoke with a white flash at start, enemy disintegrating outward. pixel art | ⬜ |
| `fx_attack_telegraph_NN.png` | Art/VFX/Enemy | 32×32 | merkez | 4 @ 12 | vfx_workbench · 0 | A red warning mark on the ground, exclamation-like pulsing marker for incoming attack. pixel art, top-down | ⬜ |
| `drop_gold_NN.png` | Art/VFX/Drops | 12×12 | merkez | 6 @ 10 (dönen para) | vfx_workbench · 0 | A small spinning gold coin with a bright glint. STYLE | ⬜ |
| `drop_ember_NN.png` | Art/VFX/Drops | 12×12 | merkez | 6 @ 10 | vfx_workbench · 0 | A small glowing ember shard, orange-red, floating with tiny sparks (permanent currency "Kor Parçası"). STYLE | ⬜ |
| `drop_boss_heart_NN.png` | Art/VFX/Drops | 20×20 | merkez | 6 @ 8 | vfx_workbench · 0 | A dark beating crimson heart gem with veins of orange light, pulsing glow. STYLE | ⬜ |
| `fx_heal_NN.png` | Art/VFX/Pickup | 32×32 | merkez | 6 @ 14 | vfx_workbench · 0 | Rising soft green-white plus-shaped sparkles and light motes, healing effect. pixel art | ⬜ |
| `fx_boon_aura_{common,rare,epic,legendary}_NN.png` | Art/VFX/Boon | 64×64 | merkez | 8 @ 16 (×4 renk) | vfx_workbench · 0 | An energy burst ring rising around the hero in the rarity color (gray, blue, purple, gold), with upward-floating sparks. pixel art | ⬜ |
| `fx_levelup_NN.png` | Art/VFX/Boon | 64×64 | merkez | 8 @ 16 | vfx_workbench · 0 | A column of golden light with spiraling sparks rising upward. pixel art | ⬜ |
| `fx_door_lock_NN.png` | Art/VFX/World | 48×48 | merkez | 6 @ 14 | vfx_workbench · 0 | Magical chains and glowing red seal slamming onto a door, with a small shockwave. pixel art | ⬜ |
| `fx_room_clear_NN.png` | Art/VFX/World | 64×64 | merkez | 8 @ 14 | vfx_workbench · 0 | A soft golden shockwave ring expanding with sparkle particles, room cleared. pixel art | ⬜ |
| `fx_projectile_hit_NN.png` | Art/VFX/Hit | 24×24 | merkez | 4 @ 20 | vfx_workbench · 0 | A small puff impact of a projectile hitting a target, colored per element (tint via code). pixel art | ⬜ |

### 3.4 Düşmanlar — Bölge 1 (Çürükorman)

> **Üretim durumu (2026-12-04):** `moss_slime` → PixelLab obje `a8c9f8b6-4f0b-47c4-9cec-890ba0b8ccd4` (create_map_object 40×40, 1 üretim) + v3 4 karelik idle / move / attack / death (4 üretim). Ham: `ArtSource/PixelLab/moss_slime/`. Görünüm iyi, ancak v3 obje animasyonlarında hareket çok az (attack/death kareleri birbirine yakın) → oyunda squash/stretch, lunge hızı ve ölüm VFX'i kodla eklenir; ileride `animate_object` pixminimax 8 kare ile yeniden denenebilir. **Not:** non-humanoid düşmanlar için `create_character v3` değil `create_map_object` + `animate_object` kullanılmalı (v3 karakter her zaman insansı çizer).

Tek yön **east** (west = flip). Tuval M=40 (L=64 tank). Palet: düşük doygun yeşil/kahve/çürük sarı. Outline: siyah.
**Animasyon kuralı:** `telegraph` (okunur uyarı) saldırının ilk kareleridir; ek olarak oyunda `fx_attack_telegraph` zemin işareti + renk flaşı kodla çalışır.
**Standart set (özel olmayanlarda):** idle 4 @ 6 · move 6 @ 10 · telegraph 4 @ 10 · attack 5 @ 14 · hurt 3 @ 12 · death 8 @ 12.

| Dosya adı | Hedef klasör | Boyut | Pivot | Animasyonlar (ad: kare @ fps) | Araç + maliyet | Prompt | Durum |
|---|---|---|---|---|---|---|---|
| `moss_slime_{idle,move,telegraph,attack,hurt,death}_e_NN.png` — **Atılan koşucu** | Art/Enemies/Forest/MossSlime | 40×40 | bottom-center | standart set; attack = ileri atılma 5 kare | create_character v3 (2) + idle/move/attack/hurt/death (6) · 8 | A squat moss-covered slime creature, murky green body with rotten yellow spots, two small glowing yellow eyes, crouched and ready to lunge, small roots on its back. STYLE | 🟨 (eski `Blue Slime`) ⬜ |
| `thorn_spitter_{...}_e_NN.png` — **Menzilli** | Art/Enemies/Forest/ThornSpitter | 40×40 | bottom-center | standart; attack: telegraph 4 + shoot 4 @ 12 (ağız şişer, tükürür) | create_character v3 + 5 anim · 8 | A hunched thorny bramble creature with a bulb-like head ringed by long sharp thorns, gaping mouth that spits thorns, twisted dark green vines and brown bark skin, pale yellow glow in its throat. STYLE | ⬜ |
| `spore_glob_NN.png` — Spitter mermisi | Art/Enemies/Forest | 12×12 | merkez | fly: 4 @ 12; hit: 4 @ 16 | create_1_direction_object · 1 | A small glowing toxic yellow-green spore glob with a dark outline, slightly dripping. STYLE | ⬜ |
| `bark_brute_{...}_e_NN.png` — **Zırhlı tank** | Art/Enemies/Forest/BarkBrute | 64×64 | bottom-center | standart; attack = ağır yumruk 7 kare @ 12; `poise_break` 4 @ 10 (sersemleme) | create_character v3 (4, >64 px) + 6 anim · 10 | A huge hulking tree-bark brute with thick wooden armor plates, mossy shoulders, small angry eyes, heavy stump-like fists, dark brown and olive tones. STYLE | ⬜ |
| `boom_shroom_{...}_e_NN.png` — **Patlayan mantar** | Art/Enemies/Forest/BoomShroom | 32×32 | bottom-center | idle 4 @ 6 · move 6 @ 12 · telegraph (fuse, şişme) 6 @ 12 · attack/explode 5 @ 16 · hurt 3 · death = explode | create_character v3 + 5 anim · 8 | A round fat red-brown mushroom with a cracked cap glowing orange from inside, tiny legs, volatile and about to burst, spots on the cap. STYLE | 🟨 (eski `MushroomMonster`) ⬜ |
| `spore_mother_{...}_e_NN.png` — **Çağırıcı** | Art/Enemies/Forest/SporeMother | 40×40 | bottom-center | idle 4 @ 6 · move 4 @ 8 (süzülür) · telegraph 4 · summon 8 @ 10 · hurt 3 · death 8 | create_character v3 + 6 anim · 9 | A bloated fungal matriarch creature, tall swollen mushroom body covered in pulsing spore sacs, drooping frilled cap like a veil, thin root-like arms, hollow glowing green eyes, faint green spore haze. STYLE | ⬜ |
| `sprout_minion_{idle,move,attack,hurt,death}_e_NN.png` — Çağırıcı minyonu | Art/Enemies/Forest/SproutMinion | 24×24 | bottom-center | idle 4 @ 6 · move 4 @ 12 · attack 3 @ 12 · hurt 2 @ 12 · death 5 @ 14 | standart karakter (1) + 4 anim · 6 (düşük çözünürlük şablon) | A tiny angry sprout creature with two leaf ears and a bulb body, bright sickly green with brown roots as feet, sharp little teeth. STYLE | ⬜ |
| `elite_marker_NN.png` — Elit halka/bayrak | Art/VFX/Enemy | 48×48 | merkez | 6 @ 10 (döngü) | vfx_workbench · 0 | A pulsing ground ring and small floating crown mark for elite enemies, gold-dark red. pixel art, top-down | ⬜ |
| `shield_overlay_NN.png`, `reflect_overlay_NN.png` — Elit modifier'ları | Art/VFX/Enemy | 48×48 | merkez | 6 @ 10 | vfx_workbench · 0 | A translucent bubble shield (armored) / mirror-shard shimmer (reflect), thin outline of light. pixel art | ⬜ |

**Kaynak eşlemesi (2026-12-04, hazır paketler; PixelLab harcaması yok):** kadro `Assets/New Assets/` içinden `Tools/Art/Import Enemy Art` ile `Art/Enemies/<Pascal>/Frames/<id>_<anim>_<dir>_NN.png` karelerine bölünür (karakter başına TEK ortak kırpma kutusu, +2 px pay, ayaklar alt kenarda, yatayda hücre merkezine simetrik; PPU 16, Point, bottom-center). Yönler: 4 yönlü paketlerde s/e/n (west = east flip), tek yönlülerde yalnız e. Controller state'leri `<anim>_<dir>`; `stun` yalnızca golemde.

| Kimlik | Kaynak (New Assets altında) | Yön | Anim eşlemesi |
|---|---|---|---|
| `black_wolf` | Enemy_Single_Winter_Canines/Canines/Canine_Black_* (48×32; kaynak SOLA bakar → içe aktarırken aynalanır) | e | idle=Idle · move=Run · attack=Attack · hurt=Hit · death=Death · telegraph=attack ilk 2 kare |
| `bone_thrower` | Monster_Pack_40 Witch Doctor (128 hücre) yeşil/koyu HSV tonlu varyant (İskelet'in Attack/Skill sheet'i yok) | s/e/n | idle=Idle · move=Move · attack=Skill · hurt=idle[0] · death=sentetik (yassılma+solma) |
| `stone_golem` | Enemy_Galore_I/Golem Armored (64 hücre) + No Armor ölüm | e | idle=Armor_Idle · move=Armor_Run · attack=Armor_AttackA · hurt=Armor_Hit(4) · **stun=Armor_ArmorBreak** · death=DeathA+DeathB (zırhsız) |
| `flame_skull` | Enemy_Galore_I/Skull Bones_SingleSkull_* | e | idle=Idle · move=Fly · telegraph=Hit · attack=Death ilk 4 kare (patlama) · hurt=Hit · death=Death |
| `witch_doctor` | Monster_Pack_40 Witch Doctor | s/e/n | idle=Idle · move=Move · attack=Skill (çağırma) · hurt=idle[0] · death=sentetik |
| `rat` | Enemy_Galore_I/Rat | e | idle=Idle · move=Run · attack=Attack · hurt=Hit · death=Death |
| `boar` | Monster_Pack_21 Updated Boar (128 hücre) | s/e/n | idle=Idle · move=Move · attack=Attack (kare 1 = sarı hücum oku) · hurt=idle[0] · death=sentetik |
| `grumhal` (geçici boss) | Golem Armored 2× (integer nearest) + yosun yeşili/kabuk kahvesi HSV tonu → `Art/Bosses/Grumhal/Frames` | e | idle/attack/hurt/death/telegraph; PixelLab boss gelince aynı dosya adlarıyla değişir |

Lisans: paketlerde lisans dosyası yok; yayın öncesi itch/Patreon sayfalarından teyit (MANUAL_STEPS).

### 3.5 Düşmanlar — Bölge 2 ve 3 (taslak; Faz 9)

Her bölgede en az 4–5 tip: koşucu / menzilli / tank / patlayıcı / çağırıcı. Her biri standart set + ≈8–10 üretim. Prompt'lar üretim öncesi netleştirilir.

| Bölge | Rol | Ad (öneri) | Boyut | Kısa prompt | Durum |
|---|---|---|---|---|---|
| 2 Batık Mahzenler | Koşucu | `crypt_thrall` | 40 | Water-logged skeleton thrall with rusted blade, pale blue-gray bones, moss in ribs. STYLE | ⬜ |
| 2 | Menzilli | `drowned_archer` | 40 | Drowned archer corpse with algae-covered rags, dripping water, crude bow. STYLE | ⬜ |
| 2 | Tank | `bone_warden` | 64 | Massive armored bone knight with tower shield made of ribcage. STYLE | ⬜ |
| 2 | Patlayıcı | `cursed_urn` | 32 | Walking cracked burial urn leaking green-blue spirit fire, about to burst. STYLE | ⬜ |
| 2 | Çağırıcı | `grave_acolyte` | 40 | Hooded acolyte with a lantern of trapped souls, raises small ghost bats. STYLE | ⬜ |
| 3 Kül Derinlikleri | Koşucu | `cinder_imp` | 40 | Small black imp with glowing lava cracks and spiked tail. STYLE | ⬜ |
| 3 | Menzilli | `ash_spitter` | 40 | Charcoal creature with open ember-filled throat spitting fireballs. STYLE | ⬜ |
| 3 | Tank | `magma_golem` | 64 | Hulking basalt golem with glowing magma veins, slow and heavy. STYLE | ⬜ |
| 3 | Patlayıcı | `fire_wisp` | 24 | Floating living flame bomb with angry face, pulsing red-orange. STYLE | ⬜ |
| 3 | Çağırıcı | `ember_priest` | 40 | Cinder priest with burning censer, summons small fire sprites. STYLE | ⬜ |
| 4 Taht Salonu | Karışık elit | `throne_guard`, `void_knight`, `court_mage` | 40–64 | Royal dungeon guards in tattered purple-black armor with gold trim; arena enemies of mixed roles. STYLE | ⬜ |

### 3.6 Boss'lar

Boss tuvali 96–128 px, east yön (flip), pivot bottom-center. Her boss: 3 faz; her saldırı telegraph'lı.

**Grumhal — Çürükorman'ın Kabuk Kralı (128×128, tam set):**

| Dosya adı | Hedef klasör | Boyut | Pivot | Animasyonlar (ad: kare @ fps) | Araç + maliyet | Prompt | Durum |
|---|---|---|---|---|---|---|---|
| `grumhal_base_e.png` | Art/Bosses/Grumhal | 128×128 | bottom-center | — | create_character_pro / v3 · ≈4 | Grumhal, the Bark King: a gigantic ancient tree-ent with a crown of broken antlers and dead branches, glowing orange eyes in a split bark face, thick root arms, moss and mushrooms growing on shoulders, dark brown and sickly green. STYLE | ⬜ |
| `grumhal_idle_e_NN.png` | ↑ | 128×128 | ↑ | idle: 8 @ 6 | v3 custom · 2 | Slow heavy breathing, branches sway, glowing eyes pulse. | ⬜ |
| `grumhal_walk_e_NN.png` | ↑ | 128×128 | ↑ | walk: 8 @ 8 | v3 custom · 2 | Slow thudding walk, roots dragging, ground-shaking steps. | ⬜ |
| `grumhal_intro_e_NN.png` | ↑ | 128×128 | ↑ | intro: 12 @ 10 (yerden çıkma/uyanma + kükreme) | v3 custom · 3 | Rises from the ground in a burst of soil and roots, wakes up, throws head back and roars. | ⬜ |
| `grumhal_attack_slam_e_NN.png` | ↑ | 128×128 | ↑ | telegraph 4 + slam 6 @ 12 (toplam 10; telegraph kare sayısı kodda ayrılır) | v3 custom · 3 | Raises both root fists high overhead, holds, then crashes them into the ground with shockwave. | ⬜ |
| `grumhal_attack_sweep_e_NN.png` | ↑ | 128×128 | ↑ | sweep: 8 @ 12 | v3 custom · 2 | Wide horizontal sweeping branch-arm swing after a clear windup. | ⬜ |
| `grumhal_attack_summon_e_NN.png` | ↑ | 128×128 | ↑ | summon: 8 @ 10 | v3 custom · 2 | Roots plunge into the ground, glowing green, sprouts burst out around him. | ⬜ |
| `grumhal_attack_rootburst_e_NN.png` | ↑ | 128×128 | ↑ | root_burst: 8 @ 12 (faz 2/3) | v3 custom · 2 | Slams ground; lines of thorny roots erupt toward the target. | ⬜ |
| `grumhal_hurt_e_NN.png` | ↑ | 128×128 | ↑ | hurt: 3 @ 12 | v3 custom · 1 | Recoils briefly, flash of bark chips. | ⬜ |
| `grumhal_phase_e_NN.png` | ↑ | 128×128 | ↑ | phase_transition: 10 @ 10 (kabuk çatlar, kor parlar) | v3 custom · 2 | Bark cracks open revealing glowing ember-orange core, roars, bark shards fly off. | ⬜ |
| `grumhal_death_e_NN.png` | ↑ | 128×128 | ↑ | death: 14 @ 10 | v3 custom · 3 | Slowly crumbles, light inside fades, collapses into a pile of branches and glowing embers. | ⬜ |
| `grumhal_phase2_overlay.png` | ↑ | 128×128 | ↑ | — (kor çatlak katmanı; kodla veya ikinci base) | pixelart_workbench · 0 | Overlay of glowing cracks for phase 2 and 3. | ⬜ |

**Diğer boss'lar (taslak, Faz 9):**

| Boss | Boyut | Kısa prompt | Üretim ≈ | Durum |
|---|---|---|---|---|
| **Vharok** — Kemik Bekçisi | 112 | A towering skeletal warden in rusted plate holding a huge flooded-tomb halberd, glowing pale blue eye sockets, tattered cloak. STYLE | 24 | ⬜ |
| **Seraphel** — Kör Rahibe | 96 | A blind priestess with blindfold wrapped in ash-gray cloth, floating, burning wings, cinder halo, lava cracks along robe. STYLE | 24 | ⬜ |
| **Morvane** — Zindan Lordu | 128 | A dark dungeon lord in horned black-purple armor and torn crimson cape, wielding a huge cruel greatsword, golden accents. STYLE | 26 | ⬜ |
| **Zindanın Kalbi** (true boss) | 128 | A huge living dungeon heart of dark flesh and stone with orange veins, chains and eyes, pulsing. STYLE | 22 | ⬜ |

### 3.7 Çevre

**Bölge 1 (mystic_woods_2.2 üzerinde tamamlama):**

| Dosya adı | Hedef klasör | Boyut | Pivot | Animasyonlar | Araç + maliyet | Prompt | Durum |
|---|---|---|---|---|---|---|---|
| `forest_grass_inner_corners.png` | Art/Environment/Forest | 16×16 hücre (sheet) | — | — (RuleTile iç köşe/diyagonal eksikleri) | pixelart_workbench · 0 (mevcut `plains.png` ile eşleştirerek çizim) | Inner-corner and diagonal join tiles matching existing forest grass-and-cliff tileset, same palette. top-down tile | ⬜ |
| `forest_wall_tileset.png` | Art/Environment/Forest | 16×16 hücre, 47-blob | — | — | create_topdown_tileset · 2 | Dark forest wall tileset: thick gnarled roots and mossy bark forming impassable cave-wall edge, top-down, matches existing mystic woods ground. STYLE | ⬜ (🟨 `walls.png`) |
| `door_{n,s,e,w}_{closed,open}.png` | Art/Environment/Forest/Doors | 32×32 | bottom-center | `door_lock`: 6 @ 14 · `door_unlock`: 6 @ 14 | create_8_direction_object veya 1_direction ×2 + anim · 3 | A wooden gate between twisted tree trunks with iron bands and a glowing red rune lock; closed and open versions. STYLE | ⬜ (🟨 `wooden_door`) |
| `godray_{01,02,03}.png` | Art/Environment/Forest/Light | 32×96 | üst-merkez | — (alfa gradyan, kodla hafif salınım) | pixelart_workbench · 0 | A soft diagonal sunbeam shape, pale warm yellow, transparent edges. pixel art | ⬜ |
| `particle_firefly_NN.png` | Art/Environment/Forest/Particles | 4×4 | merkez | blink: 3 @ 6 | pixelart_workbench · 0 | A tiny glowing yellow-green firefly dot with a faint halo. pixel art | ⬜ |
| `particle_leaf_{01,02,03}_NN.png` | Art/Environment/Forest/Particles | 8×8 | merkez | tumble: 4 @ 8 | pixelart_workbench · 0 | A small falling autumn leaf in olive, brown or dull orange, tumbling. pixel art | ⬜ (🟨 `Leaf_Particle.png`) |
| `particle_dust_mote.png` | Art/Environment/Forest/Particles | 2×2 | merkez | — | pixelart_workbench · 0 | A pale floating dust mote. pixel art | ⬜ |
| `forest_room_floor_decor.png` | Art/Environment/Forest | sheet 16–32 hücre | bottom-center | — | pixelart_workbench / obje · 2 | Mushroom clusters, bones, ruined stumps, mossy rocks, roots, matching dark forest. STYLE | ⬜ |

**Bölge 2–4 tilesetleri (Faz 9):**

| Dosya adı | Hedef klasör | Boyut | Pivot | Animasyonlar | Araç + maliyet | Prompt | Durum |
|---|---|---|---|---|---|---|---|
| `crypt_ground_tileset.png` | Art/Environment/Crypt | 16×16, 16 + 47 | — | — | create_topdown_tileset · 2 | Flooded crypt stone floor, cold gray-blue slabs with cracks and shallow puddles. top-down tileset. STYLE | ⬜ |
| `crypt_wall_tileset.png` | Art/Environment/Crypt | 16×16, 47-blob | — | — | create_topdown_tileset · 2 | Damp dungeon stone brick wall with roots and moss, dark. top-down tileset. STYLE | ⬜ |
| `crypt_torch_NN.png` | Art/Environment/Crypt | 16×24 | bottom-center | flame: 6 @ 10 | pixelart_workbench · 0 | A wall torch with orange flame, iron holder. STYLE | ⬜ (🟨 `Torche.png`) |
| `ashen_ground_tileset.png` | Art/Environment/Ashen | 16×16 | — | — | create_topdown_tileset · 2 | Charred black volcanic stone floor with glowing orange cracks and ash. top-down tileset. STYLE | ⬜ |
| `ashen_wall_tileset.png` | Art/Environment/Ashen | 16×16, 47-blob | — | — | create_topdown_tileset · 2 | Jagged obsidian cliff walls edged with ember glow. top-down tileset. STYLE | ⬜ |
| `ashen_lava_NN.png` | Art/Environment/Ashen | 16×16 | — | bubble: 6 @ 6 | create_topdown_tileset veya workbench · 1 | Animated molten lava tile with bright yellow-orange flow. top-down. STYLE | ⬜ |
| `throne_ground_tileset.png` | Art/Environment/Throne | 16×16 | — | — | create_topdown_tileset · 2 | Grand throne hall floor: black marble with purple-red carpet and gold inlay. top-down tileset. STYLE | ⬜ |
| `throne_wall_tileset.png` | Art/Environment/Throne | 16×16, 47-blob | — | — | create_topdown_tileset · 2 | Gothic black stone walls with gold trim and hanging banners. top-down tileset. STYLE | ⬜ |
| `heartcore_ground_tileset.png` | Art/Environment/HeartCore | 16×16 | — | pulse: 4 @ 4 | create_topdown_tileset · 2 | Organic dark flesh-and-stone floor with pulsing orange veins. top-down tileset. STYLE | ⬜ |

### 3.8 Props

| Dosya adı | Hedef klasör | Boyut | Pivot | Animasyonlar | Araç + maliyet | Prompt | Durum |
|---|---|---|---|---|---|---|---|
| `chest_{closed,open}.png` + `chest_open_NN.png` | Art/Props | 24×24 | bottom-center | open: 5 @ 12 | create_1_direction_object · 1 | A dark wooden treasure chest with iron bands and an ember-orange lock glow, closed and open versions. STYLE | 🟨 (mystic_woods chest) |
| `shop_stand.png` | Art/Props | 48×32 | bottom-center | — | create_1_direction_object · 1 | A merchant stall with a ragged awning, lantern, and trinkets on display, dark fantasy. STYLE | ⬜ |
| `fountain_NN.png` | Art/Props | 40×40 | bottom-center | flow: 6 @ 8 (döngü) | create_1_direction_object + anim · 1–2 | A cracked stone fountain with glowing pale green-blue healing water pouring from a skull mouth. STYLE | ⬜ |
| `altar_NN.png` | Art/Props | 32×32 | bottom-center | glow: 4 @ 6 | create_1_direction_object · 1 | A dark stone altar with a floating ember crystal above it and carved runes glowing orange. STYLE | ⬜ |
| `weapon_rack.png` | Art/Props | 40×32 | bottom-center | — | create_1_direction_object · 1 | A wooden weapon rack holding a sword, bow and staff, with empty slots, hub camp. STYLE | ⬜ |
| `codex_lectern.png` | Art/Props | 32×32 | bottom-center | — | create_1_direction_object · 1 | A wooden lectern with an open ancient book glowing faintly, parchment and candles. STYLE | ⬜ |
| `hub_campfire_NN.png` | Art/Props | 32×32 | bottom-center | burn: 10 @ 10 | mevcut + gerekirse yeniden · 0–1 | A crackling campfire ringed by stones, orange flames and rising sparks. STYLE | 🟨 (mevcut `camp fire v4.png`; PPU düzeltilecek) |
| `barrel`, `vase`, `crate`, `bush`, `trees ×3`, `rocks ×6` | Art/Props (taşınır) | mevcut | bottom-center | mevcut kırılma animasyonları | — · 0 | (mevcut asset'ler; yalnız import düzeltmesi) | ✅ / 🟨 |
| `door_reward_marker` bkz. UI | | | | | | | |

### 3.9 UI

Merkez pivot; 9-slice'larda border değeri meta'ya yazılır. Tüm UI pixel art, siyah/koyu outline, palet: koyu kömür + kor turuncusu + soluk kemik beyazı.

| Dosya adı | Hedef klasör | Boyut | Pivot | Animasyonlar | Araç + maliyet | Prompt | Durum |
|---|---|---|---|---|---|---|---|
| `ui_panel_9slice.png` | Art/UI/Panels | 48×48 (kenar 8) | merkez | — | create_ui_asset · 1 | A dark fantasy UI panel frame, charcoal fill with riveted rusty iron border and small ember-orange corner accents, 9-slice friendly. STYLE | ⬜ (🟨 FreeUI) |
| `ui_button_{normal,hover,pressed,disabled}.png` | Art/UI/Buttons | 64×24 (kenar 6) | merkez | — | create_ui_states · 2 | A dark fantasy button, iron-framed with ember-orange glow on hover, four states. STYLE | ⬜ |
| `ui_card_frame_{common,rare,epic,legendary}.png` | Art/UI/Cards | 80×112 | merkez | legendary: parıltı 6 @ 8 | create_ui_asset · 4 | Tall boon card frame, ornate dark border in rarity color (gray, blue, purple, gold), empty center, subtle corner ornaments. STYLE | ⬜ |
| `ui_rarity_gem_{common,rare,epic,legendary}.png` | Art/UI/Cards | 12×12 | merkez | — | create_ui_asset · 1 (4'lü sheet) | Four small cut gems in gray, blue, purple, gold. STYLE | ⬜ |
| `ui_hp_bar_frame.png` + `ui_hp_bar_fill.png` | Art/UI/HUD | 96×16 | sol | — | create_ui_asset · 1 | A horizontal health bar frame with iron ends and a dark inner slot, plain red fill strip. STYLE | ⬜ (🟨 mevcut) |
| `ui_dash_pip_{full,empty}.png` | Art/UI/HUD | 12×12 | merkez | recharge: 4 @ 8 | create_ui_asset · 1 | A small diamond charge pip, glowing ember-orange full and dark empty. STYLE | ⬜ |
| `ui_ability_radial_{frame,fill}.png` | Art/UI/HUD | 40×40 | merkez | — | create_ui_asset · 1 | A circular ability slot frame with iron ring and dark center, for cooldown fill. STYLE | ⬜ |
| `ui_minimap_{room,current,boss,shop,...}.png` | Art/UI/Map | 8×8 | merkez | — | create_ui_asset · 1 (sheet) | Tiny minimap room markers: square room, player dot, skull boss, coin shop, heart fountain. STYLE | 🟨 (`minimap_player.png`) |
| `ui_door_reward_{boon,weapon,gold,heal,shop,event,elite,boss}.png` | Art/UI/Door | 24×24 | merkez | float: 4 @ 6 | create_ui_asset · 2 (4'lü sheet ×2) | Small floating reward emblems above doors: glowing card (boon), sword (weapon), coin pile (gold), heart (heal), coin bag (shop), question rune (event), skull crown (elite/boss). STYLE | ⬜ |
| `ui_currency_{gold,ember,heart}.png` | Art/UI/Icons | 16×16 | merkez | — | create_ui_asset · 1 (sheet) | Currency icons: gold coin, ember shard (permanent), crimson boss heart. STYLE | ⬜ |
| `ui_element_{fire,poison,ice,lightning}.png` | Art/UI/Icons | 16×16 | merkez | — | create_ui_asset · 1 (sheet) | Four element icons: flame, poison drop with skull, snowflake crystal, lightning bolt, each in its color. STYLE | ⬜ |
| `ui_ability_{shadow_veil,war_cry,time_warp,shield_break,spirit_call}.png` | Art/UI/Icons | 24×24 | merkez | — | create_ui_asset · 2 | Five ability icons: shadowy cloak, roaring mouth, hourglass, cracked shield, ghost spirit. STYLE | ⬜ |
| `ui_cursor.png`, `ui_crosshair.png` | Art/UI | 16×16 / 24×24 | merkez | — | create_ui_asset · 1 | A small ember-orange aiming reticle with thin cross lines and a black outline; plus a pointer arrow. STYLE | 🟨 (`Cursor.png`) |
| `logo_emberwick.png` | Art/UI/Logo | 128×48 | merkez | flicker: 4 @ 6 | create_ui_asset · 1–2 | Studio logo "EmberWick Games": a lit candle wick with glowing ember, pixel lettering. STYLE | ⬜ |
| `logo_game.png` | Art/UI/Logo | 192×64 | merkez | — | create_ui_asset · 1–2 | Dark fantasy roguelite title logo with flaming letters on carved stone, ember sparks (başlık sabit olunca üretilir). STYLE | ⬜ |
| `ui_save_spinner_NN.png` | Art/UI/HUD | 16×16 | merkez | spin: 6 @ 10 | pixelart_workbench · 0 | A small ember-orange spinning circle for autosave. pixel art | ⬜ |
| `ui_menu_bg_layers` (3–4 parallax katman) | Art/UI/Menu | 320×180 | — | — | create_image_pro · 3 | Dark fantasy ruined forest camp at dusk, layered parallax: far trees, mid trees, foreground fireflies. STYLE | ⬜ |

**Boon ikonları (24+; 16×16, merkez; 4'lü sheet'ler halinde üretilir, ≈6 üretim):**
Prompt şablonu: `Icon of <motif>, centered, bold readable silhouette, single black outline, <category color> accent. dark fantasy pixel art, no dithering.`

| # | Dosya | Motif | Kategori |
|---|---|---|---|
| 1 | `icon_boon_damage_flat` | cracked red sword blade | Hasar |
| 2 | `icon_boon_damage_pct` | flaming fist | Hasar |
| 3 | `icon_boon_attack_speed` | blade with speed lines | Saldırı hızı |
| 4 | `icon_boon_move_speed` | winged boot | Hareket |
| 5 | `icon_boon_max_hp` | heart with iron band | Can |
| 6 | `icon_boon_crit_chance` | target with spark | Kritik |
| 7 | `icon_boon_crit_mult` | exploding star | Kritik |
| 8 | `icon_boon_dash_charge` | double chevron arrows | Dash |
| 9 | `icon_boon_dash_damage` | dash blade trail | Dash |
| 10 | `icon_boon_dash_cooldown` | hourglass with arrow | Dash |
| 11 | `icon_boon_fire_dot` | burning ember | Ateş |
| 12 | `icon_boon_fire_nova` | ring of flames | Ateş |
| 13 | `icon_boon_poison_stack` | dripping toxic flask | Zehir |
| 14 | `icon_boon_poison_cloud` | green skull cloud | Zehir |
| 15 | `icon_boon_ice_slow` | frozen footprint | Buz |
| 16 | `icon_boon_ice_freeze` | ice crystal block | Buz |
| 17 | `icon_boon_lightning_chain` | chained bolts | Şimşek |
| 18 | `icon_boon_lightning_strike` | sky bolt hitting ground | Şimşek |
| 19 | `icon_boon_lifesteal` | fanged heart | Hayatta kalma |
| 20 | `icon_boon_armor` | iron chestplate | Hayatta kalma |
| 21 | `icon_boon_gold_find` | overflowing coin bag | Ekonomi |
| 22 | `icon_boon_luck` | four-leaf clover with dice | Şans |
| 23 | `icon_boon_duo_plasma` | fire and lightning fused | Duo (Ateş+Şimşek) |
| 24 | `icon_boon_duo_toxic_frost` | poison and ice swirl | Duo |
| 25 | `icon_boon_legendary_phoenix` | rising phoenix | Efsanevi |
| 26 | `icon_boon_revive` | ankh with ember | Hayatta kalma |

Durum: tümü ⬜. Maliyet toplamı ≈ 6–8.

### 3.10 Portreler (48×48)

| Dosya adı | Hedef klasör | Boyut | Pivot | Animasyonlar | Araç + maliyet | Prompt | Durum |
|---|---|---|---|---|---|---|---|
| `portrait_grumhal.png` | Art/UI/Portraits | 48×48 | merkez | — | create_portrait_character / create_image_pro · 1 | Bust portrait of Grumhal the Bark King, snarling bark face with glowing orange eyes, antler crown, dark background. STYLE | ⬜ |
| `portrait_vharok.png` | ↑ | 48×48 | ↑ | — | ↑ · 1 | Bust portrait of a skeletal warden with pale blue glowing eye sockets in rusted helm. STYLE | ⬜ |
| `portrait_seraphel.png` | ↑ | 48×48 | ↑ | — | ↑ · 1 | Bust portrait of a blindfolded priestess with ash-gray wrap and cinder halo. STYLE | ⬜ |
| `portrait_morvane.png` | ↑ | 48×48 | ↑ | — | ↑ · 1 | Bust portrait of a horned dungeon lord in black-purple armor, cruel golden eyes. STYLE | ⬜ |
| `portrait_heart.png` | ↑ | 48×48 | ↑ | — | ↑ · 1 | Portrait of a pulsing dark heart with eyes and chains. STYLE | ⬜ |
| `portrait_npc_keeper.png` (hub ateş bekçisi) | ↑ | 48×48 | ↑ | — | ↑ · 1 | Bust portrait of a scarred old camp keeper with a patched eye and a sarcastic grin, ember glow on face. STYLE | ⬜ |
| `portrait_npc_smith.png` (silah/sunak ustası) | ↑ | 48×48 | ↑ | — | ↑ · 1 | Bust portrait of a burly blacksmith with soot, leather apron, and glowing forge reflection. STYLE | ⬜ |
| `portrait_npc_scribe.png` (kodeks yazıcısı) | ↑ | 48×48 | ↑ | — | ↑ · 1 | Bust portrait of a thin hooded scribe with ink-stained fingers and round glasses. STYLE | ⬜ |
| `portrait_hero.png` | ↑ | 48×48 | ↑ | — | set_character_portrait · 0–1 | Bust portrait of Ember Wanderer, hooded, crimson cloak, ember glints. STYLE | ⬜ |

*(NPC adları öneridir; GDD'de netleşir.)*

### 3.11 Fontlar

| Dosya adı | Hedef klasör | Boyut | Gereksinim | Araç + maliyet | Durum |
|---|---|---|---|---|---|
| `font_ui_main.ttf` + TMP asset | Art/Fonts | 8 / 16 px ızgara | Pixel font; **ç ğ ı İ ö ş ü Ç Ğ Ö Ş Ü** + ASCII + noktalama + `…` `₺`; TMP **Dynamic atlas**; lisans OFL/CC0 | create_font · 1 (TR desteği doğrulanırsa) veya açık lisanslı TR destekli pixel font | ⬜ (🟨 BoldPixels: TR glif eksik) |
| `font_title.ttf` + TMP asset | Art/Fonts | 16–32 px | Boss isim kartı / başlıklar; aynı TR gereksinimi | create_font · 1 / açık lisans | ⬜ |
| `font_dialogue_blip` | — | — | (Ses tarafı, burada yok) | — | — |

---

## 4. Faz bağlantı özeti

| Faz | Gerekli sanat | Yoksa |
|---|---|---|
| F1 | hero (idle/run/dash/hurt/death/swing), kılıç, slash VFX, hit spark, dash dust | placeholder (§6) |
| F2 | Bölge 1 düşmanları + telegraph/ölüm VFX | eski Slime/Mushroom + placeholder |
| F3 | orman duvar/kapı/prop/godray/partikül | mystic_woods + placeholder |
| F4 | yay/asa, ok/orb, boon ikon+çerçeve, UI paneller, HUD | renkli etiketli kutular |
| F5 | Grumhal + portre + font | placeholder boss |
| F9 | Bölge 2–4, boss'lar | yalnız ilgili faz yaklaşınca |

---

## 5. Üretim iş akışı (AI)

1. Sıradaki kalemi bu dosyadan al, durumu ⏳ yap.
2. PixelLab'de üret (tek iş), sonucu `ArtSource/PixelLab/<asset>/` altına indir.
3. Art pipeline editor script'i kareleri `Assets/_Project/Art/...` altına yazar (dosya adları §1.3), AssetPostprocessor import'u uygular.
4. Animator/prefab bağları placeholder ile **aynı adlar** üzerinden zaten kurulu olduğundan sprite kendiliğinden değişir.
5. Unity MCP ile ekran kontrolü (boyut, pivot, kenar temizliği); sorun varsa yeniden üret.
6. Durumu ✅ yap, bu dosyayı güncelle.

---

## 6. Placeholder politikası

| Konu | Kural |
|---|---|
| Ne | Gerçek sanat gelene kadar **renkli, etiketli** (dosya adı + kısa rol yazılı) düz sprite'lar; **doğru boyut ve pivotta** |
| Renk kodu | Kahraman: kırmızı · Düşman: yeşil · Boss: mor · VFX: turuncu · Prop/Zemin: gri · UI: mavi |
| Ad | Gerçek sanatla **birebir aynı dosya adı** ve aynı klasör; üzerine yazılarak yer değiştirir (GUID/meta korunur) |
| Animasyon | Placeholder'da en az 2 kare (ör. renk titremesi) ve doğru kare sayısı; Animator clip'leri gerçek kare sayısını bekleyecek şekilde kurulur, eksik kare tekrarlanır |
| Import | `AssetPostprocessor` PPU 16 / Point / No compression / mipmap kapalı / pivot (dosya adı eşlemesinden) uygular; elle ayar yok |
| Eski sprite | Mevcut Slime/Mushroom/kılıç vb. 🟨 olarak kalır, yeni asset gelince `_Legacy` klasörüne arşivlenir veya silinir |
| Doğrulama | Placeholder'lı sahne Play Mode'da boyut/pivot açısından sorunsuz çalışmalı; gerçek sprite geldiğinde ek kod değişikliği gerekmemeli |

## Grumhal (2026-12-05)
PixelLab obje `86d10d37-d76e-49f5-9a94-c13656212478` (create_map_object 128×128, 1 üretim) + v3 4 karelik idle / attack (ezme) / roar (→ telegraph) / death (4 üretim). Ham: `ArtSource/PixelLab/grumhal/`. `Tools/Setup/Build Grumhal Boss` bu kareleri otomatik kullanır (yoksa geçici Golem'e düşer). Ölüm animasyonu zayıf olduğu için sonuna kodla çökme + solma kareleri eklenir.

## Çevre tileset boşlukları (Faz 1 kataloğundan, 2026-12-05)
Kaynak: `Docs/Environment/Catalog/CONSTRAINTS.md` ve `RELATIONS.md`. Üretim: PixelLab `create_topdown_tileset` (Faz 2), stil: MysticWoods (koyu 1 px outline, orta doygunluk, 16 px, top-down 3/4).

| # | İstek | Neden (kısıt) | Öncelik |
|---|---|---|---|
| E1 | Orman uçurumu 2–3 tile yüksek: güney yüzü + doğu/batı yan yüzleri + dış/iç köşeler + **merdiven** | C4: kademe okunmuyor, platolara çıkılamıyor | 🔴 |
| E2 | Çim varyantları (3–4) + koyu çim ve çim↔koyu çim geçişi | C2: tek düz çim | 🔴 |
| E3 | Taş zemin iç köşeleri (rim'li) + 2–3 çatlak/yosun dolgu varyantı | C6: L-şekilli meydan yok, tekrar | 🟠 |
| E4 | Taş duvar: doğu/batı/kuzey yüzleri, kapı açıklığı, dış/iç köşe, 3 tile yüksek yüz, 2. orta sütun varyantı | C8: duvar yalnızca güneye bakıyor | 🟠 |
| E5 | Zincirlenebilir su kıyısı (nehir/kanal, düz kıyı parçaları) | C5: büyük göl ve nehir yok | 🟡 |
| E6 | ~~Şeffaf decal seti~~ ✅ 2026-12-05: `_Project/Art/Environment/Forest/Decals/decal16_forest.png`, `decal8_forest.png` (MysticWoods decor'dan renk anahtarı, üretim harcanmadı) | C10 | — |

### PixelLab üretim kuyruğu (bakiye 2026-12-05: 0 üretim, $0, trial; `pro` mod trial'da yok)
Hak yenilenince sırayla (her biri standard, 16 px, 1 üretim). Her çıktı: `ew-tileset-analysis` → katalog → stil kontrolü (MysticWoods ile yan yana render) → onay.

| Sıra | İstek | create_topdown_tileset parametreleri |
|---|---|---|
| 1 | E2 çim ↔ koyu çim | lower "dark forest grass, shaded, short blades", upper "mid green meadow grass, small tufts" (grass üstte), transition_size 0, raggedness 0.45, shading "basic shading", detail "medium detail" |
| 2 | E2 çim ↔ çiçekli çim | lower "mid green meadow grass", upper "grass with scattered tiny white and orange flowers", transition_size 0 |
| 3 | E1 orman uçurumu | lower "dark forest floor grass", upper "raised grassy plateau top", transition_size 0.75 (25 tile, 2+ tile yüz), transition_description "brown earthen cliff face with roots and stones", side_wall_thickness 0.1, upper_walkable true, lower_walkable true |
| 4 | E3 taş zemin ↔ çim | lower "mid green meadow grass", upper "worn slate stone floor tiles, ruins", transition_size 0 (Wang: iç köşeler dahil) |
| 5 | E1 merdiven | `create_map_object` "stone stairs carved into an earthen cliff, top-down 3/4, 3 tiles wide, 2 tiles tall" (tileset değil) |

Not: zincirleme için 1'in çim base tile id'si 2–4'te `lower/upper_base_tile_id` olarak verilir. Standard mod çimi birebir değil yakın çizer; birebir uyum için tüm setlerde tek bir çim tile'ı kullanılır.
