using UnityEngine;

namespace QuestMenu.Services
{
    /// <summary>Настройки графики и звука с сохранением в PlayerPrefs.</summary>
    public static class GameSettings
    {
        public const int DefaultWidth = 1920;
        public const int DefaultHeight = 1080;

        const string KeyMaster = "questmenu.audio.master";
        const string KeyMusic = "questmenu.audio.music";
        const string KeySfx = "questmenu.audio.sfx";
        const string KeyUi = "questmenu.audio.ui";
        const string KeyResolutionSaved = "questmenu.screen.saved";
        const string KeyWidth = "questmenu.screen.width";
        const string KeyHeight = "questmenu.screen.height";
        const string KeyMode = "questmenu.screen.mode";

        public static float MasterVolume { get; private set; }
        public static float MusicVolume { get; private set; }
        public static float SfxVolume { get; private set; }
        public static float UiVolume { get; private set; }

        public static int ResolutionWidth { get; private set; }
        public static int ResolutionHeight { get; private set; }
        public static FullScreenMode ScreenMode { get; private set; }
        public static bool HasSavedResolution { get; private set; }

        static GameSettings()
        {
            MasterVolume = 0.8f;
            MusicVolume = 0.7f;
            SfxVolume = 0.8f;
            UiVolume = 0.7f;
            ResolutionWidth = DefaultWidth;
            ResolutionHeight = DefaultHeight;
            ScreenMode = FullScreenMode.FullScreenWindow;
        }

        public static void Load()
        {
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMaster, 0.8f));
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMusic, 0.7f));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeySfx, 0.8f));
            UiVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyUi, 0.7f));

            HasSavedResolution = PlayerPrefs.GetInt(KeyResolutionSaved, 0) == 1;
            ResolutionWidth = PlayerPrefs.GetInt(KeyWidth, DefaultWidth);
            ResolutionHeight = PlayerPrefs.GetInt(KeyHeight, DefaultHeight);

            int mode = PlayerPrefs.GetInt(KeyMode, (int)FullScreenMode.FullScreenWindow);
            ScreenMode = System.Enum.IsDefined(typeof(FullScreenMode), mode)
                ? (FullScreenMode)mode
                : FullScreenMode.FullScreenWindow;
        }

        public static void ApplyAudio()
        {
            AudioListener.volume = MasterVolume;
        }

        static bool _resolutionApplied;

        /// <summary>Применяет сохранённое разрешение один раз за запуск игры.</summary>
        public static void ApplySavedResolution()
        {
            if (_resolutionApplied || !HasSavedResolution)
            {
                return;
            }

            _resolutionApplied = true;
            Screen.SetResolution(ResolutionWidth, ResolutionHeight, ScreenMode);
        }

        public static void SetMasterVolume(float value)
        {
            MasterVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(KeyMaster, MasterVolume);
            ApplyAudio();
        }

        public static void SetMusicVolume(float value)
        {
            MusicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(KeyMusic, MusicVolume);
        }

        public static void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(KeySfx, SfxVolume);
        }

        public static void SetUiVolume(float value)
        {
            UiVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(KeyUi, UiVolume);
        }

        public static void SetResolution(int width, int height, FullScreenMode mode)
        {
            ResolutionWidth = Mathf.Max(320, width);
            ResolutionHeight = Mathf.Max(200, height);
            ScreenMode = mode;
            HasSavedResolution = true;

            PlayerPrefs.SetInt(KeyResolutionSaved, 1);
            PlayerPrefs.SetInt(KeyWidth, ResolutionWidth);
            PlayerPrefs.SetInt(KeyHeight, ResolutionHeight);
            PlayerPrefs.SetInt(KeyMode, (int)ScreenMode);
            PlayerPrefs.Save();

            Screen.SetResolution(ResolutionWidth, ResolutionHeight, ScreenMode);
        }

        public static void ResetResolution()
        {
            var native = Screen.currentResolution;
            SetResolution(native.width, native.height, FullScreenMode.FullScreenWindow);
        }
    }
}
