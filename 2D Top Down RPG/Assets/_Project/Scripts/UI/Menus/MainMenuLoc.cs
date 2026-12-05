using System;
using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// Registers the menu / settings / slot / hub text keys into <see cref="Loc"/> (TR primary, EN secondary)
    /// and notifies <see cref="MainMenuLocalizedText"/> labels when the language changes.
    /// </summary>
    public static class MainMenuLoc
    {
        private static bool _registered;

        /// <summary>Raised after the language changed so labels re-read their keys.</summary>
        public static event Action Changed;

        private static readonly string[] Entries =
        {
            // key | TR | EN
            "menu.title|EMBERWICK|EMBERWICK",
            "menu.studio|EMBERWICK GAMES|EMBERWICK GAMES",
            "menu.skip_hint|Geçmek için herhangi bir tuşa bas|Press any key to skip",
            "menu.play|OYNA|PLAY",
            "menu.settings|AYARLAR|SETTINGS",
            "menu.credits|KREDİ|CREDITS",
            "menu.quit|ÇIKIŞ|QUIT",
            "menu.back|GERİ|BACK",
            "menu.confirm|ONAYLA|CONFIRM",
            "menu.cancel|VAZGEÇ|CANCEL",
            "menu.close|KAPAT|CLOSE",
            "credits.title|KREDİLER|CREDITS",
            "credits.body|EMBERWICK\n\nTasarım ve Kod\nBahadır Sandıkçı\n\nYapım\nEmberWick Games\n\nSanat\nPixel art: PixelLab ve üçüncü parti paketler\n\nSes\nElevenLabs ve üçüncü parti paketler\n\nMotor\nUnity\n\nOynadığın için teşekkürler.|EMBERWICK\n\nDesign and Code\nBahadır Sandıkçı\n\nProduction\nEmberWick Games\n\nArt\nPixel art: PixelLab and third party packs\n\nAudio\nElevenLabs and third party packs\n\nEngine\nUnity\n\nThanks for playing.",

            "slot.title|KAYIT SLOTLARI|SAVE SLOTS",
            "slot.slot_fmt|SLOT {0}|SLOT {0}",
            "slot.empty|Yeni Oyun|New Game",
            "slot.no_service|Kayıt servisi yok|Save service unavailable",
            "slot.continue|DEVAM ET|CONTINUE",
            "slot.rename|YENİDEN ADLANDIR|RENAME",
            "slot.delete|SİL|DELETE",
            "slot.run_badge|Run devam ediyor|Run in progress",
            "slot.new_title|YENİ OYUN|NEW GAME",
            "slot.rename_title|YENİDEN ADLANDIR|RENAME",
            "slot.name_prompt|Profil adı|Profile name",
            "slot.name_placeholder|Adını yaz...|Type a name...",
            "slot.name_invalid|Ad 1-16 karakter olmalı|Name must be 1-16 characters",
            "slot.delete_title|SLOTU SİL|DELETE SLOT",
            "slot.delete_prompt|Bu kayıt kalıcı olarak silinecek.\nOnaylamak için SİL yaz.|This save will be deleted permanently.\nType SİL to confirm.",
            "slot.delete_placeholder|SİL|SİL",
            "slot.default_name_fmt|Gezgin {0}|Wanderer {0}",
            "slot.delete_hold_pad|Silmek için [{0}] tuşunu basılı tut|Hold [{0}] to confirm delete",
            "slot.failed|İşlem başarısız|Operation failed",
            "slot.playtime|Süre|Time",
            "slot.last_played|Son|Last",
            "slot.biome_fmt|Bölge {0}|Zone {0}",
            "slot.completion|Tamamlanma|Completion",
            "slot.none|-|-",

            "settings.title|AYARLAR|SETTINGS",
            "settings.tab.audio|SES|AUDIO",
            "settings.tab.display|GÖRÜNTÜ|DISPLAY",
            "settings.tab.controls|KONTROLLER|CONTROLS",
            "settings.tab.gameplay|OYNANIŞ|GAMEPLAY",
            "settings.audio.master|Ana Ses|Master",
            "settings.audio.music|Müzik|Music",
            "settings.audio.sfx|Efektler|Effects",
            "settings.audio.voice|Ses / Diyalog|Voice / Dialogue",
            "settings.audio.ui|Arayüz|Interface",
            "settings.display.resolution|Çözünürlük|Resolution",
            "settings.display.fullscreen|Tam Ekran|Fullscreen",
            "settings.display.vsync|VSync|VSync",
            "settings.display.fps|FPS Limiti|FPS Limit",
            "settings.fps_unlimited|Sınırsız|Unlimited",
            "settings.on|AÇIK|ON",
            "settings.off|KAPALI|OFF",
            "settings.controls.device|Cihaz|Device",
            "settings.controls.keyboard|Klavye / Fare|Keyboard / Mouse",
            "settings.controls.gamepad|Gamepad|Gamepad",
            "settings.controls.rebind|DEĞİŞTİR|CHANGE",
            "settings.controls.locked|SABİT|FIXED",
            "settings.controls.reset|VARSAYILANA DÖN|RESET TO DEFAULT",
            "settings.controls.listening|Bir tuşa bas...|Press a key...",
            "settings.controls.listening_pad|Bir tuşa bas... (İptal: Select)|Press a button... (Cancel: Select)",
            "settings.controls.no_input|Girdi servisi yok|Input service unavailable",
            "settings.controls.unbound|-|-",
            "settings.action.Move|Hareket|Move",
            "settings.action.Aim|Nişan|Aim",
            "settings.action.Primary|Ana Saldırı|Primary Attack",
            "settings.action.Secondary|İkincil Saldırı|Secondary Attack",
            "settings.action.Dash|Atılma|Dash",
            "settings.action.Ability|Yetenek|Ability",
            "settings.action.Interact|Etkileşim|Interact",
            "settings.action.Pause|Duraklat|Pause",
            "settings.part.up|Yukarı|Up",
            "settings.part.down|Aşağı|Down",
            "settings.part.left|Sol|Left",
            "settings.part.right|Sağ|Right",
            "settings.gameplay.damage_numbers|Hasar Sayıları|Damage Numbers",
            "settings.gameplay.shake|Ekran Sallanması|Screen Shake",
            "settings.gameplay.flashes|Flaş Efektleri|Flash Effects",
            "settings.gameplay.vignette|Vinyet Yoğunluğu|Vignette Intensity",
            "settings.gameplay.language|Dil|Language",
            "settings.lang.tr|Türkçe|Türkçe",
            "settings.lang.en|English|English",

            "hub.ember|Kor Parçası|Ember Shards",
            "hub.boss_heart|Boss Kalbi|Boss Hearts",
            "hub.ember_short|KP|ES",
            "hub.heart_short|BK|BH",
            "altar.title|KALICI GÜÇ SUNAĞI|ALTAR OF POWER",
            "altar.buy|SATIN AL|BUY",
            "altar.maxed|MAKS|MAX",
            "altar.locked|KİLİTLİ|LOCKED",
            "altar.level_fmt|{0}/{1}|{0}/{1}",
        };

        /// <summary>Idempotent: writes all keys once into Loc.</summary>
        public static void EnsureRegistered()
        {
            if (_registered) return;
            _registered = true;
            for (int i = 0; i < Entries.Length; i++)
            {
                string[] parts = Entries[i].Split('|');
                if (parts.Length != 3) continue;
                Loc.Set(Language.Turkish, parts[0], parts[1]);
                Loc.Set(Language.English, parts[0], parts[2]);
            }
        }

        /// <summary>Call after changing <see cref="Loc.Current"/>.</summary>
        public static void NotifyChanged() => Changed?.Invoke();

        /// <summary>Sets the language and refreshes every localized label.</summary>
        public static void SetLanguage(Language language)
        {
            EnsureRegistered();
            Loc.Current = language;
            NotifyChanged();
        }

        /// <summary>Localized text with string.Format arguments.</summary>
        public static string Format(string key, params object[] args)
        {
            EnsureRegistered();
            return string.Format(Loc.Get(key), args);
        }
    }
}
