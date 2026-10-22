using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuestMenu.UI
{
    /// <summary>Экран настроек с вкладками Игра / Экран / Звук.</summary>
    public sealed class SettingsPage : MenuPage
    {
        readonly MenuButton[] _tabButtons = new MenuButton[3];
        readonly SettingsTab[] _tabViews = new SettingsTab[3];
        RectTransform _content;
        int _active = -1;

        public SettingsPage(RectTransform parent) : base(parent, "SettingsPage")
        {
            AddHeader("НАСТРОЙКИ");

            var tabsRow = UIFactory.CreateRect("Tabs", Root);
            UIFactory.Place(tabsRow, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -156f), new Vector2(660f, 56f));
            var tabsLayout = UIFactory.AddHorizontalLayout(tabsRow, 14f, TextAnchor.MiddleCenter);
            tabsLayout.childControlWidth = true;
            tabsLayout.childForceExpandWidth = true;

            string[] tabNames = { "ИГРА", "ЭКРАН", "ЗВУК" };
            for (int i = 0; i < tabNames.Length; i++)
            {
                var button = UIFactory.CreateButton(tabsRow, "Tab" + tabNames[i], tabNames[i], 24f, false);
                button.Root.sizeDelta = new Vector2(180f, 54f);
                int index = i;
                button.Button.onClick.AddListener(() => SelectTab(index));
                _tabButtons[i] = button;
            }

            var panel = UIFactory.CreateImage(Root, "Panel", UISprites.Rounded, MenuTheme.Panel, true);
            UIFactory.Place(panel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -238f), new Vector2(1020f, 600f));
            _content = panel.rectTransform;

            _tabViews[0] = new GameSettingsTab(_content, Root);
            _tabViews[1] = new ScreenSettingsTab(_content, Root);
            _tabViews[2] = new AudioSettingsTab(_content, Root);

            var footer = UIFactory.CreateText(Root, "Footer", "Изменения сохраняются автоматически", 20f,
                MenuTheme.TextMuted, TextAlignmentOptions.Center);
            UIFactory.Place(footer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 40f), new Vector2(800f, 30f));

            DefaultSelectable = _tabButtons[0].Button;
            SelectTab(0);
        }

        void SelectTab(int index)
        {
            if (_active == index)
            {
                return;
            }

            _active = index;

            for (int i = 0; i < _tabViews.Length; i++)
            {
                bool isActive = i == index;
                _tabButtons[i].ApplyPrimary(isActive);
                _tabViews[i].Root.gameObject.SetActive(isActive);
            }

            _tabViews[index].Refresh();
        }
    }
}
