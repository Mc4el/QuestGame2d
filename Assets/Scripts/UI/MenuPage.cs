using UnityEngine;
using UnityEngine.UI;
using QuestMenu.Services;

namespace QuestMenu.UI
{
    /// <summary>Базовый экран меню: корневой объект, плавное появление, клавиша Esc.</summary>
    public abstract class MenuPage
    {
        public RectTransform Root { get; private set; }
        public CanvasGroup Group { get; private set; }
        public Selectable DefaultSelectable { get; protected set; }
        public MenuNavigator Nav { get; set; }

        protected MenuPage(RectTransform parent, string name)
        {
            Root = UIFactory.CreateRect(name, parent);
            UIFactory.Stretch(Root);

            Group = Root.gameObject.AddComponent<CanvasGroup>();
            Group.alpha = 0f;
            Group.interactable = false;
            Group.blocksRaycasts = false;

            Root.gameObject.SetActive(false);
        }

        public virtual void Show()
        {
        }

        public virtual void Hide()
        {
        }

        public virtual void OnEscape()
        {
            if (Nav != null)
            {
                Nav.Back();
            }
        }

        protected void AddHeader(int titleLine, Sprite backArt = null)
        {
            var back = UIFactory.CreateButton(Root, "Back", string.Empty, 24f, backArt);
            LocalizedText.Bind(back.Label, LanguageLines.Back);
            UIFactory.Place(back.Root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(64f, -56f), new Vector2(200f, 56f));
            back.Button.onClick.AddListener(() =>
            {
                if (Nav != null)
                {
                    Nav.Back();
                }
            });

            var titleText = UIFactory.CreateText(Root, "Title", string.Empty, 52f, MenuTheme.TextPrimary,
                TMPro.TextAlignmentOptions.Center, TMPro.FontStyles.Bold);
            LocalizedText.Bind(titleText, titleLine);
            UIFactory.Place(titleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -60f), new Vector2(1000f, 80f));
        }
    }
}
