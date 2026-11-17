using TMPro;
using UnityEngine;
using QuestMenu.Services;
using UnityEngine.UI;

namespace QuestMenu.UI
{
    /// <summary>Кнопка меню: фон и подпись. Цвета не меняются при наведении и нажатии.</summary>
    public sealed class MenuButton
    {
        public RectTransform Root { get; private set; }
        public Button Button { get; private set; }
        public Image Background { get; private set; }
        public TextMeshProUGUI Label { get; private set; }

        public MenuButton(RectTransform root, Button button, Image background, TextMeshProUGUI label)
        {
            Root = root;
            Button = button;
            Background = background;
            Label = label;
        }

        public void SetLabel(string text)
        {
            if (Label != null)
            {
                Label.text = text;
            }
        }

        public void PlayClickSound()
        {
            MenuAudio.PlayButtonSound();
        }
    }
}
