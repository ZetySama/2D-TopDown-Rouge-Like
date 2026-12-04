# AUDIT — Faz 0 Proje Denetimi

Proje: 2D Top-Down RPG → EmberWick Roguelite dönüşümü. Kapsam: envanter, sürüm yükseltme sorunları, sistem kalitesi, kararlar, riskler.
Kaynaklar: kod denetimi, asset denetimi, Unity MCP ile editör ölçümleri, `ROGUELITE_MASTER_BRIEF.md` §2.

---

## 1. Özet

- Proje, Sebastian-tarzı bir "Zelda eğitim iskeleti": ~2,4k satır gerçek oyun mantığı, namespace yok, singleton + `GetComponent` + string bağımlı yapı.
- **Oyuncu hasar alamıyor**: `PlayerHealth`, kalp UI, pickup, `IDamageable`, pooling, async sahne yükleme ve EventBus yok. Mushroom "patlaması" yalnızca `Debug.Log` (`MushroomAI.cs:34`).
- Unity 6000.5.0f1 (6000.2.9f1'den yükseltildi). **Derleme: 0 error**, missing script prefab: 0, pembe materyal: 0. `Cursor.png` import uyarısı düzeltildi (Cursor tipi, RGBA32, readable, mipmap yok). Play Mode: Scene1 açılıyor, konsol 0 error / 0 warning.
- Görsel varlıklar tutarsız: ~72 oyun sprite'ı varsayılan import'ta (PPU 100, Bilinear, sıkıştırmalı); baskın düzen PPU 16 / Point. Projede 3 pipeline ayarı yanlış klasörde (`Sound Effects/Settings`).
- Ses ~68 MB (Assets'in %58'i); 3 müziğin lisansı belirsiz. `_Recovery` (9,6 MB) + `GİF.gif` (16 MB) + UNREF müzikler ≈ 52 MB çöp.
- Fizik/render ayarları top-down'a uygun değil: Physics2D gravity (0,-9,81), Transparency Sort Axis (0,0,1), tek sorting layer ("Default"), kalite seviyesi "Very Low".
- Karar: **tüm oyun kodu Rewrite** (`Assets/_Project/Scripts`, `EmberWick.Roguelite.*`); eski sahneler `_Legacy`'ye; Cinemachine/URP/mystic_woods/props/editor araçları **Keep**; input ve knockback **Refactor**.
- BoldPixels TMP asset'inde tüm Türkçe glifler yok; Faz 1'de çözülmeli.

---

## 2. Envanter

### 2.1 Unity, pipeline, input

| Başlık | Değer |
|---|---|
| Unity sürümü | 6000.5.0f1 (önceki: 6000.2.9f1) |
| Render pipeline | URP 17.5.0, **Renderer2D** (2D Renderer) |
| Pipeline asset konumu | `Assets/Sound Effects/Settings/UniversalRP.asset` + `Renderer2D.asset` (**yanlış klasör**) |
| Kalite seviyesi (aktif) | "Very Low" |
| Renk uzayı | Linear |
| Input | `activeInputHandler: 1` (`ProjectSettings.asset:773`) = **yalnızca yeni Input System 1.19.0** |
| `Input.GetKey/GetAxis` kullanımı | Yok (yalnız yorum satırları: `MouseFollow.cs:15`, `Staff.cs:50`, `Sword.cs:113`) |
| `PlayerInput` bileşeni | Yok; `new PlayerControls()` 5 ayrı yerde elle oluşturuluyor |

### 2.2 Paketler

| Paket | Sürüm | Durum |
|---|---|---|
| Cinemachine | 3.1.8 | Kullanılıyor (3.1.5'ten yükseltildi) |
| Input System | 1.19.0 | Kullanılıyor |
| Universal RP | 17.5.0 | Kullanılıyor |
| 2D Animation | 15.1.0 | Yüklü |
| Aseprite Importer | 5.0.3 | Yüklü |
| PSD Importer | 14.0.3 | Yüklü |
| SpriteShape | 15.0.3 | Yüklü |
| 2D Tilemap Extras | 8.0.3 | Kullanılıyor (RuleTile) |
| Timeline | 1.8.12 | Yüklü (boss sinematiği için kalacak) |
| uGUI | 2.5.0 | Kullanılıyor |
| Test Framework | 1.7.0 | Kalacak |
| MCP for Unity (`com.coplaydev.unity-mcp`) | — | Editör aracı |
| Visual Scripting | 1.9.11 | **Kullanılmıyor** → kaldır |
| Collab Proxy | 2.12.4 | **Kullanılmıyor** → kaldır |
| Multiplayer Center | — | **Kullanılmıyor** → kaldır |
| AI Navigation / Addressables / UniTask | — | Yok |

### 2.3 Sahneler

| Sahne | Boyut | Build'te | İçerik |
|---|---|---|---|
| `Scenes/Scene1.unity` | 3,1 MB | evet | Global Light 2D; Camera rig (CinemachineBrain + State-Driven Camera + CameraConfiner + Global Volume); Managers (HoverMenu, PauseMenu, FPSDisplay, CursorController); Canvas (FPS, Hearts, Active Inventory, Pause Menu, Minimap, FadeTranslation); Player; 5 BlueSlime; 3 Mushroom; TileSet (14 ağaç, 15 çalı, 7 obje); Grid + 4 Tilemap (Top, Grass, Trace, ForeGround); su sesleri; EventSystem (`InputSystemUIInputModule`); AreaExit; Scene Management + CameraController |
| `Scenes/Scene2.unity` | 1,3 MB | evet | Aynı iskelet, daha küçük; 4 Tilemap |
| `Scenes/Scene1/Global Volume Profile.asset` | — | — | URP volume profili |
| `_Recovery/0.unity … 0 (5).unity` | 9,6 MB | hayır | Unity otomatik kurtarma sahneleri (çöp) |
| `Sound Effects/Settings/Scenes/URP2DSceneTemplate.unity` | 10 KB | hayır | UNREF şablon |

### 2.4 Script'ler (kendi kodu)

| Klasör | Dosyalar | Not |
|---|---|---|
| `Scripts/Player` | PlayerController (135), ActiveWeapon (69), Sword (132), DamageSource (29), SlashAnim (9), CursorController (29), DistanceBasedAudio (42) | Singleton + animation-event bağımlı |
| `Scripts/Player` (üretilmiş) | `Player Controls.cs` (2207, kullanılan), `InputSystem_Actions.cs`, `Player Controllers.cs`, `Player Controlls.cs` (3 × 1838, **ölü kopya**) | |
| `Scripts/Enemies` | EnemyHealth (123), EnemyBase (196), SlimeAI (40), MushroomAI (72), EnemyPathFinding (107), **EnemyAI (299, ölü)** | EnemyAI, EnemyBase ile çift implementasyon |
| `Scripts/Misc` | Knockback (48), Flash (27), TransparentDetection (90) | |
| `Scripts/Management` | Singleton (29), **BaseSingleton (6, boş)**, SceneManagement (15), AreaExit (43), AreaEntrance (24), CameraController (53), UIFade (56) | |
| `Scripts/UI` | ActiveInventory, InventorySlot, WeaponInfo (SO), IWeapon, Bow (stub), Staff (stub), PauseMenuController (151), MultiPanelManager, HoverMenuManager, ButtonSound, IgnoreListenerPause, FPSDisplay | Bow/Staff/IWeapon/WeaponInfo yanlış klasörde |
| `Scripts/Object` | Destructible (83), TabelaEtkilesim (69) | |
| `Scripts/MiniMap`, `Scripts/UnityIcon`, `Scripts/MouseFollow.cs` | MinimapController (143), HierarchyIcon (10), MouseFollow (25) | |
| `Editor/` | SceneSwitcher (132), HierarchyEnhancer (215) | Editor-only |
| 3. parti editor | M Studio Colourful Hierarchy, FolderColor | Editor-only |

### 2.5 Prefab'lar (35 = 32 proje + 3 TMP örnek)

| Grup | Prefab'lar | Not |
|---|---|---|
| Düşman | BlueSlime, MushromMonster (typo) | Rigidbody2D, CapsuleCol, Animator, world-space Canvas can barı, Flash, Knockback |
| Dünya | Barrel, Vase, Bush, spr_tree1/2/3, LongTree, Wood, MushroomWood, Sign, Camp Fire, Candle in Game, E ping, Knife Decor | TransparentDetection / Destructible / Light2D içerenler var |
| Geçiş | AreaExit | AreaExit + AreaEntrance |
| Silah | Weapon/Sword, Bow, Staff; `Objects and buildings/Bow` (pickup, scriptsiz) | |
| Efekt | Slash Prefeb | |
| UI | `UI/Button` + (1)…(7) (**8 aynı kopya**), `UI/Candle_Anim` | |
| Editör | `TileMap/Tiles/New Tile Palette` | |
| TMP örnek | Text Popup, TextMeshPro - Prefab 1/2 | Silinecek |
| **Yok** | Player, kamera, HUD, minimap, manager, ParticleSystem prefab'ı | Hepsi sahne içinde gömülü |

Missing script: **0**. Pembe/kırık materyal: **0**. Klasör adı typo: `Prefebs`.

### 2.6 Animator'lar (13 controller, 22 clip)

| Controller | Durumlar | Parametreler |
|---|---|---|
| Player | Idle, Running | moveX, moveY |
| BlueSlime | Idle, Attack, Death | Attack, Death |
| MushromMosnter (typo) | Idle, Run, Death, Explode | isMoving, Attack, Death, isExploding |
| Sword / Slash | Entry, Swing Down, Swing Up / Entry_Slash | Attack |
| Bow, Staff | Bow0, Staff0 (boş clip) | — |
| Barrel, Vase | Idle + Break | Break |
| Candle, GameCandle, CampFire, E ping | döngüsel dekor | — |

Eksikler: oyuncu attack/hit/death/dash clip'i, slime hurt, mushroom attack, 4/8 yön animasyonu. Sword Swing clip'leri yalnız transform animasyonu. Mushroom_Death ve Mushroom_Explode clip'leri `BlueSlime/` klasöründe (yanlış yer).

### 2.7 Tilemap ve tile asset'leri

| Öğe | Durum |
|---|---|
| Palette | 1 adet (`TileMap/Tiles/New Tile Palette.prefab`) |
| RuleTile (6) | Grass (16 kural), Water (13, animasyonlu çıktı), ForeGround (13), Carpet (13), Random Plant (1), Rock in Water (1) |
| AnimatedTile | Yok (animasyon su RuleTile çıktısından) |
| Düz Tile asset | mystic_woods: plains 66, decor_16x16 20, water1 13, water_decorations 12, water_lillies 6, carpet 44, wooden 1; `TileMap/Tiles`: plains 68 (**kopya**), "ben yaptim v2" 4, grass 1 |
| Kapsam | Çim, su, uçurum/tepe var. Duvar/çit RuleTile'a çevrilmemiş; ağaç tile değil. 47-blob için 47 kural gerekir → **iç köşe/diyagonal kapsam eksik** |
| Sahne başına | 4 Tilemap (Top, Grass, Trace, ForeGround) |

### 2.8 Sprite import ayarları (190 texture)

| Grup | PPU | Filter | Sıkıştırma | Adet | Örnek |
|---|---|---|---|---|---|
| A, B | 16 | Point | None | 86 | Staff, Blue Slime, Player sheet'leri, plains.png, UI/Heart Full |
| C, D | **100** | **Bilinear** | **Normal** | 65 | Chest, Bridge, Fences, Rocks, mystic_woods karakter/walls, Bush1/tree/Gem/Arrow |
| F | **100** | Point | None | 4 | Camp fire sprite'ları (PPU yanlış) |
| G | 16 | **Bilinear** | None | 3 | UI/C300-1..3 (UNREF) |
| H | 100 | Point | Normal | 2 | `UI/omg.png`, `Pause Menu UI.png` |
| I | 100 | Bilinear | None | 1 | `Cursor.png` (uyarı kaynağı) |
| J | **32** | Point | None | 1 | `Torche.png` |
| K | 16 | Point | Normal | 1 | `knfie v3.png` |
| E | 100 | Bilinear | Normal | 14 | FolderColor ikonları (önemsiz) |

Baskın değer PPU 16 (90 sprite). Aynı Blue Slime sheet'inde idle/walk/attack/death PPU 16 / Point iken hurt + shadowless PPU 100 / Bilinear: **tutarsız**. `GİF.gif` (16 MB) Unity tarafından 213 alt-sprite olarak içe alınmış.

### 2.9 Fizik ve layer'lar

| Ayar | Mevcut | Hedef |
|---|---|---|
| Physics2D gravity | (0, -9,81) | **(0, 0)** |
| Fixed timestep | 0,02 | 0,02 (kalır) |
| Transparency sort axis | (0, 0, 1) | **(0, 1, 0)** (Y-sort) |
| Sorting layer | yalnız "Default" | Background, Ground, GroundDetail, Shadows, Entities, Projectiles, VFX, Overhead, UI |
| Layer | 3 Camera, 4 Water, 6 Weapon, 7 Player, 8 Tiles, 9 Foreground | Player, Enemy, PlayerHurtbox, EnemyHurtbox, PlayerHitbox, EnemyHitbox, Projectile, Walls, Interactable, Pickup + collision matrix |
| Tag | Yalnız built-in (Player, MainCamera …) | Yeterli (layer'a ağırlık verilecek) |
| Kalite seviyesi | "Very Low" | PC profili |
| Pixel Perfect Camera | Yok | PPU 16 |

### 2.10 Ses (21 dosya, ~68 MB)

| Grup | Dosyalar | Durum |
|---|---|---|
| Müzik | Title Theme.mp3 (5,2 MB), Definitely Our Town.mp3 (10,1 MB), Goblins_Dance_(Battle).wav (13,6 MB) | Kullanılıyor; **lisans belirsiz**; wav sıkıştırılmamış |
| Müzik (UNREF) | Lost Shrine.mp3 (11,4 MB), Goblins_Den_(Regular).wav (14,9 MB) | Sahnelerde kullanılmıyor |
| Ambiyans | mixkit sea waves (6,6 MB), gentle-ocean (2,2 MB), fire-sound (1,4 MB); ocean-waves-112906 (UNREF) | |
| Oyuncu SFX | swipe, sword-sound-V2 (kullanılıyor); dash sound, player dash v2, Sword Swing Sound (UNREF) | |
| Düşman/dünya SFX | break barrel, dead sound, enemydamage, Explosion17; Explosion2 (UNREF) | |
| UI | Click Button, Hover Button | |

Hepsi `DecompressOnLoad`, `forceToMono` kapalı.

### 2.11 Font

| Font | Piksel | Türkçe (ç ğ ı İ ö ş ü) | Durum |
|---|---|---|---|
| BoldPixels 1.1 (TTF + TMP asset) | evet | **TMP asset'te yok** (95 glif, yalnız ASCII). TTF kapsamı bilinmiyor | Sahnelerde ve Sign'da kullanılıyor |
| Gixel (+ SDF asset) | evet | TMP'de yok | UNREF |
| LiberationSans (TMP varsayılan) | hayır | ç ö ü ı var; **ğ ş İ yok** | Varsayılan |

### 2.12 Klasör haritası (kısa)

| Klasör | Boyut | Bayrak |
|---|---|---|
| `Sound Effects/` | 68,7 MB | Müzik + SFX + URP ayarları karışık |
| `_Recovery/` | 9,6 MB | Çöp |
| `TextMesh Pro/` | 9,4 MB | Examples & Extras 5,6 MB gereksiz |
| `Scenes/` | 4,3 MB | |
| `FolderColor/`, `M Studio/` | 2,4 / 0,7 MB | 3. parti editor |
| `GİF.gif` (kökte) | 16,1 MB | UNREF |
| `Prefebs/`, `Objects and buildings/`, `TileMap/`, `Enemies/Enemie1` | küçük | Typo / dağınık / kopya |
| Kökte dağınık dosya | — | `New Material.mat`, `texture.png`, `Arrow.png`, `Magic Laser.png`, `Gem.png`, `Bush1.png`, `tree*.png`, `Tile Top.png`, `Leaf_Particle.png`, `Particle Sprite*.png` (çoğu UNREF) |

---

## 3. Sürüm yükseltme sorunları ve durumları

| # | Sorun | Durum | Not |
|---|---|---|---|
| 1 | Cinemachine 3.1.5 → Unity 6.5'te `CS0619` (`GetInstanceID` obsolete) | **Düzeltildi** | Cinemachine 3.1.8'e yükseltildi |
| 2 | `HierarchyEnhancer.cs`, `StyleHierarchy.cs`: `InstanceID` API | **Düzeltildi** | `EntityId` API'ye taşındı (`hierarchyWindowItemByEntityIdOnGUI`, `EntityIdToObject`) |
| 3 | Derleme hataları | **Düzeltildi** | 0 error |
| 4 | Obsolete API (`FindObjectOfType`, `rb.velocity`, `Input.GetKey`) | **Temiz** | grep sonucu 0; `rb.linearVelocity` doğru API |
| 5 | Missing script (prefab) | **Temiz** | 0 |
| 6 | Pembe/kırık materyal | **Temiz** | 0 |
| 7 | Konsol uyarısı "Invalid texture used for cursor" | **Düzeltildi** | `Cursor.png` → texture type Cursor, RGBA32, readable, no mipmap |
| 8 | `WhiteFlash.mat`, `PixelTrailMaterial.mat` "GUI/Text Shader" / Sprites-Default kullanıyor | **Açık** | Hack; düzgün flash shader ile değiştirilecek |
| 9 | URP pipeline asset'leri yanlış klasörde (`Sound Effects/Settings`) | **Açık** | `_Project/Settings`'e AssetDatabase ile taşınacak (GUID korunur) |
| 10 | Physics2D gravity, sort axis, sorting layer, layer matrisi top-down'a uygun değil | **Açık** | Faz 1 proje ayarları |
| 11 | Kalite seviyesi "Very Low" | **Açık** | PC profili Faz 1 |
| 12 | Kullanılmayan paketler (Visual Scripting, Collab Proxy, Multiplayer Center) | **Açık** | Faz 1'de kaldırılacak |
| 13 | `Player Controls.cs` modified; 3 ölü üretilmiş input sınıfı | **Açık** | Yeni InputActions asset'i ile değişecek, ölüler silinecek |
| 14 | Windows-1254 kodlu eski dosyalar | **Açık** | Eski kod `_Legacy`'ye gidecek; yeni kod UTF-8 |
| 15 | 2D Tilemap Extras uyumu (RuleTile) | **Çalışıyor** | İç köşe kapsamı eksik (içerik sorunu, uyum sorunu değil) |
| 16 | Unity 6.5 API (EntityId) | **Düzeltildi** | Yalnız editor script'lerinde gerekti |

---

## 4. Sistem kalite tablosu

| Sistem | İyi | Kötü | Eksik |
|---|---|---|---|
| **Oyuncu hareketi** | `MovePosition` + Rigidbody doğru kullanım; mouse'a göre flip hissi güzel | Dash `moveSpeed *= dashSpeed` / `/=` (`PlayerController.cs:113,131`): dash sırasında disable/ölüm olursa hız kalıcı bozulur; dash yönü input'tan bağımsız; her frame animator string (68-69); `Camera.main` FixedUpdate'te (91-94); input instance yerel | I-frame, yönlü dash, 4/8 yön animasyon, gamepad aim |
| **Kılıç savaşı** | Slash VFX yön çevirme fikri; CD coroutine | `Instantiate(slashAnimPrefab)` her vuruşta (`Sword.cs:65`); `GameObject.Find("SlashSpawnPoint")` (45); `GetComponent<SpriteRenderer>()` event'te (96,106); `Camera.main` Update'te (118); cooldown ayrı `swordAttackCD` alanında (15), SO değeri okunmuyor; hitbox `SetActive` + animation event (kırılgan); **açı `Atan2(mousePos.y, mousePos.x)` ekran köşesine göre, oyuncuya göre değil** (`Sword.cs:120`, `Staff.cs:58`); `(CurrentActiveWeapon as IWeapon).Attack()` null'da NRE (`ActiveWeapon.cs:66`) | Combo, input buffer, lunge, hit-stop, hitbox/hurtbox |
| **Silahlar** | `WeaponInfo` SO deseni (veri SO'da) | Staff kendi `PlayerControls`'ünü oluşturup Attack'e abone oluyor, çift tetiklenme riski (`Staff.cs:31`), OnDisable'da abonelik kaldırılmıyor | Bow (`Bow.cs:9`) ve Staff (`Staff.cs:43`) yalnız `Debug.Log`; mermi, ok, mana, şarj, projectile prefab'ı yok |
| **Düşman AI** | `EnemyBase` taban sınıf fikri (patrol/chase/attack DRY); `lockStateOnAttack`; patrol = başlangıç etrafı rastgele daire; duvar Raycast | Çift implementasyon (EnemyAI 299 satır ölü); iki `OverlapCircle`/frame/düşman (`EnemyBase.cs:98-99`), throttle yok; `PlayerController.Instance` Start'ta (55); **`foreach (param in animator.parameters)` her FixedUpdate'te** → GC alloc (`EnemyPathFinding.cs:49`); duvarda takılma (`MoveTo(zero)`, 123-125); FSM enum'a gömülü, animation event'e (`FinishAttack`) bağımlı: event düşerse AI kilitlenir; `scale.x` flip yerine flipX tercih edilmeli | Gerçek pathfinding/steering, düşman çeşitliliği (yalnız 2 tür), telegraph, saldırı tokeni |
| **Can / hasar** | `EnemyHealth` kısa ve çalışıyor | `GetComponent<EnemyHealth>()` iki kez (`DamageSource.cs:13,15`); olum akışı `Flash.FlashRoutine` içinde `DetectDeath` (`Flash.cs:26`), Flash yoksa NRE (`EnemyHealth.cs:74`); hasar `int`, kaynak/yön/tür yok; knockback gücü 15f sabit (`EnemyHealth.cs:71`); `Destroy` ile ölüm, pooling yok (122); `spriteRenderer.material` instance üretir (`Flash.cs:18`) | **Oyuncu canı, hasar alma, ölüm, i-frame, `IDamageable`, `DamageInfo`**; düşman oyuncuya hasar vermiyor (`MushroomAI.cs:34`, `EnemyAI.cs:240` yalnız log) |
| **Knockback** | Kısa, çalışıyor; `linearVelocity` doğru API (`Knockback.cs:44`) | Süre sonunda `velocity=0` sert kesme; üst üste vuruşta `KnockRoutine` bayrağı erken kapanır; yön `Transform` tabanlı | Oyuncu/dash için uygulanmamış; stagger state; `DamageInfo` ile veri sürme |
| **Pickup** | — | — | **Hiç yok** (coin/kalp/XP/loot/magnet) |
| **UI / HUD** | Minimap `InverseLerp` + `LateUpdate` hafif ve yeterli; `PauseMenu` Update'siz | `ActiveInventory` her slot değişiminde `Destroy`+`Instantiate` (`:52,64`), `GetChild(0)` hiyerarşi bağımlılığı (39,42); **`PauseMenuController` lambda `+=`/`-=` asla çıkarılmaz** (`:58,64`, farklı lambda, abonelik sızar); FPSDisplay `Time.frameCount / Time.time` ortalama (`Fps Counter.cs:14`) + her frame string alloc; Hover/MultiPanel Inspector bağlantılı ve kırılgan | **Kalp/can/stamina/dash UI, boon kartları, ana menü, ayarlar, hub UI**; Türkçe font desteği |
| **Sahne akışı** | `UIFade` yeniden kullanılabilir ve çalışıyor | String sahne adı + senkron `LoadScene` (`AreaExit.cs:42`); geçiş durumu string (`SceneManagement.cs:15`); Player+Camera+UI `DontDestroyOnLoad`; `Singleton.cs:14` koşulu anlamsız (Destroy sonrası yine `DontDestroyOnLoad`); `AreaEntrance.Start` ışınlama yarışı (`:15`) ve `CameraController` 0,1 sn gecikmeli `FindFirstObjectByType` (`:22-26`) = zamanlama hack'i | Run/oda/seed yapısı, GameStateMachine, async additive yükleme, Boot/MainMenu/Hub sahneleri |
| **Kamera / shake** | Cinemachine 3 + Impulse doğru seçim; `BlueSlime Raw Signal` asset'i | `GenerateImpulse()` her vuruşta `GetComponent` (`DamageSource.cs:20`); kamera bulma hack'i; yalnız düşmana vurunca shake (Destructible'da yok) | Hit-stop, trauma tabanlı shake katmanları, zoom/punch, boss kamerası |
| **Manager / singleton** | `Singleton<T>` generic fikri basit | `PlayerController.Instance` ~12 yerde sert bağlantı (Sword, Staff, EnemyBase, EnemyAI, `EnemyHealth:71`, AreaEntrance, `DistanceBasedAudio:21`, `Minimap:46`); `BaseSingleton` boş sınıf; test edilemez | EventBus, ServiceLocator, yaşam döngüsü |
| **Dünya objeleri** | Destructible / Tabela / TransparentDetection fikirleri iyi | `Destructible` `GetComponent` ile `DamageSource` arıyor (`:48`); `CompareTag("Player")` (`TabelaEtkilesim.cs:45,61`, built-in, kabul); `TransparentDetection` `GetComponent<PlayerController>()` trigger'da (`:31,50`) + 2 kopya coroutine (SpriteRenderer/Tilemap) | Etkileşim sistemi (`Interactable`), loot drop, sandık, kapı/oda kilidi |
| **Editör araçları** | `HierarchyEnhancer`, `SceneSwitcher`, M Studio, FolderColor çalışıyor ve Unity 6.5 uyumlu (`EntityId`) | `HierarchyIcon` runtime sınıfı build'e giriyor | `SceneSwitcher`'ın `_Project/Scenes`'e yönlendirilmesi |
| **Input** | Yeni Input System, `.inputactions` asset'i; Combat/Inventory eşlemesi (LMB atak, Space dash, 1-5 slot, UI.Cancel pause) | Elle `new PlayerControls()` 5 yerde (`PlayerController.cs:36`, `ActiveWeapon.cs:17`, `Staff.cs:15`, `ActiveInventory.cs:13`, `PauseMenuController.cs:32`); doğrudan `Mouse.current.position` (`PlayerController.cs:93`, `Sword.cs:117`, `Staff.cs:53`, `MouseFollow.cs:18`); Player map şablon kalıntısı (Jump/Crouch/Sprint/Look kullanılmıyor); Interact'ta "Key 2" bağlı; 3 ölü üretilmiş kopya | Gamepad (Combat/Inventory'de yok), aim, rebinding, control scheme grupları |
| **Tilemap / çevre** | 6 RuleTile, animasyonlu su, ForeGround/uçurum kenarı, çok sayıda hazır tile; 4 katmanlı Tilemap düzeni | `plains_*` 68 kopya asset; Palette tek; ağaçlar tile değil, prefab+sprite | RuleTile iç köşe/diyagonal; duvar/çit RuleTile'ı; biyom varyantları; oda şablonları; Y-sort sorting layer'ları |
| **Art / import** | Baskın PPU 16 / Point düzeni; 16×16 grid tutarlılığı | ~72 sprite PPU 100 + Bilinear + sıkıştırmalı (bulanık, 6,25× küçük); aynı slime sheet'inde karışık ayar; camp fire PPU 100; `Torche` PPU 32; kök dizinde dağınık dosya; typo'lu klasörler | Tek import preset + AssetPostprocessor; 8 yön oyuncu; düşman hurt/attack animasyonları |
| **Ses** | Mevcut SFX seti çalışır durumda; `DistanceBasedAudio` fikri | `DistanceBasedAudio` Update'te `PlayerController.Instance` kullanıyor; wav müzikler sıkıştırılmamış; lisansı belirsiz 3 müzik; UNREF dosyalar | Ses servisi/manifest, mixer grupları, dinamik müzik, ElevenLabs çıktıları |
| **VFX** | Slash sprite animasyonu, Mushroom patlama sprite'ı, trail | `WhiteFlash.mat` "GUI/Text Shader" hack'i; `PixelTrailMaterial` Sprites/Default | ParticleSystem prefab'ı **0**; özel shader yok; hit spark, dust, ölüm efekti |
| **Fontlar** | BoldPixels piksel temasına uygun | TMP asset yalnız ASCII (95 glif); LiberationSans'ta ğ ş İ yok | Türkçe glif kapsamı |
| **Genel okunabilirlik** | — | Karışık TR/EN yorumlar, "DEĞİŞİKLİK 1/2/3" yorumları, AI yapıştırma izleri; namespace yok; adlandırma (`Prefebs`, `Controlls`, `myAanimator`); Windows-1254 kodlu dosyalar | Test, `.asmdef`, kod standardı |

### Performans kırmızı bayrakları

| Yer | Sorun |
|---|---|
| `EnemyPathFinding.cs:49` | `animator.parameters` her FixedUpdate'te → GC alloc |
| `Sword.cs:65`, `ActiveInventory.cs:52,64`, `EnemyHealth.cs:122`, `Destructible.cs:82` | Pool'suz `Instantiate`/`Destroy` |
| `DamageSource.cs:13-20` | Vuruş başına 3× `GetComponent` |
| `Sword.cs:118`, `PlayerController.cs:91` | `Camera.main` her frame |
| `Fps Counter.cs` | Her frame string alloc |

---

## 5. Kararlar

Genel ilke: oyun kodu sıfırdan yazılır; eski kod `Assets/_Legacy/`'ye taşınır (yalnız referans, runtime kullanımı yok), karşılığı geldiğinde silinir. Faydalı değerler SO config'lere taşınır.

### 5.1 Kod

| Parça | Karar | Gerekçe |
|---|---|---|
| Oyuncu hareketi (`PlayerController`) | **Rewrite** | Dash state bozuk, i-frame/yönlü dash yok; `PlayerMotor` + state machine. Hızlar korunur (moveSpeed 4, dash x4 = 16 u/s, 0,20 sn, CD 0,25 sn) |
| Kılıç / `ActiveWeapon` / `Sword` | **Rewrite** | Anim-event hitbox kırılgan, açı hatalı, `Instantiate`/`Find`. Hitbox/Hurtbox + `AttackDefinition` SO (CD 0,5, hasar 1) |
| Silahlar (Bow, Staff, `IWeapon`, `WeaponInfo`) | **Rewrite** (SO fikri Keep) | Stub; `WeaponDefinition` SO + projectile pool. SO cooldown'ları (Sword 0,5 / Staff 0,6 / Bow 1,2) taşınır |
| Düşman AI (`EnemyBase`, Slime, Mushroom, `EnemyPathFinding`) | **Rewrite** | GC alloc, pathfinding yok, FSM anim-event'e bağlı. `EnemyDefinition` SO. Slime: HP 3, patrol 3, chase 5, algılama 12, menzil 5, CD 1,5, lunge 5. Mushroom: HP 1, algılama 10, menzil 0,9, CD 2, patlama yarıçapı 3 |
| `EnemyAI.cs` | **Discard** | Ölü kod |
| Can / hasar (`EnemyHealth`, `DamageSource`, `Flash`) | **Rewrite** | `IDamageable`, `DamageInfo`, `HealthComponent` sıfırdan; oyuncu hasarı hiç yok |
| Knockback | **Refactor** | `KnockbackReceiver`, `DamageInfo` ile sürülür; değerler korunur (impulse 15 × mass, 0,2 sn) |
| Pickup | **Rewrite (yeni)** | Hiç yok; Pickup SO + pool + magnet |
| HUD / UI (`ActiveInventory`, `PauseMenu`, `FPSDisplay`, `Hover*`) | **Rewrite** | Kalp/HUD yok; lambda abonelik sızıntısı. `UIFade` fikri ve fade değerleri (hız 1, bekleme 1 sn) taşınır |
| Sahne akışı (`AreaExit`, `AreaEntrance`, `SceneManagement`, `CameraController`) | **Rewrite** | String `LoadScene` + elle ışınlama yerine `RoomData` SO + `GameStateMachine` + async additive yükleme |
| Singleton'lar (`Singleton<T>`, `BaseSingleton`) | **Rewrite** / **Discard** | EventBus + ServiceLocator; `BaseSingleton` boş |
| Dünya objeleri (`Destructible`, `TabelaEtkilesim`, `TransparentDetection`) | **Rewrite** | `IDamageable` / `Interactable`; tek fade coroutine (saydamlık 0,8, süre 0,4 değerleri korunur) |
| Input | **Refactor** | Tek yeni InputActions asset (Gameplay/UI map, gamepad, rebinding) + `InputService`; 3 ölü sınıf silinir |
| Minimap | **Refactor / sonra** | InverseLerp fikri Keep; oda tabanlı kat haritasına dönüşecek |
| Cinemachine 3 + Impulse | **Keep** | `BlueSlime Raw Signal` → `_Project/Data/Feel`; `CombatFeedbackService` ile tetiklenir |
| Editör araçları (`HierarchyEnhancer`, `SceneSwitcher`, M Studio, FolderColor) | **Keep** (editor-only) | Sorunsuz, 6.5 uyumlu; `SceneSwitcher` yeni sahne klasörüne yönlendirilir |
| `DistanceBasedAudio`, `MouseFollow`, `CursorController` | **Rewrite / Discard** | Küçük ve ucuz; yeni ses/imleç servisinde yeniden |
| `HierarchyIcon` | **Refactor** | Editor-only'ye taşınmalı |

### 5.2 Sahneler ve ayarlar

| Parça | Karar | Gerekçe |
|---|---|---|
| `Scene1`, `Scene2` | **Discard** (→ `_Legacy`) | Sahibi sahnelerin brief'e göre sıfırdan kurulmasını istedi; Scene1 3,1 MB ve ağır |
| Yeni sahneler | **Yeni** | `Boot`, `MainMenu`, `Hub`, `Run` (+ test odaları) → `_Project/Scenes` |
| URP 2D Renderer + volume profilleri | **Keep** (taşı) | `_Project/Settings`'e AssetDatabase ile (GUID korunur) |
| `URP2DSceneTemplate.unity` | **Discard** | UNREF |
| Physics2D gravity | **Değiştir** | (0,0) |
| Sorting layer | **Değiştir** | Background, Ground, GroundDetail, Shadows, Entities, Projectiles, VFX, Overhead, UI |
| Transparency sort axis | **Değiştir** | Renderer2D'de (0,1,0) |
| Layer'lar | **Ekle** | Player, Enemy, PlayerHurtbox, EnemyHurtbox, PlayerHitbox, EnemyHitbox, Projectile, Walls, Interactable, Pickup + collision matrix |
| Kalite seviyesi | **Değiştir** | PC profili |
| Pixel Perfect Camera | **Ekle** | PPU 16 |
| Texture import | **Yeni** | Tek kural: PPU 16 / Point / Compression None / mipmap kapalı, `AssetPostprocessor` ile zorlanır |
| Kullanılmayan paketler | **Discard** | Visual Scripting, Collab Proxy, Multiplayer Center |

### 5.3 Art, ses, font

| Varlık | Karar | Gerekçe |
|---|---|---|
| Eski oyuncu, slash, silah sprite'ları | **Placeholder → PixelLab** | Hero üretildi (40×40 canvas, 8 yön, ~36 px ≈ 2,25 tile, PPU 16), kaynaklar `ArtSource/PixelLab/hero/` |
| Blue Slime, Mushroom (sprite + prefab iskeleti) | **Keep (placeholder)** | Sonra PixelLab ile yeniden çizilir; can barı / flash / knockback fikri taşınır |
| Grape (`Enemie1`), Ghost | **Discard** | Prefab yok, UNREF |
| mystic_woods tilesets + 6 RuleTile + objects + particles | **Keep** | Orman biyomu "Çürükorman"; RuleTile'lar tamamlanacak (iç köşe) |
| mystic_woods characters | **Discard** (ops. referans) | UNREF |
| Props (barrel, vase, chest, bridge, fences, rocks, vegetation, camp fire) | **Keep** | PPU 16 / Point / sıkıştırmasız ile yeniden import |
| `TileMap/Tiles` plains kopyaları (68), "ben yaptim v2" | **Discard** | mystic_woods ana kaynak; Palette yeniden üretilir |
| 7 kopya UI butonu | **Discard** | 1 prefab + Variant |
| UI sprite'ları (HUD kalp, stamina vb.) | **Keep** | `_Project/Art/UI`; C300-*, omg, Gixel incelenip silinir |
| Animasyonlar: Candle, CampFire, Barrel, Vase, E ping | **Keep** | Player/Sword/Bow/Staff controller'ları **Discard** |
| SFX (swipe, sword, break barrel, dead, enemydamage, Explosion17, UI click/hover) | **Keep (placeholder)** | UNREF'ler silinir (dash sound, Explosion2, Sword Swing Sound) |
| Müzik: Title Theme, Definitely Our Town, Goblins_Dance | **Geçici** | Lisans belirsiz; ElevenLabs çıktısı ile değişecek |
| Müzik: Lost Shrine, Goblins_Den (UNREF, 26 MB) | **Discard** | |
| Ambiyans (water mixkit, gentle-ocean, fire-sound) | **Keep** | `ocean-waves-112906` silinir |
| `WhiteFlash.mat`, `PixelTrailMaterial.mat` | **Rewrite** | Düzgün flash shader; `Arrow.mat`, `New Material.mat` silinir |
| BoldPixels TMP asset | **Refactor** | Faz 1: TTF glif kapsamı kontrol; yoksa Türkçe destekli piksel font ekle |
| `Map/` minimap sprite'ları | **Keep** | `_Project/Art/UI` |

### 5.4 Discard listesi (Faz 1, `_Legacy`'ye taşıdıktan veya silmeden sonra)

| Öğe | Boyut / adet |
|---|---|
| `_Recovery/` | 9,6 MB, 6 sahne |
| `GİF.gif` | 16,1 MB |
| TextMesh Pro Examples & Extras | 5,6 MB, 30 demo sahne |
| Grape + Ghost düşmanları | UNREF |
| 3 ölü input sınıfı (`InputSystem_Actions`, `Player Controllers`, `Player Controlls`) | 3 × 1838 satır |
| `EnemyAI.cs`, `BaseSingleton.cs` | ölü kod |
| Kopya `TileMap/Tiles` plains | 68 asset |
| 7 kopya UI buton prefab'ı | |
| Kökte referanssız dosyalar | `New Material.mat`, `texture.png`, `Bush1/tree/tree1/Tile Top.png` vb. |
| UNREF müzikler | ~26 MB |
| Visual Scripting / Collab / Multiplayer Center paketleri | |

---

## 6. Riskler

| # | Risk | Etki | Önlem |
|---|---|---|---|
| 1 | **Font Türkçe glifleri**: BoldPixels TMP asset yalnız ASCII; TTF kapsamı bilinmiyor | Ekranda kutu glif; tüm TR UI/diyalog bozuk | Faz 1 başında TTF glif kontrolü; yoksa Türkçe destekli piksel font + Dynamic atlas; fallback tablosu |
| 2 | **PixelLab günlük bütçe**: günde 20 üretim + aynı anda 1 iş | Art üretimi yavaş; 8 yön animasyonları hızla bütçe tüketir | `ASSET_REQUESTS.md` ile önceliklendirme; iş kuyruğu; placeholder'larla ilerleme |
| 3 | **Müzik lisansı**: Title Theme, Definitely Our Town, Goblins_Dance belirsiz | Yayın/paylaşım hukuki risk | Yalnız geçici; ElevenLabs çıktısıyla değiştir; repoda lisanssız dağıtma |
| 4 | **Büyük Scene1** (3,1 MB, yüzlerce instance) | Merge/okuma zor, MCP üzerinden ağır | `_Legacy`'ye taşı, referans amaçlı; yeni sahneler küçük ve modüler |
| 5 | **Windows-1254 kodlu eski dosyalar** | UTF-8 okunca TR yorumlar bozuk; araç/IDE uyumsuzluğu | Eski kodu yeniden kullanma, `_Legacy`'de sadece referans; yeni kod UTF-8 |
| 6 | **AssetDatabase taşımaları GUID'i korumalı olmalı** | Dosya sistemi ile taşıma referansları (URP, RuleTile, prefab) kırar | Yalnız `AssetDatabase.MoveAsset` / editör içinden; `.meta` birlikte; taşıma sonrası missing-reference taraması |
| 7 | Eski sahne/prefab'lar `_Legacy` + silmede kırık referans | Yeni içerik eski GUID'e bağlı kalabilir | Yeni içerik `_Project`'te sıfırdan; silmeden önce referans taraması |
| 8 | `.gitignore` kapsamı (`_Recovery`, `*.gif`) ve büyük ikili dosyalar | Repo şişmesi | `.gitignore` güncelle; gerekirse Git LFS |
| 9 | Piksel tutarlılığı: PPU 100 grubu + hero ölçeği (~2,25 tile) | Karışık ölçek, bulanıklık | Tek import preset + Postprocessor; Pixel Perfect Camera |
| 10 | Unity 6.5 yeni API'ler (EntityId vb.) | Üçüncü parti editor eklentilerinde yeni uyumsuzluk | Editör eklentilerini izole tut; derlemeyi her adımda doğrula |

---

## 7. Faz 0 kabul kriteri durumu

| Kriter | Durum | Not |
|---|---|---|
| Proje 0 error ile derlenir | **Evet** | Cinemachine 3.1.8 + EntityId port'u sonrası |
| Mevcut oyun Play Mode'da açılır | **Evet** | Unity MCP ile Play Mode'a girildi, Scene1 render edildi, konsol 0 error / 0 warning |
| `AUDIT.md` eksiksiz | **Evet** | Bu doküman (envanter, sorunlar, kalite tablosu, kararlar, riskler) |
| Diğer Faz 0 çıktıları (PROJECT_OVERVIEW, ARCHITECTURE, CONVENTIONS, GDD, ASSET_REQUESTS, MANUAL_STEPS) | Ayrı belgeler | Bu dosyanın kapsamı dışında |

### Faz 1'e devredilen işler (özet)

| Alan | İş |
|---|---|
| Klasör | `_Project/` iskeleti, `_Legacy/` taşıma (GUID'i koruyarak), temizlik |
| Ayarlar | Gravity 0, sorting layer'lar, sort axis (0,1,0), layer'lar + matris, kalite seviyesi, Pixel Perfect Camera |
| Import | Tek texture kuralı (`AssetPostprocessor`), PPU 100 grubu yeniden import |
| Kod | Yeni namespace `EmberWick.Roguelite.*`, `.asmdef`, InputService, EventBus/ServiceLocator, SO config'ler |
| Font | TTF glif kontrolü, gerekirse Türkçe destekli piksel font |
| Paket | Kullanılmayan 3 paketin kaldırılması |
