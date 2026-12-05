# ARCHITECTURE — EmberWick Roguelite

> Hedef mimari (brief §3). Şef tarafından sahiplenilir; alt ajanlar bu dokümana uyar, değiştirmez.
> Durum: **Faz 0 taslağı**. Her faz sonunda "Uygulandı" sütunu güncellenir.

## 1. Katmanlar ve assembly'ler

```mermaid
flowchart TD
  Tests[EmberWick.Tests.EditMode / PlayMode] --> Gameplay
  Tests --> Core
  Editor[EmberWick.Editor] --> Gameplay
  Editor --> Audio
  UI[EmberWick.UI] --> Core
  Gameplay[EmberWick.Gameplay] --> Core
  Audio[EmberWick.Audio] --> Core
  Core[EmberWick.Core]
```

| Assembly | Klasör (`Assets/_Project/Scripts/`) | İçerik | Referans verebilir |
|---|---|---|---|
| `EmberWick.Core` | `Core/` | EventBus, ServiceLocator, GameStateMachine, Pool, RunRandom, Tween, Timers, Stat sistemi, `IDamageable`/`DamageInfo`, servis arayüzleri (`IAudioService`, `ISaveService`…), Config SO tabanları, Localization | Unity paketleri (Input System, Cinemachine) |
| `EmberWick.Gameplay` | `Gameplay/` | Player, Combat, Weapons, Enemies, Bosses, Rooms, Run, Boons, Abilities, Pickups, Feel, Camera, Meta | Core |
| `EmberWick.UI` | `UI/` | HUD, menüler, boon kartları, diyalog kutusu, ayarlar, slot ekranı | Core (oyunla yalnızca event + servis arayüzü üzerinden konuşur) |
| `EmberWick.Audio` | `Audio/` | AudioService, mixer köprüsü, müzik katmanları, `SfxId`/`MusicId` enum'ları | Core |
| `EmberWick.Editor` | `Editor/` | `Tools/Setup/*`, ElevenLabs generator, oda aracı/doğrulayıcı, art pipeline (AssetPostprocessor), denge simülasyonu | hepsi (Editor-only) |
| `EmberWick.Tests.*` | `Tests/EditMode`, `Tests/PlayMode` | Unity Test Framework | hepsi |

Kural: **UI ve Audio, Gameplay'e referans veremez.** Gameplay de UI/Audio'yu bilmez; event yayınlar, servis arayüzünü çağırır.

## 2. Çekirdek desenler

| Parça | Tasarım |
|---|---|
| **EventBus** | `EventBus<T> where T : struct, IEvent` statik tipli kanal; `Subscribe(Action<T>)` / `Unsubscribe` / `Raise(in T)`. Allocation'sız (struct event, önceden ayrılmış liste, raise sırasında kopya dizi). Event tanımları: `Core/Events/GameEvents.cs`, `CombatEvents.cs`, `UIEvents.cs`, `RunEvents.cs`, `AudioEvents.cs`. Sahne değişiminde `EventBus.ClearAll()` yalnızca Boot'ta. |
| **ServiceLocator** | `Services.Register<TInterface>(impl)`, `Services.Get<T>()`. Boot sahnesindeki `Bootstrapper` kayıt eder: `IAudioService, ISaveService, IRunService, IMetaProgressionService, IPoolService, IInputService, ICameraFxService, ILocalizationService, ITimeService`. Testlerde sahte servis kaydedilir. |
| **GameStateMachine** | Plain C# hiyerarşik FSM. Durumlar: `Boot → MainMenu → SlotSelect → Hub → Run{RoomLoading, Combat, RoomCleared, Reward, BossIntro, BossFight} → Death/Victory → Hub`; `Paused` her durumun üzerine itilen (push) durum. Geçişler event ile duyurulur (`GameStateChanged`). |
| **Zaman** | `ITimeService`: timeScale sahibi tek yer. Hitstop, slow-mo, pause istekleri öncelikli yığın olarak birleşir (pause > hitstop > slow-mo). UI tween'leri unscaled. |
| **Pool** | `PoolService` prefab başına `ObjectPool<PooledObject>`; `Prewarm` oda yüklenirken. Mermi, VFX, damage number, düşman, pickup hepsi havuzdan. Gameplay'de `Instantiate/Destroy` yasak (yalnızca Boot/oda yükleme). |
| **RNG** | `RunRandom` (xorshift128+, serileştirilebilir durum). Alt akışlar: `Rooms`, `Loot`, `Boons`, `Combat` (biri diğerini kaydırmasın). `UnityEngine.Random` gameplay'de yasak. |
| **Tween** | DOTween 1.2.825 (Asset Store, `Assets/Plugins/Demigiant`; `DOTween.Modules.asmdef` eklendi, Gameplay/UI/Editor referans verir). Kural: UI ve hitstop/pause'da akması gereken tween'ler `SetUpdate(true)`. `Core/Tweening` yalnızca `Easing` yardımcıları içerir. |
| **Config** | Tüm sayılar SO: `PlayerConfig`, `FeelSettings`, `WeaponDefinition`, `EnemyDefinition`, `BoonDefinition`, `RoomDefinition`, `BiomeDefinition`, `LootTable`, `MetaUpgradeDefinition`, `AudioSettings`. Kodda magic number yok. |

