# CONVENTIONS — kod ve asset kuralları

## Kod
| Kural | Örnek / not |
|---|---|
| Namespace `EmberWick.Roguelite.<Module>` | `EmberWick.Roguelite.Combat` |
| Dosya = tip adı, UTF-8 (BOM'suz), LF değil CRLF fark etmez, yorumlar İngilizce | Eski Windows-1254 dosyalar `_Legacy`'de kalır |
| Alanlar `[SerializeField] private` | `public` field yok; okuma için property |
| Adlandırma | Tip/metod/property `PascalCase`, private alan `_camelCase`, sabit `PascalCase`, event struct `XxxEvent` (`EnemyDiedEvent`) |
| Update içinde allocation yok | LINQ, `foreach` üzerinden boxing, string birleştirme, `new List`, lambda capture, `GetComponent` yok |
| `Find*`, `FindObjectOfType`, `GameObject.Find`, `SendMessage` yok | Referans: inspector, ServiceLocator, event |
| Gameplay'de `Instantiate`/`Destroy` yok | `IPoolService` |
| Magic number yok | Değer SO config'ten; yalnızca `0`, `1`, açık matematik sabitleri serbest |
| Animator parametreleri hash'li | `static readonly int MoveX = Animator.StringToHash("MoveX")` |
| Her `Subscribe` için `Unsubscribe` | `OnEnable`/`OnDisable` çifti; lambda abone etme (çıkarılamaz) |
| Coroutine yerine | Basit zamanlayıcılar `Timer` struct'ı veya Update FSM; async için `Awaitable` |
| `UnityEngine.Random` gameplay'de yok | `RunRandom` alt akışı |
| `Time.timeScale`'e doğrudan yazma yok | `ITimeService` |
| String literal ses/sahne/tag id'si yok | Enum veya SO referansı |
| XML doc | Public API'si olan kritik her sınıfa 1–3 satır `<summary>` |
| Mantık plain C#'ta | MonoBehaviour: Unity yaşam döngüsü + inspector köprüsü |
| Test | Her plain C# sistemine EditMode testi; dosya `Tests/EditMode/<Module>/<Type>Tests.cs` |

## Klasörler (`2D Top Down RPG/Assets/_Project/`)
```
Scripts/{Core,Gameplay,UI,Audio,Editor}/<Module>/
Prefabs/{Player,Enemies,Bosses,Weapons,Projectiles,VFX,Rooms,Props,UI,Systems}/
Data/{Player,Weapons,Enemies,Bosses,Boons,Rooms,Biomes,Loot,Meta,Feel,Audio,Localization}/
Art/{Characters,Enemies,Bosses,Weapons,VFX,Environment/<Biome>,Props,UI,Fonts,Materials,Shaders}/
Audio/{Music,SFX,Voice,Ambience,UI}/ + audio_manifest.json
Scenes/  Settings/  UI/  Tests/{EditMode,PlayMode}/
```
Eski içerik `Assets/_Legacy/`'de, yeni koddan referans almaz. Üçüncü parti: `Assets/ThirdParty/<Paket>/`.

## Asset adlandırma
| Tür | Şablon | Örnek |
|---|---|---|
| Sprite sheet | `<owner>_<anim>_<dir>.png` | `hero_run_e.png` |
| Tek sprite | `<category>_<name>.png` | `ui_card_frame_epic.png` |
| Prefab | `PascalCase` | `EnemySlimeRunner.prefab` |
| SO asset | `<Type>_<Name>` | `Weapon_Sword.asset`, `Enemy_SlimeRunner.asset` |
| Animasyon clip | `<owner>_<anim>_<dir>` | `hero_dash_s.anim` |
| Sahne | `PascalCase` | `Hub.unity` |
| Dosya adlarında Türkçe karakter ve boşluk yok | `Candle ın Game` → `CandleInGame` |

## Sprite import (AssetPostprocessor zorlar)
PPU 16 · Filter Point · Compression None · Mipmap kapalı · Sprite (2D) · pivot: karakter ayak ortası, silah tutma noktası, VFX merkez.

## Git
Kullanıcı GitHub Desktop'la commit eder; ajan push/commit yapmaz. Commit mesajı: `feat(phase-N): …`, `fix(...)`, `chore(...)`. `.env`, `UserSettings/`, `Library/`, `Temp/`, `Logs/` repoya girmez.
