using QuestMenu.Services;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace QuestMenu.UI
{
    /// <summary>Подменю выбора одного из трёх сохранений.</summary>
    public sealed class SaveSelectPage : MenuPage
    {
        public const string GameSceneName = "Game";

        readonly MenuButton[] _slots = new MenuButton[SaveSlots.SlotCount];
        readonly TextMeshProUGUI[] _statuses = new TextMeshProUGUI[SaveSlots.SlotCount];
        readonly MenuButton[] _deleteButtons = new MenuButton[SaveSlots.SlotCount];

        Image _dialogBackdrop;
        TextMeshProUGUI _dialogMessage;
        MenuButton _confirmDelete;
        MenuButton _cancelDelete;
        int _pendingSlot = -1;

        public SaveSelectPage(RectTransform parent) : base(parent, "SaveSelectPage")
        {
            var backgroundArt = UISprites.SaveMenuBackground;
            if (backgroundArt != null)
            {
                var background = UIFactory.CreateImage(Root, "Background", backgroundArt, Color.white);
                UIFactory.Stretch(background.rectTransform);
            }

            var back = UIFactory.CreateButton(Root, "Back", string.Empty, 30f);
            LocalizedText.Bind(back.Label, LanguageLines.Back);
            ApplyMainMenuButtonStyle(back.Root);
            UIFactory.Place(back.Root, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(64f, -56f), new Vector2(240f, 68f));
            back.Button.onClick.AddListener(() =>
            {
                if (Nav != null)
                {
                    Nav.Back();
                }
            });

            var column = UIFactory.CreateRect("Slots", Root);
            UIFactory.Place(column, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -20f), new Vector2(900f, 440f));
            UIFactory.AddVerticalLayout(column, 20f, null, TextAnchor.MiddleCenter);

            for (int i = 0; i < SaveSlots.SlotCount; i++)
            {
                BuildSlot(column, i + 1);
            }

            BuildDeleteDialog();
            DefaultSelectable = _slots[0].Button;
        }

        void BuildSlot(Transform parent, int slotNumber)
        {
            var button = UIFactory.CreateButton(parent, "Slot" + slotNumber, string.Empty, 38f);
            var layout = button.Root.gameObject.AddComponent<LayoutElement>();
            layout.preferredWidth = 900f;
            layout.minWidth = 900f;
            layout.preferredHeight = 132f;
            layout.minHeight = 132f;

            var stripe = UIFactory.CreateImage(button.Root, "Stripe", UISprites.Rounded, MenuTheme.Accent, true);
            UIFactory.Place(stripe.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(22f, 0f), new Vector2(8f, 76f));

            var title = UIFactory.CreateText(button.Root, "Title", string.Empty, 36f, MenuTheme.MainMenuButtonText,
                TextAlignmentOptions.MidlineLeft, FontStyles.Bold, MenuTheme.MainMenuButtonFont);
            LocalizedText.Bind(title, LanguageLines.SlotTitle, slotNumber);
            UIFactory.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(54f, -24f), new Vector2(520f, 46f));

            var status = UIFactory.CreateText(button.Root, "Status", string.Empty, 28f, MenuTheme.MainMenuButtonText,
                TextAlignmentOptions.MidlineLeft, FontStyles.Normal, MenuTheme.MainMenuButtonFont);
            UIFactory.Place(status.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(54f, 24f), new Vector2(560f, 38f));

            var arrow = UIFactory.CreateText(button.Root, "Arrow", "›", 56f, MenuTheme.MainMenuButtonText,
                TextAlignmentOptions.Center, FontStyles.Normal, MenuTheme.MainMenuButtonFont);
            UIFactory.Place(arrow.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-30f, 0f), new Vector2(52f, 72f));

            int slot = slotNumber;

            var delete = UIFactory.CreateButton(button.Root, "Delete", string.Empty, 24f);
            LocalizedText.Bind(delete.Label, LanguageLines.Delete);
            ApplyMainMenuButtonStyle(delete.Root, MenuTheme.Danger);
            UIFactory.Place(delete.Root, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-110f, 0f), new Vector2(190f, 52f));
            delete.Label.color = MenuTheme.Danger;
            delete.Button.onClick.AddListener(() => AskDelete(slot));

            button.Button.onClick.AddListener(() => StartGame(slot));

            _slots[slotNumber - 1] = button;
            _statuses[slotNumber - 1] = status;
            _deleteButtons[slotNumber - 1] = delete;
        }

        void BuildDeleteDialog()
        {
            _dialogBackdrop = UIFactory.CreateImage(Root, "DeleteDialog", null,
                new Color(0.02f, 0.03f, 0.06f, 0.72f));
            UIFactory.Stretch(_dialogBackdrop.rectTransform);
            _dialogBackdrop.raycastTarget = true;

            var dialogBackground = UISprites.ConfirmDeleteSaveBackground;
            var panel = dialogBackground != null
                ? UIFactory.CreateImage(_dialogBackdrop.rectTransform, "Panel", dialogBackground, Color.white)
                : UIFactory.CreateImage(_dialogBackdrop.rectTransform, "Panel", UISprites.Rounded, MenuTheme.Panel, true);
            UIFactory.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(760f, 340f));

            _dialogMessage = UIFactory.CreateText(panel.rectTransform, "Message", string.Empty, 32f,
                Color.black, TextAlignmentOptions.Center, FontStyles.Normal, MenuTheme.MainMenuButtonFont);
            UIFactory.Place(_dialogMessage.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -50f), new Vector2(660f, 140f));

            _confirmDelete = UIFactory.CreateButton(panel.rectTransform, "ConfirmDelete", string.Empty, 30f);
            LocalizedText.Bind(_confirmDelete.Label, LanguageLines.Delete);
            ApplyMainMenuButtonStyle(_confirmDelete.Root, MenuTheme.Danger);
            UIFactory.Place(_confirmDelete.Root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-155f, 52f), new Vector2(280f, 68f));
            _confirmDelete.Button.onClick.AddListener(ConfirmDelete);

            _cancelDelete = UIFactory.CreateButton(panel.rectTransform, "CancelDelete", string.Empty, 30f);
            LocalizedText.Bind(_cancelDelete.Label, LanguageLines.Cancel);
            ApplyMainMenuButtonStyle(_cancelDelete.Root);
            UIFactory.Place(_cancelDelete.Root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(155f, 52f), new Vector2(280f, 68f));
            _cancelDelete.Button.onClick.AddListener(CloseDeleteDialog);

            _dialogBackdrop.gameObject.SetActive(false);
        }

        public override void Show()
        {
            for (int i = 0; i < SaveSlots.SlotCount; i++)
            {
                int slot = i + 1;
                bool exists = SaveSlots.HasSave(slot);
                _statuses[i].text = exists ? SaveSlots.GetTitle(slot) : Localization.Get(LanguageLines.NewGameStatus);
                _statuses[i].color = MenuTheme.MainMenuButtonText;
                _deleteButtons[i].Root.gameObject.SetActive(exists);
            }
        }

        public override void Hide()
        {
            CloseDeleteDialog();
        }

        public override void OnEscape()
        {
            if (_dialogBackdrop != null && _dialogBackdrop.gameObject.activeSelf)
            {
                CloseDeleteDialog();
                return;
            }

            base.OnEscape();
        }

        void AskDelete(int slot)
        {
            _pendingSlot = slot;
            _dialogMessage.text = Localization.Get(LanguageLines.DeleteConfirmation, slot) + "\n" +
                                   Localization.Get(LanguageLines.DeleteIrreversible);
            _dialogBackdrop.gameObject.SetActive(true);

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(_cancelDelete.Root.gameObject);
            }
        }

        void CloseDeleteDialog()
        {
            if (_dialogBackdrop == null || !_dialogBackdrop.gameObject.activeSelf)
            {
                _pendingSlot = -1;
                return;
            }

            int slot = _pendingSlot;
            _pendingSlot = -1;
            _dialogBackdrop.gameObject.SetActive(false);

            if (EventSystem.current != null && slot >= 1 && slot <= SaveSlots.SlotCount)
            {
                EventSystem.current.SetSelectedGameObject(_slots[slot - 1].Root.gameObject);
            }
        }

        void ConfirmDelete()
        {
            int slot = _pendingSlot;
            if (slot < 1)
            {
                CloseDeleteDialog();
                return;
            }

            SaveSlots.Delete(slot);
            CloseDeleteDialog();
            Show();
            Toast.Show(Root, Localization.Get(LanguageLines.SaveDeleted, slot));
        }

        static void ApplyMainMenuButtonStyle(RectTransform buttonRoot, Color? textColor = null)
        {
            var button = buttonRoot.GetComponent<Button>();
            var label = buttonRoot.Find("Label").GetComponent<TextMeshProUGUI>();
            label.font = MenuTheme.MainMenuButtonFont;
            label.color = textColor ?? MenuTheme.MainMenuButtonText;
            buttonRoot.Find("Background").GetComponent<Image>().color = MenuTheme.MainMenuButtonTint;
            if (button != null)
            {
                button.transition = Selectable.Transition.None;
            }
        }

        void StartGame(int slot)
        {
            SaveSlots.StartSlot(slot);

            if (Application.CanStreamedLevelBeLoaded(GameSceneName))
            {
                SceneManager.LoadScene(GameSceneName);
            }
            else
            {
                Toast.Show(Root, Localization.Get(LanguageLines.SceneMissing, GameSceneName));
            }
        }
    }
}