## 3. Combat çekirdeği

```mermaid
flowchart LR
  Hitbox -- OnTriggerEnter2D --> Hurtbox
  Hurtbox --> IDamageable
  IDamageable --> Health
  Health -- DamageApplied event --> Feel[FeelDirector: hitstop, flash, shake, damage number, SFX]
  Health -- Died event --> Loot & Run
  Hurtbox --> KnockbackReceiver
```

| Tip | Sorumluluk |
|---|---|
| `DamageInfo` (struct) | `Amount, DamageType (Physical/Elemental/True), Element (None/Fire/Poison/Ice/Lightning), IsCrit, KnockbackForce, Direction, Source (EntityRef), Tags (Heavy, Projectile, Dot)` |
| `IDamageable` | `TeamId Team`, `bool CanBeHit`, `DamageResult ApplyDamage(in DamageInfo)` |
| `Hitbox` | Kısa ömürlü aktif pencere (silah/saldırı tanımı açar-kapar, animation event'e bağlı değil), her hedefe saldırı başına bir kez vurur (hit registry), takım filtresi |
| `Hurtbox` | Sahibin `IDamageable`'ına yönlendirir; i-frame/invulnerable durumunu sorar |
| `StatBlock` + `StatModifier` | Sıra: base → flat → percent-add (toplanır) → percent-mult (çarpılır). Deterministik sıralama: (order, sourceId). Boon/meta/aspect hepsi modifier. |
| `DamageCalculator` (plain C#) | Saldıran statları + hedef dirençleri + crit + element → `DamageInfo`. EditMode testli. |
| `StatusEffects` | Burn (DoT), Poison (stack), Chill → Freeze, Shock (zincir). Tick'ler havuzlu, allocation'sız. |

## 4. Gameplay modülleri

| Modül | Ana tipler | Not |
|---|---|---|
| Player | `PlayerBrain` (FSM: Idle/Move/Attack/Dash/Hurt/Dead), `PlayerMotor` (Rigidbody2D, `linearVelocity`), `AimProvider` (fare/sağ stick), `InputBuffer` (0.15 s) | MonoBehaviour köprü + plain C# FSM |
| Weapons | `WeaponDefinition` SO, `WeaponController`, `IWeaponBehaviour` (Sword combo, Bow charge, Staff orb), `AttackDefinition` (hitbox şekli, aktif kare zamanı, hasar çarpanı, lunge, hitstop) | Silah sprite'ı karakterden ayrı, aim'e döner |
| Enemies | `EnemyDefinition` SO, `EnemyBrain` FSM (Idle → Chase → Telegraph → Attack → Recover), `AttackTokenService`, `Separation` (komşu itme), `TelegraphView` | Düşmanlar havuzdan, `WaveDirector` spawn eder |
| Bosses | `BossDefinition`, `BossPhase` (HP eşiği, saldırı seti, arena değişimi), `BossIntroDirector` (Timeline + Cinemachine) | |
| Rooms / Run | `RoomDefinition` (prefab, tip, dalgalar, kapı soketleri), `RoomGraphGenerator` (seed'li, dallanan), `RunService` (seed, bölge/oda indeksi, ödül akışı), `DoorView` (ödül ikonu, kilit) | Odalar additive sahne değil, `Run` sahnesine prefab olarak yüklenir |
| Boons / Abilities | `BoonDefinition`, `BoonOfferGenerator` (nadirlik, sinerji/duo havuzu, reroll), `AbilityDefinition` | |
| Feel | `FeelDirector` (event dinler: hitstop, flash, impulse, damage number, vignette, slow-mo), `FeelSettings` SO | Erişilebilirlik çarpanları burada |
| Meta / Save | `SaveService` (slot JSON, atomik yazma, `.bak`, migration), `MetaProgressionService`, `SettingsService` (global `settings.json`) | |

## 5. Sahneler

| Sahne | İçerik |
|---|---|
| `Boot` | `Bootstrapper` (servis kaydı, EventBus temizliği, ayar yükleme) → MainMenu'ye geçer. Her Play Mode girişinde Editor'de Boot'tan başlatma seçeneği (`Tools/Setup/Play From Boot`). |
| `MainMenu` | Splash, ana menü, slot seçimi, ayarlar |
| `Hub` | Kamp: sunak, silah rafı, Kodeks, NPC'ler, run kapısı |
| `Run` | Kalıcı: oyuncu, kamera rig, HUD, havuzlar. Odalar prefab olarak yüklenir/boşaltılır. |
| `Test_Combat`, `Test_Room` | Faz 1–3 geliştirme sahneleri |

Sahne yükleme: `SceneLoader` async + fade/wipe; `DontDestroyOnLoad` yalnızca Bootstrapper'ın servis kökü.

## 6. Render ve görsel

| Konu | Karar |
|---|---|
| Pipeline | URP 2D Renderer (mevcut, `_Project/Settings`'e taşınır), Pixel Perfect Camera, PPU 16, referans çözünürlük 480×270 (1080p'de ×4) |
| Sıralama | Sorting layers: Background, Ground, GroundDetail, Shadows, Entities, Projectiles, VFX, Overhead, UI. Transparency sort axis (0,1,0). Karakterlerde `SortingGroup`, pivot ayakta. |
| Işık | Global Light 2D + Spot/Freeform; Shadow Caster 2D duvarlarda; biome başına `BiomeDefinition.lighting` |
| Post | Volume: Bloom, Vignette, Color Adjustments, Chromatic Aberration; hasar vignette'i `FeelDirector` sürer |
| Shader | `Sprite-Lit-Flash` (Shader Graph): flash rengi/miktarı, dissolve, outline. Eski `WhiteFlash.mat` (GUI/Text Shader) kaldırılır. |

## 7. Ses

Editor zamanında üretim (ElevenLabs) → `_Project/Audio/audio_manifest.json` → `AudioCatalog` SO (id → clip varyasyonları). Runtime yalnızca `IAudioService.Play(SfxId)`. Ayrıntı brief §9; anahtar `.env` / ortam değişkeni / `UserSettings/elevenlabs.key`.

## 8. Fizik katmanları (Faz 1)

| Layer | Çarpışır |
|---|---|
| Player | Walls, Enemy (separation hariç), Pickup (trigger), Interactable (trigger) |
| Enemy | Walls, Enemy (yumuşak itme kodla), Player |
| PlayerHitbox | EnemyHurtbox |
| EnemyHitbox | PlayerHurtbox |
| Projectile | Walls + karşı takım Hurtbox |
| Walls | Player, Enemy, Projectile |

Physics2D gravity = (0,0).

## 9. Uygulama durumu

| Parça | Faz | Uygulandı |
|---|---|---|
| Assembly'ler, EventBus, ServiceLocator, GSM, Pool, RNG, Time | 1 | ✅ (testli) |
| Input, Player, Sword, Dash, Combat çekirdeği, Feel, HUD | 1 | ✅ kod + Test_Combat sahnesi; his testi bekliyor |
| Enemies + AI | 2 | ✅ 6 tip, dalgalar, telegraph, attack token, status/stealth hook'ları |
| Rooms/Run + Bölge 1 | 3 | ✅ 10 orman odası, seed'li graf, kapılar/ödül ikonları, geçişler, Run sahnesi |
| Boons, Bow, Staff, Abilities | 4 | ✅ 24+6 boon, kart UI, yay/asa, 5 yetenek, element efektleri |
| Boss framework + Grumhal | 5 | 🟨 yazılıyor |
| Meta + Hub | 6 | 🟨 yazılıyor |
| Menüler + Save | 7 | 🟨 yazılıyor |
| Audio pipeline | 8 | ✅ ElevenLabs hattı, 125 ses (müzik hariç), AudioService, mixer, ambiyans |

## 10. Uygulama notları (Faz 1)
- Editor araçları: `Tools/Setup/Apply Project Settings`, `Tools/Art/{Reimport Pixel Art, Import Hero From ArtSource, Generate Placeholder Sprites, Port Legacy Placeholders}`, `Tools/Setup/{Build HUD Prefab, Build Test Combat Scene}`.
- Pixel art import kuralı: `_Project/Art` altında adında `_sheet` olmayan her sprite Single mode (Unity 6 varsayılanı Multiple, animasyonda titreme yapar).
- Core'daki easing enum'u `EaseType` (DOTween `Ease` ile çakışmasın).
- Unity 6.5'te `GetInstanceID()` derleme hatası (CS0619): kimlik için `GetHashCode()` veya kendi id'n.
- Editörde sahne değiştirmek (NewScene) yeni oluşturulan asset referanslarını geçersiz kılar: builder'larda önce sahne, sonra asset.
- Odak dışı Editor'de Play Mode ilerlemez; MCP ile test için `EditorApplication.isPaused = true` + `EditorApplication.Step()`. Input System olayları odak dışında işlenmez; girdi testleri servis olaylarını doğrudan tetikler.
