using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace QuestMenu.UI
{
    /// <summary>Главное меню: Играть / Настройки / Выйти. Настройки открываются поверх этого экрана.</summary>
    public sealed class MainMenuPage : MenuPage
    {
        readonly SettingsOverlay _settings;

        public MainMenuPage(RectTransform parent) : base(parent, "MainMenuPage")
        {
            var backgroundArt = UISprites.MainMenuBackground;
            if (backgroundArt != null)
            {
                var background = UIFactory.CreateImage(Root, "Background", backgroundArt, Color.white);
                UIFactory.Stretch(background.rectTransform);
            }

            var column = UIFactory.CreateRect("Buttons", Root);
            UIFactory.Place(column, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -60f), new Vector2(400f, 236f));
            UIFactory.AddVerticalLayout(column, 18f, null, TextAnchor.MiddleCenter);

            var play = CreateMenuButton(column, "Play", QuestMenu.Services.LanguageLines.Play);
            var settings = CreateMenuButton(column, "Settings", QuestMenu.Services.LanguageLines.Settings);
            var quit = CreateMenuButton(column, "Quit", QuestMenu.Services.LanguageLines.Quit);

            play.Button.onClick.AddListener(() => Nav.Show("saves"));
            settings.Button.onClick.AddListener(() => _settings.Open());
            quit.Button.onClick.AddListener(QuitGame);

            DefaultSelectable = play.Button;

            var version = UIFactory.CreateText(Root, "Version", MenuTheme.Version, 20f, MenuTheme.TextMuted,
                TextAlignmentOptions.MidlineRight);
            QuestMenu.Services.LocalizedText.Bind(version, QuestMenu.Services.LanguageLines.Version);
            UIFactory.Place(version.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-40f, 30f), new Vector2(200f, 30f));

            var hint = UIFactory.CreateText(Root, "Hint", string.Empty, 20f, MenuTheme.TextMuted,
                TextAlignmentOptions.MidlineLeft);
            QuestMenu.Services.LocalizedText.Bind(hint, QuestMenu.Services.LanguageLines.MainMenuHint);
            UIFactory.Place(hint.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(40f, 30f), new Vector2(600f, 30f));

            // Создаётся последним, чтобы окно настроек перекрывало кнопки меню.
            _settings = new SettingsOverlay(Root, Root, settings.Button);
        }

        public override void OnEscape()
        {
            if (_settings.IsOpen)
            {
                _settings.Close();
                return;
            }

            base.OnEscape();
        }

        static MenuButton CreateMenuButton(Transform parent, string name, int labelLine)
        {
            var button = UIFactory.CreateButton(parent, name, string.Empty, 30f);
            QuestMenu.Services.LocalizedText.Bind(button.Label, labelLine);
            button.Label.font = MenuTheme.MainMenuButtonFont;
            button.Label.color = MenuTheme.MainMenuButtonText;
            if (UISprites.ButtonArt != null)
            {
                button.Background.color = MenuTheme.MainMenuButtonTint;
            }

            var layout = button.Root.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 66f;
            layout.minHeight = 66f;
            return button;
        }

        static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
