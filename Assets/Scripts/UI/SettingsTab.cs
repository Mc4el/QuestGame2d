using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuestMenu.UI
{
    /// <summary>Общая база для вкладок настроек (Игра / Экран / Звук).</summary>
    public abstract class SettingsTab
    {
        public RectTransform Root { get; private set; }
        protected RectTransform ToastParent { get; private set; }

        protected SettingsTab(RectTransform parent, string name, RectTransform toastParent)
        {
            ToastParent = toastParent;
            Root = UIFactory.CreateRect(name, parent);
            UIFactory.Stretch(Root, 40f, 28f, 40f, 24f);
            UIFactory.AddVerticalLayout(Root, 10f);
        }

        public virtual void Refresh()
        {
        }

        protected TextMeshProUGUI AddTitle(string text)
        {
            var title = UIFactory.CreateText(Root, "Title", text, 30f, MenuTheme.TextPrimary,
                TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UIFactory.AddLayoutHeight(title.rectTransform, 44f);
            return title;
        }

        protected TextMeshProUGUI AddParagraph(string text, float height = 100f)
        {
            var paragraph = UIFactory.CreateText(Root, "Text", text, 22f, MenuTheme.TextMuted,
                TextAlignmentOptions.TopLeft);
            paragraph.lineSpacing = 8f;
            UIFactory.AddLayoutHeight(paragraph.rectTransform, height);
            return paragraph;
        }

        protected RectTransform AddSpacer(float height)
        {
            var spacer = UIFactory.CreateRect("Spacer", Root);
            UIFactory.AddLayoutHeight(spacer, height);
            return spacer;
        }

        protected RectTransform AddActionsRow(float height = 66f)
        {
            var row = UIFactory.CreateRow(Root, "Actions", height);
            var layout = UIFactory.AddHorizontalLayout(row, 16f);
            layout.childControlWidth = false;
            layout.childForceExpandWidth = false;
            return row;
        }

        protected MenuButton AddActionButton(RectTransform row, string label, bool primary, float width)
        {
            var button = UIFactory.CreateButton(row, label, label, 26f, primary);
            button.Root.sizeDelta = new Vector2(width, 60f);
            var element = button.Root.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            element.preferredHeight = 60f;
            return button;
        }
    }
}
