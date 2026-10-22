using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuestMenu.UI
{
    /// <summary>Кнопка меню: фон, подпись и цвета состояний.</summary>
    public sealed class MenuButton
    {
        public RectTransform Root { get; private set; }
        public Button Button { get; private set; }
        public Image Background { get; private set; }
        public TextMeshProUGUI Label { get; private set; }

        public Color NormalColor { get; private set; }
        public Color HoverColor { get; private set; }
        public Color PressedColor { get; private set; }
        public bool Primary { get; private set; }

        public MenuButton(RectTransform root, Button button, Image background, TextMeshProUGUI label)
        {
            Root = root;
            Button = button;
            Background = background;
            Label = label;
        }

        public void ApplyPrimary(bool primary)
        {
            Primary = primary;
            NormalColor = primary ? MenuTheme.Accent : MenuTheme.ButtonNormal;
            HoverColor = primary ? new Color(0.96f, 0.77f, 0.4f, 1f) : MenuTheme.ButtonHover;
            PressedColor = primary ? new Color(0.78f, 0.58f, 0.24f, 1f) : MenuTheme.ButtonPressed;

            Background.color = NormalColor;
            Label.color = primary ? MenuTheme.AccentText : MenuTheme.TextPrimary;
        }

        public void SetLabel(string text)
        {
            if (Label != null)
            {
                Label.text = text;
            }
        }
    }
}
