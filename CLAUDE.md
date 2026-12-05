# EmberWick Roguelite — Claude Code çalışma kılavuzu

2D top-down pixel art action roguelite (Hades / Dead Cells hissi). Ana talimat: [Docs/ROGUELITE_MASTER_BRIEF.md](Docs/ROGUELITE_MASTER_BRIEF.md).
Sahip: Bahadır (Türkçe konuş, kısa ve net, tablo/mermaid). Unity Editor'de elle ayar yapmaz: kurulumu ajan yapar.

## Yollar
| Ne | Yol |
|---|---|
| Unity projesi | `2D Top Down RPG/` (Unity 6000.5, URP 2D) |
| Yeni kod/asset | `2D Top Down RPG/Assets/_Project/{Scripts,Prefabs,Data,Art,Audio,Scenes,Settings,UI,Tests}` |
| Eski içerik (taşınana/silinene kadar) | `2D Top Down RPG/Assets/_Legacy/` |
| Dokümanlar | `Docs/` (AUDIT, PROJECT_OVERVIEW, ARCHITECTURE, CONVENTIONS, GDD, ASSET_REQUESTS, MANUAL_STEPS) |
| Gizli anahtarlar | Repo kökünde `.env` (git'e girmez). `ELEVENLABS_API_KEY`, `ELEVENLABS_VOICE_ID` |

## Ekip: şef Opus, uygulayıcılar Sonnet
- **Şef (ana oturum, Opus 5.5):** plan, mimari karar, ortak sözleşmeleri (event, interface, SO şeması) önce kendisi yazar, görev kartı verir, review, entegrasyon, derleme/test, faz raporu.
- **Alt ajanlar (`.claude/agents/*.md`, `model: sonnet`):** `gameplay-dev`, `enemy-ai-dev`, `ui-dev`, `audio-pipeline-dev`, `level-env-dev`, `save-systems-dev`, `art-pipeline-dev`, `test-engineer`, `code-reviewer`. Görev kartı dışına çıkmaz, mimari karar almaz.
- **Görev kartı:** amaç · sahip olduğu dosya/klasörler · dokunmayacakları · arayüz sözleşmeleri · kabul kriterleri · yazacağı testler.
- **Çakışma yasağı:** Aynı `.cs`, `.unity`, `.prefab`, `.asset` dosyasına iki ajan aynı anda dokunmaz.
- **Unity Editor / Unity MCP tek kullanıcılı:** derleme, Play Mode, test, sahne/prefab kurulumu şef veya `test-engineer` tarafından sırayla yapılır. Alt ajanlar kodu diskte yazar; Editor'e dokunmaz (kartta açıkça izin verilmedikçe).

## Faz döngüsü
Plan → Uygula → Derle (0 error, 0 yeni warning) → Test (EditMode + PlayMode) → Doğrula → `Docs/` güncelle → §15 formatında rapor → **dur, "devam" bekle**.
Git: push yok, commit yok (kullanıcı GitHub Desktop'la commit eder); rapora önerilen commit mesajı yazılır.

## Sanat yönü (BAĞLAYICI)
Görsel/level işinden önce [Docs/ART_DIRECTION.md](Docs/ART_DIRECTION.md) okunur. Kodla (Texture2D) karakter/düşman/boss/kapı çizmek yasak; `Assets/New Assets/` + `Assets/ThirdParty/MysticWoods/` + PixelLab kullanılır. Referans görseller: `2D Top Down RPG/Assets/World Desing Referances/`.

## Konvansiyon özeti (ayrıntı: Docs/CONVENTIONS.md)
- Namespace `EmberWick.Roguelite.<Module>`; asmdef'ler: Core, Gameplay, UI, Audio, Editor, Tests.
- `[SerializeField] private`, public field yok; Update'te allocation yok; `FindObjectOfType`/`Find*` yok; gameplay'de `Instantiate`/`Destroy` yok (PoolService).
- Mantık plain C#'ta, MonoBehaviour ince köprü. Değerler SO config'ten; magic number yok.
- EventBus: her `Subscribe` için `Unsubscribe`. Event tanımları `Core/Events/*.cs` içinde.
- Seed'li RNG (`RunRandom`), `UnityEngine.Random` gameplay'de yasak.
- Oyun içi metin Türkçe, yerelleştirme anahtarıyla; kod/dosya adları İngilizce.
- Pixel art: PPU 16, Point filter, sıkıştırma yok (AssetPostprocessor uygular). Karakter tuvali 40 px.

## Araçlar
- **Unity MCP (`unityMCP`, http://127.0.0.1:8085/mcp):** `read_console`, `refresh_unity`, `run_tests`, `execute_code`, `manage_scene`… Script değiştirdikten sonra `refresh_unity` + `read_console`.
- **PixelLab MCP:** karakter/düşman/tileset üretimi. Günlük üretim hakkı kısıtlı: üretmeden önce `get_balance`, harcamayı `Docs/ASSET_REQUESTS.md`'ye işle.
- **ElevenLabs:** yalnızca Editor zamanında (`Tools/Audio/ElevenLabs Generator`); runtime'da API çağrısı yok, build'de anahtar yok.
- Kurulum menüleri: `Tools/Setup/...` (MCP yoksa kullanıcı tek tıkla çalıştırır).
