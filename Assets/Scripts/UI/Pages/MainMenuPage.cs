using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace QuestMenu.UI
{
    /// <summary>Главное меню: Играть / Настройки / Выйти.</summary>
    public sealed class MainMenuPage : MenuPage
    {
        public MainMenuPage(RectTransform parent) : base(parent, "MainMenuPage")
        {
            var title = UIFactory.CreateText(Root, "Title", MenuTheme.GameTitle, 84f, MenuTheme.TextPrimary,
                TextAlignmentOptions.Center, FontStyles.Bold);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 270f), new Vector2(1500f, 120f));
            title.characterSpacing = 6f;

            var subtitle = UIFactory.CreateText(Root, "Subtitle", MenuTheme.GameSubtitle, 30f, MenuTheme.TextMuted,
                TextAlignmentOptions.Center);
            UIFactory.Place(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 200f), new Vector2(900f, 50f));

            var divider = UIFactory.CreateImage(Root, "Divider", UISprites.Rounded, MenuTheme.Accent, true);
            UIFactory.Place(divider.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 150f), new Vector2(180f, 4f));

            var column = UIFactory.CreateRect("Buttons", Root);
            UIFactory.Place(column, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -60f), new Vector2(400f, 236f));
            UIFactory.AddVerticalLayout(column, 18f, null, TextAnchor.MiddleCenter);

            var play = CreateMenuButton(column, "Play", "ИГРАТЬ", true);
            var settings = CreateMenuButton(column, "Settings", "НАСТРОЙКИ", false);
            var quit = CreateMenuButton(column, "Quit", "ВЫЙТИ", false);

            play.Button.onClick.AddListener(() => Nav.Show("saves"));
            settings.Button.onClick.AddListener(() => Nav.Show("settings"));
            quit.Button.onClick.AddListener(QuitGame);

            DefaultSelectable = play.Button;

            var version = UIFactory.CreateText(Root, "Version", MenuTheme.Version, 20f, MenuTheme.TextMuted,
                TextAlignmentOptions.MidlineRight);
            UIFactory.Place(version.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-40f, 30f), new Vector2(200f, 30f));

            var hint = UIFactory.CreateText(Root, "Hint", "Esc — назад  ·  Enter — выбрать", 20f, MenuTheme.TextMuted,
                TextAlignmentOptions.MidlineLeft);
            UIFactory.Place(hint.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(40f, 30f), new Vector2(600f, 30f));
        }

        static MenuButton CreateMenuButton(Transform parent, string name, string label, bool primary)
        {
            var button = UIFactory.CreateButton(parent, name, label, 30f, primary);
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
