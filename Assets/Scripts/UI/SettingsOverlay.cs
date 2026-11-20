using System.Collections.Generic;
using QuestMenu.Services;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace QuestMenu.UI
{
    /// <summary>
    /// Окно настроек поверх экрана, из которого оно открыто.
    /// Изменения применяются только по кнопке «Сохранить»; «Назад» и Esc закрывают без сохранения.
    /// </summary>
    public sealed class SettingsOverlay
    {
        const float PanelWidth = 1920f;
        const float PanelHeight = 1080f;

        // FullScreenWindow и MaximizedWindow в Unity игнорируют выбранное разрешение, поэтому доступны только эти режимы.
        static readonly FullScreenMode[] Modes =
        {
            FullScreenMode.ExclusiveFullScreen,
            FullScreenMode.Windowed
        };

        static readonly string[] LanguageCodes = { "ru", "en" };

        readonly RectTransform _toastParent;
        readonly Selectable _returnFocus;
        readonly List<Vector2Int> _resolutions = new List<Vector2Int>();
        readonly List<string> _resolutionLabels = new List<string>();

        MenuSlider _master;
        MenuSlider _music;
        MenuSlider _sfx;
        MenuSlider _ui;
        float _musicRelative;
        float _sfxRelative;
        float _uiRelative;
        MenuCycler _resolution;
        MenuCycler _mode;
        MenuCycler _language;

        public RectTransform Root { get; private set; }

        public bool IsOpen
        {
            get { return Root.gameObject.activeSelf; }
        }

        public SettingsOverlay(RectTransform parent, RectTransform toastParent, Selectable returnFocus)
        {
            _toastParent = toastParent;
            _returnFocus = returnFocus;
            BuildResolutionList();

            Root = UIFactory.CreateRect("SettingsOverlay", parent);
            UIFactory.Stretch(Root);

            var backdrop = UIFactory.CreateImage(Root, "Backdrop", null, new Color(0.02f, 0.03f, 0.06f, 0.72f));
            UIFactory.Stretch(backdrop.rectTransform);
            backdrop.raycastTarget = true;

            var saveResetArt = UISprites.SaveResetArt;
            var panelArt = UISprites.SettingsBackground;
            var panel = panelArt != null
                ? UIFactory.CreateImage(Root, "Panel", panelArt, Color.white)
                : UIFactory.CreateImage(Root, "Panel", UISprites.Rounded, MenuTheme.Panel, true);
            UIFactory.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(PanelWidth, PanelHeight));

            var back = UIFactory.CreateButton(panel.rectTransform, "Back", string.Empty, 24f, saveResetArt);
            LocalizedText.Bind(back.Label, LanguageLines.Back);
            UIFactory.Place(back.Root, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(1470f, -870f), new Vector2(200f, 56f));
            back.Button.onClick.AddListener(Close);

            var content = UIFactory.CreateRect("Content", panel.rectTransform);
            UIFactory.Stretch(content, 270f, 140f, 980f, 40f);
            UIFactory.AddVerticalLayout(content, 6f, null, TextAnchor.UpperCenter);

            AddSection(content, LanguageLines.SoundSection);
            _master = AddSlider(content, LanguageLines.MasterVolume);
            _music = AddSlider(content, LanguageLines.Music);
            _sfx = AddSlider(content, LanguageLines.Effects);
            _ui = AddSlider(content, LanguageLines.Interface);
            _music.Slider.onValueChanged.AddListener(value => UpdateRelativeVolume(value, ref _musicRelative));
            _sfx.Slider.onValueChanged.AddListener(value => UpdateRelativeVolume(value, ref _sfxRelative));
            _ui.Slider.onValueChanged.AddListener(value => UpdateRelativeVolume(value, ref _uiRelative));
            _master.Slider.onValueChanged.AddListener(_ => UpdateEffectiveVolumeSliders());

            AddSpacer(content);
            AddSection(content, LanguageLines.ScreenSection);
            _resolution = UIFactory.CreateCycler(content, string.Empty, _resolutionLabels.ToArray(), 0,
                UISprites.SwitchLeftArt, UISprites.SwitchRightArt);
            LocalizedText.Bind(_resolution.Label, LanguageLines.Resolution);
            _mode = UIFactory.CreateCycler(content, string.Empty, new[] { Localization.Get(LanguageLines.Fullscreen), Localization.Get(LanguageLines.Windowed) }, 0,
                UISprites.SwitchLeftArt, UISprites.SwitchRightArt);
            LocalizedText.Bind(_mode.Label, LanguageLines.ScreenMode);

            AddSpacer(content);
            AddSection(content, LanguageLines.GameSection);
            _language = UIFactory.CreateCycler(content, string.Empty, new[] { Localization.Get(LanguageLines.Russian), Localization.Get(LanguageLines.English) }, 0,
                UISprites.SwitchLeftArt, UISprites.SwitchRightArt);
            LocalizedText.Bind(_language.Label, LanguageLines.GameLanguage);

            AddSpacer(content);
            var row = UIFactory.CreateRow(content, "Actions", 60f);
            UIFactory.AddHorizontalLayout(row, 16f, TextAnchor.MiddleCenter);
            var save = AddActionButton(row, LanguageLines.SaveSettings, 250f);
            var reset = AddActionButton(row, LanguageLines.ResetSettings, 220f);
            save.Button.onClick.AddListener(Save);
            reset.Button.onClick.AddListener(ApplyDefaults);

            var creditsTitle = UIFactory.CreateText(panel.rectTransform, "MusicCreditsTitle", string.Empty,
                30f, MenuTheme.SettingsText, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            LocalizedText.Bind(creditsTitle, LanguageLines.MusicCreditsTitle);
            UIFactory.Place(creditsTitle.rectTransform, new Vector2(0.58f, 0.68f), new Vector2(0f, 1f),
                new Vector2(-120f, 210f), new Vector2(650f, 54f));

            var creditsText = UIFactory.CreateText(panel.rectTransform, "MusicCredits", string.Empty,
                22f, MenuTheme.SettingsText, TextAlignmentOptions.TopLeft);
            LocalizedText.Bind(creditsText, LanguageLines.VibingOverVenusCredits);
            UIFactory.Place(creditsText.rectTransform, new Vector2(0.58f, 0.68f), new Vector2(0f, 1f),
                new Vector2(-120f, 170f), new Vector2(650f, 70f));

            var licenseText = UIFactory.CreateText(panel.rectTransform, "MusicCreditsLicense", string.Empty,
                20f, MenuTheme.SettingsText, TextAlignmentOptions.TopLeft);
            LocalizedText.Bind(licenseText, LanguageLines.CreditsLicense);
            UIFactory.Place(licenseText.rectTransform, new Vector2(0.58f, 0.68f), new Vector2(0f, 1f),
                new Vector2(-120f, 150f), new Vector2(650f, 60f));

            foreach (var text in panel.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                text.font = MenuTheme.SettingsFont;
                text.color = MenuTheme.SettingsText;
            }

            Root.gameObject.SetActive(false);
        }

        public void Open()
        {
            UpdateLocalizedOptions();
            ReadFromSettings();
            Root.gameObject.SetActive(true);

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(_master.Slider.gameObject);
            }
        }

        public void Close()
        {
            Root.gameObject.SetActive(false);

            if (EventSystem.current != null && _returnFocus != null)
            {
                EventSystem.current.SetSelectedGameObject(_returnFocus.gameObject);
            }
        }

        void BuildResolutionList()
        {
            var seen = new HashSet<long>();
            foreach (var resolution in Screen.resolutions)
            {
                long key = (long)resolution.width * 100000L + resolution.height;
                if (seen.Add(key))
                {
                    _resolutions.Add(new Vector2Int(resolution.width, resolution.height));
                }
            }

            if (_resolutions.Count == 0)
            {
                _resolutions.Add(new Vector2Int(1280, 720));
                _resolutions.Add(new Vector2Int(1600, 900));
                _resolutions.Add(new Vector2Int(1920, 1080));
                _resolutions.Add(new Vector2Int(2560, 1440));
            }

            _resolutions.Sort((a, b) => (a.x * a.y).CompareTo(b.x * b.y));

            foreach (var resolution in _resolutions)
            {
                _resolutionLabels.Add(resolution.x + " × " + resolution.y);
            }
        }

        int FindClosestIndex(int width, int height)
        {
            int best = 0;
            long bestDiff = long.MaxValue;
            long targetArea = (long)width * height;

            for (int i = 0; i < _resolutions.Count; i++)
            {
                if (_resolutions[i].x == width && _resolutions[i].y == height)
                {
                    return i;
                }

                long diff = System.Math.Abs((long)_resolutions[i].x * _resolutions[i].y - targetArea);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    best = i;
                }
            }

            return best;
        }

        void ReadFromSettings()
        {
            _master.SetValueSilently(GameSettings.MasterVolume);
            _musicRelative = GameSettings.MusicVolume;
            _sfxRelative = GameSettings.SfxVolume;
            _uiRelative = GameSettings.UiVolume;
            UpdateEffectiveVolumeSliders();
            _resolution.SetIndex(FindClosestIndex(GameSettings.ResolutionWidth, GameSettings.ResolutionHeight));
            _mode.SetIndex(System.Array.IndexOf(Modes, GameSettings.ScreenMode) < 0
                ? 0
                : System.Array.IndexOf(Modes, GameSettings.ScreenMode));
            _language.SetIndex(System.Array.IndexOf(LanguageCodes, GameSettings.Language) < 0
                ? 0
                : System.Array.IndexOf(LanguageCodes, GameSettings.Language));
        }

        void ApplyDefaults()
        {
            _master.SetValueSilently(GameSettings.DefaultMasterVolume);
            _musicRelative = GameSettings.DefaultMusicVolume;
            _sfxRelative = GameSettings.DefaultSfxVolume;
            _uiRelative = GameSettings.DefaultUiVolume;
            UpdateEffectiveVolumeSliders();
            _resolution.SetIndex(FindClosestIndex(GameSettings.DefaultWidth, GameSettings.DefaultHeight));
            _mode.SetIndex(System.Array.IndexOf(Modes, GameSettings.DefaultScreenMode));
            _language.SetIndex(System.Array.IndexOf(LanguageCodes, GameSettings.DefaultLanguage));
        }

        void Save()
        {
            float masterVolume = _master.Slider.value;
            GameSettings.SetMasterVolume(masterVolume);
            GameSettings.SetMusicVolume(_musicRelative);
            GameSettings.SetSfxVolume(_sfxRelative);
            GameSettings.SetUiVolume(_uiRelative);
            GameSettings.SetLanguage(LanguageCodes[_language.Index]);
            UpdateLocalizedOptions();

            var resolution = _resolutions[_resolution.Index];
            var mode = Modes[_mode.Index];
            bool screenChanged = !GameSettings.HasSavedResolution
                || resolution.x != GameSettings.ResolutionWidth
                || resolution.y != GameSettings.ResolutionHeight
                || mode != GameSettings.ScreenMode;
            if (screenChanged)
            {
                GameSettings.SetResolution(resolution.x, resolution.y, mode);
            }

            GameSettings.Commit();
            Close();
            Toast.Show(_toastParent, Localization.Get(LanguageLines.SettingsSaved));
        }

        MenuSlider AddSlider(Transform parent, int labelLine)
        {
            var slider = UIFactory.CreateSlider(parent, string.Empty, 62f);
            LocalizedText.Bind(slider.Label, labelLine);
            slider.Slider.onValueChanged.AddListener(_ => slider.UpdateValueLabel());
            return slider;
        }

        void UpdateEffectiveVolumeSliders()
        {
            float master = _master.Slider.value;
            _music.SetValueSilently(master * _musicRelative);
            _sfx.SetValueSilently(master * _sfxRelative);
            _ui.SetValueSilently(master * _uiRelative);
        }

        void UpdateRelativeVolume(float effectiveVolume, ref float relativeVolume)
        {
            float master = _master.Slider.value;
            if (master > 0.0001f)
            {
                relativeVolume = Mathf.Clamp01(effectiveVolume / master);
            }
        }

        void UpdateLocalizedOptions()
        {
            if (_mode != null)
            {
                _mode.SetOptions(new[] { Localization.Get(LanguageLines.Fullscreen), Localization.Get(LanguageLines.Windowed) }, _mode.Index);
            }
            if (_language != null)
            {
                _language.SetOptions(new[] { Localization.Get(LanguageLines.Russian), Localization.Get(LanguageLines.English) }, _language.Index);
            }
        }

        static void AddSection(Transform parent, int titleLine)
        {
            var text = UIFactory.CreateText(parent, "Section_" + titleLine, string.Empty, 26f, MenuTheme.Accent,
                TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            LocalizedText.Bind(text, titleLine);
            UIFactory.AddLayoutHeight(text.rectTransform, 36f);
        }

        static void AddSpacer(Transform parent)
        {
            var spacer = UIFactory.CreateRect("Spacer", parent);
            UIFactory.AddLayoutHeight(spacer, 14f);
        }

        static MenuButton AddActionButton(RectTransform row, int labelLine, float width)
        {
            var button = UIFactory.CreateButton(row, "Action_" + labelLine, string.Empty, 26f, UISprites.SaveResetArt);
            LocalizedText.Bind(button.Label, labelLine);
            button.Root.sizeDelta = new Vector2(width, 60f);
            var element = button.Root.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            element.preferredHeight = 60f;
            return button;
        }
    }
}
