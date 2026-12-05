using System.Globalization;
using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.UI
{
    /// <summary>Decides whether the pause menu may open. The menu never opens over another pauser (boon screen, cinematics).</summary>
    public static class PauseGate
    {
        public static bool IsBlockedState(GameStateId state)
        {
            switch (state)
            {
                case GameStateId.Boot:
                case GameStateId.MainMenu:
                case GameStateId.SlotSelect:
                case GameStateId.RoomLoading:
                case GameStateId.Death:
                case GameStateId.Victory:
                    return true;
                default:
                    return false;
            }
        }

        public static bool CanOpen(bool menuOpen, bool timePaused, GameStateId state, bool dialogueOpen, bool modalOpen = false)
            => !menuOpen && !timePaused && !dialogueOpen && !modalOpen && !IsBlockedState(state);
    }

    /// <summary>Count-up animation values and summary formatting for the death screen.</summary>
    public static class CountUpMath
    {
        /// <summary>Ease-out value at normalized time t (0..1) towards <paramref name="target"/>.</summary>
        public static int ValueAt(int target, float t)
        {
            if (target <= 0) return 0;
            float p = t < 0f ? 0f : (t > 1f ? 1f : t);
            float eased = 1f - (1f - p) * (1f - p) * (1f - p);
            return (int)(target * eased + 0.5f);
        }

        /// <summary>mm:ss (or h:mm:ss past one hour).</summary>
        public static string FormatDuration(float seconds)
        {
            int total = seconds < 0f ? 0 : (int)seconds;
            int h = total / 3600;
            int m = (total % 3600) / 60;
            int s = total % 60;
            return h > 0
                ? h.ToString(CultureInfo.InvariantCulture) + ":" + m.ToString("00", CultureInfo.InvariantCulture) + ":" + s.ToString("00", CultureInfo.InvariantCulture)
                : m.ToString("00", CultureInfo.InvariantCulture) + ":" + s.ToString("00", CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Localization keys for pause / death / dialogue texts (registered lazily; TR primary).</summary>
    public static class MenuUiText
    {
        public const string PauseTitle = "pause.title";
        public const string PauseResume = "pause.resume";
        public const string PauseSettings = "pause.settings";
        public const string PauseRunInfo = "pause.run_info";
        public const string PauseMainMenu = "pause.main_menu";
        public const string PauseQuit = "pause.quit";
        public const string PauseSoon = "pause.soon";
        public const string PauseConfirm = "pause.confirm";
        public const string PauseYes = "pause.yes";
        public const string PauseNo = "pause.no";
        public const string DeathTitle = "death.title";
        public const string DeathKilledBy = "death.killed_by";
        public const string DeathTime = "death.time";
        public const string DeathRooms = "death.rooms";
        public const string DeathDamage = "death.damage";
        public const string DeathBoons = "death.boons";
        public const string DeathEmber = "death.ember";
        public const string DeathReturnHub = "death.return_hub";
        public const string DialogueSkip = "dialogue.skip";

        private static bool _registered;

        public static void Ensure()
        {
            if (_registered) return;
            _registered = true;
            Add(PauseTitle, "DURAKLATILDI", "PAUSED");
            Add(PauseResume, "Devam", "Resume");
            Add(PauseSettings, "Ayarlar", "Settings");
            Add(PauseRunInfo, "Run Bilgisi", "Run Info");
            Add(PauseMainMenu, "Ana Menüye Dön", "Main Menu");
            Add(PauseQuit, "Çıkış", "Quit");
            Add(PauseSoon, "Yakında", "Soon");
            Add(PauseConfirm, "Run kaybolacak. Emin misin?", "The run will be lost. Are you sure?");
            Add(PauseYes, "Evet", "Yes");
            Add(PauseNo, "Hayır", "No");
            Add(DeathTitle, "ÖLDÜN", "YOU DIED");
            Add(DeathKilledBy, "Öldüren", "Killed by");
            Add(DeathTime, "Süre", "Time");
            Add(DeathRooms, "Oda", "Rooms");
            Add(DeathDamage, "Hasar", "Damage");
            Add(DeathBoons, "Güç", "Boons");
            Add(DeathEmber, "Kor Parçası", "Ember Shards");
            Add(DeathReturnHub, "Hub'a Dön", "Return to Hub");
            Add(DialogueSkip, "Atla [Esc]", "Skip [Esc]");
        }

        private static void Add(string key, string tr, string en)
        {
            if (!Loc.Has(Language.Turkish, key)) Loc.Set(Language.Turkish, key, tr);
            if (!Loc.Has(Language.English, key)) Loc.Set(Language.English, key, en);
        }
    }
}
