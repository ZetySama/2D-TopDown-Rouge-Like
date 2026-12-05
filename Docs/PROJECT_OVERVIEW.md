# PROJECT OVERVIEW — EmberWick Roguelite (tek sayfa)

| | |
|---|---|
| **Ne** | 2D top-down pixel art action roguelite. Oda temizle → 3 karttan güç seç → kapı seç → bölge boss'u → kalıcı ilerleme. Hades / Dead Cells hissi. |
| **Platform** | PC (Windows), klavye+fare birincil, gamepad tam destek |
| **Motor** | Unity 6000.5.0f1, URP 2D Renderer, Input System 1.19, Cinemachine 3.1.8, Timeline, uGUI + TMP |
| **Repo** | `2D Top Down RPG/` Unity projesi · `Docs/` tasarım ve süreç · `ArtSource/` ham PixelLab çıktıları · `.claude/agents/` ajan ekibi · `.env` gizli anahtarlar (git dışı) |
| **Ekip** | Şef: Claude Opus 5.5 (plan, mimari, review, entegrasyon). Uygulayıcı: Sonnet 5.5 alt ajanlar. Sahip: Bahadır (geri bildirim, commit). |
| **Sanat** | PixelLab MCP (karakter, düşman, tileset), mystic_woods tileset'i (Bölge 1), PPU 16 |
| **Ses** | ElevenLabs (SFX, TTS boss replikleri, müzik), editor zamanında üretim |

## Mevcut durum (Faz 0 sonu)
- Eski prototip: tek orman sahnesi, kılıç savuran oyuncu, 2 düşman (Blue Slime, Mushroom). Oyuncunun canı yok, düşmanlar oyuncuya hasar vermiyor, yay/asa yalnızca taslak. Ayrıntı: [AUDIT.md](AUDIT.md).
- Karar: oyun kodunun tamamı yeni mimariyle (`Assets/_Project`) yeniden yazılır; çevre sanatı ve bazı prop'lar korunur.
- Yeni kahraman sprite'ı (PixelLab, 40×40, 8 yön) üretildi; animasyonlar üretiliyor.

## Yol haritası
```mermaid
flowchart LR
  F0[0 Audit] --> F1[1 Çekirdek + kılıç + game feel] --> F2[2 Düşmanlar] --> F3[3 Odalar + Bölge 1] --> F4[4 Boon + silahlar]
  F4 --> F5[5 Boss: Grumhal] --> F6[6 Meta + Hub] --> F7[7 Menü + Save] --> F8[8 Ses] --> F9[9 Bölge 2-4 + sonlar] --> F10[10 Cila + build]
```

## Doküman haritası
| Dosya | İçerik |
|---|---|
| [ROGUELITE_MASTER_BRIEF.md](ROGUELITE_MASTER_BRIEF.md) | Ana talimat (değişmez kaynak) |
| [AUDIT.md](AUDIT.md) | Envanter, sorunlar, İyi/Kötü/Eksik, kararlar |
| [ARCHITECTURE.md](ARCHITECTURE.md) | Hedef mimari, assembly'ler, desenler |
| [CONVENTIONS.md](CONVENTIONS.md) | Kod ve asset kuralları |
| [GDD.md](GDD.md) | Yaşayan tasarım dokümanı, denge tabloları |
| [ASSET_REQUESTS.md](ASSET_REQUESTS.md) | Görsel asset listesi, PixelLab prompt'ları, bütçe |
| [MANUAL_STEPS.md](MANUAL_STEPS.md) | Bahadır'ın elle yapacakları (asgari) |

## Revizyon 2026-12-05 ("Rouglike revize.pdf", 9 madde)
| # | Sorun | Çözüm |
|---|---|---|
| 1 | Karakter ağaç/çalı önünde çiziliyor | Prop'larda SortingGroup + pivot sort; ağaç tepeleri `OverheadFade` ile yarı saydam |
| 2 | Çıkışlar kara boşluk | Kuzey çıkış kale kapısı (`gate_front`), yan çıkışlar taş kule + karartılmış orman geçidi |
| 3 | Sütun başlığı gövdeden kopuk | Tek parça `prop_pillar` / `prop_pillar_s` |
| 4 | HP altında turuncu kare | Dash şarjı tüy ikonu (`ui_dash_charge.png`) |
| 5 | Splash döngüsü | Splash navigasyon istemiyor, oturumda bir kez; tek tuşla geçer |
| 6 | Buton metni taşması | `UiTextFit` (autosize + ellipsis); seçim büyütmesi ≤ 6 px (`MainMenuButtonFx`); slider tutamağı satır yüksekliğinde |
| 7 | Hub "Zindana İn" girişi | Kale kapısı; trigger açıklık + eşik (3.4×4.6); Hub HUD'a `InteractPromptView`; balon metne göre genişler |
| 8 | Dünya/ambiyans zayıf | Plato karartma, ışık havuzları, vignette korunur, ateş böceği, ambiyans sesi |
| 9 | Külbaba diyaloğu | Solda portre, isim ayrı satır, satır aralığı 45, konuşurken hareket kilidi, Esc her an kapatır, diğer tuşlar ilerletir |
