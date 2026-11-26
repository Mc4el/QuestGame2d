using QuestMenu.UI;
using UnityEngine;

namespace QuestMenu.Services
{
    /// <summary>Настройки графики, звука и языка с сохранением в PlayerPrefs.</summary>
    public static class GameSettings
    {
        public const int DefaultWidth = 1920;
        public const int DefaultHeight = 1080;
        public const float DefaultMasterVolume = 0.8f;
        public const float DefaultMusicVolume = 0.7f;
        public const float DefaultSfxVolume = 0.8f;
        public const float DefaultUiVolume = 0.7f;
        public const string DefaultLanguage = "ru";
        public const FullScreenMode DefaultScreenMode = FullScreenMode.ExclusiveFullScreen;

        const string KeyMaster = "questmenu.audio.master";
        const string KeyMusic = "questmenu.audio.music";
        const string KeySfx = "questmenu.audio.sfx";
        const string KeyUi = "questmenu.audio.ui";
        const string KeyResolutionSaved = "questmenu.screen.saved";
        const string KeyWidth = "questmenu.screen.width";
        const string KeyHeight = "questmenu.screen.height";
        const string KeyMode = "questmenu.screen.mode";
        const string KeyLanguage = "questmenu.language";

        public static float MasterVolume { get; private set; }
        public static float MusicVolume { get; private set; }
        public static float SfxVolume { get; private set; }
        public static float UiVolume { get; private set; }

        public static int ResolutionWidth { get; private set; }
        public static int ResolutionHeight { get; private set; }
        public static FullScreenMode ScreenMode { get; private set; }
        public static bool HasSavedResolution { get; private set; }

        public static string Language { get; private set; }

        static GameSettings()
        {
            MasterVolume = DefaultMasterVolume;
            MusicVolume = DefaultMusicVolume;
            SfxVolume = DefaultSfxVolume;
            UiVolume = DefaultUiVolume;
            ResolutionWidth = DefaultWidth;
            ResolutionHeight = DefaultHeight;
            ScreenMode = DefaultScreenMode;
            Language = DefaultLanguage;
        }

        public static void Load()
        {
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMaster, DefaultMasterVolume));
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMusic, DefaultMusicVolume));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeySfx, DefaultSfxVolume));
            UiVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyUi, DefaultUiVolume));

            HasSavedResolution = PlayerPrefs.GetInt(KeyResolutionSaved, 0) == 1;
            ResolutionWidth = PlayerPrefs.GetInt(KeyWidth, DefaultWidth);
            ResolutionHeight = PlayerPrefs.GetInt(KeyHeight, DefaultHeight);

            // Старые сохранения могут содержать FullScreenWindow/MaximizedWindow, в них разрешение не применяется.
            int mode = PlayerPrefs.GetInt(KeyMode, (int)DefaultScreenMode);
            ScreenMode = mode == (int)FullScreenMode.Windowed
                ? FullScreenMode.Windowed
                : FullScreenMode.ExclusiveFullScreen;

            Language = PlayerPrefs.GetString(KeyLanguage, DefaultLanguage);
            Localization.SetLanguage(Language);
        }

        public static void ApplyAudio()
        {
            AudioListener.volume = MasterVolume;
            MenuAudio.SetMusicVolume(MusicVolume);
            MenuAudio.SetUiVolume(UiVolume);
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
            MenuAudio.SetMusicVolume(MusicVolume);
        }

        public static void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(KeySfx, SfxVolume);
            IntroductionController.SetSoundVolume(SfxVolume);
            PauseMenuController.SetSfxVolume(SfxVolume);
        }

        public static void SetUiVolume(float value)
        {
            UiVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(KeyUi, UiVolume);
            MenuAudio.SetUiVolume(UiVolume);
        }

        public static void SetLanguage(string code)
        {
            Language = code;
            PlayerPrefs.SetString(KeyLanguage, code);
            Localization.SetLanguage(code);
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

        /// <summary>Записывает на диск все изменения, сделанные через Set*.</summary>
        public static void Commit()
        {
            PlayerPrefs.Save();
        }
    }
}
