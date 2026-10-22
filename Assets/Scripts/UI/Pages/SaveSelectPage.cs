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
            AddHeader("ВЫБОР СОХРАНЕНИЯ");

            var subtitle = UIFactory.CreateText(Root, "Subtitle",
                "Каждый слот хранит отдельное прохождение", 24f, MenuTheme.TextMuted, TextAlignmentOptions.Center);
            UIFactory.Place(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -140f), new Vector2(900f, 40f));

            var column = UIFactory.CreateRect("Slots", Root);
            UIFactory.Place(column, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -20f), new Vector2(720f, 344f));
            UIFactory.AddVerticalLayout(column, 16f, null, TextAnchor.MiddleCenter);

            for (int i = 0; i < SaveSlots.SlotCount; i++)
            {
                BuildSlot(column, i + 1);
            }

            BuildDeleteDialog();
            DefaultSelectable = _slots[0].Button;
        }

        void BuildSlot(Transform parent, int slotNumber)
        {
            var button = UIFactory.CreateButton(parent, "Slot" + slotNumber, string.Empty, 30f, false);
            var layout = button.Root.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 104f;
            layout.minHeight = 104f;

            var stripe = UIFactory.CreateImage(button.Root, "Stripe", UISprites.Rounded, MenuTheme.Accent, true);
            UIFactory.Place(stripe.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(18f, 0f), new Vector2(6f, 56f));

            var title = UIFactory.CreateText(button.Root, "Title", "СЛОТ " + slotNumber, 28f, MenuTheme.TextPrimary,
                TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UIFactory.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(44f, -20f), new Vector2(400f, 36f));

            var status = UIFactory.CreateText(button.Root, "Status", string.Empty, 22f, MenuTheme.TextMuted,
                TextAlignmentOptions.MidlineLeft);
            UIFactory.Place(status.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(44f, 20f), new Vector2(430f, 30f));

            var arrow = UIFactory.CreateText(button.Root, "Arrow", "›", 44f, MenuTheme.Accent, TextAlignmentOptions.Center);
            UIFactory.Place(arrow.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-26f, 0f), new Vector2(40f, 56f));

            int slot = slotNumber;

            var delete = UIFactory.CreateButton(button.Root, "Delete", "УДАЛИТЬ", 20f, false);
            UIFactory.Place(delete.Root, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-84f, 0f), new Vector2(150f, 40f));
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

            var panel = UIFactory.CreateImage(_dialogBackdrop.rectTransform, "Panel", UISprites.Rounded,
                MenuTheme.Panel, true);
            UIFactory.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(660f, 300f));

            _dialogMessage = UIFactory.CreateText(panel.rectTransform, "Message", string.Empty, 28f,
                MenuTheme.TextPrimary, TextAlignmentOptions.Center);
            UIFactory.Place(_dialogMessage.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -46f), new Vector2(580f, 120f));

            _confirmDelete = UIFactory.CreateButton(panel.rectTransform, "ConfirmDelete", "УДАЛИТЬ", 24f, false);
            UIFactory.Place(_confirmDelete.Root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-130f, 46f), new Vector2(240f, 54f));
            _confirmDelete.Label.color = MenuTheme.Danger;
            _confirmDelete.Button.onClick.AddListener(ConfirmDelete);

            _cancelDelete = UIFactory.CreateButton(panel.rectTransform, "CancelDelete", "ОТМЕНА", 24f, true);
            UIFactory.Place(_cancelDelete.Root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(130f, 46f), new Vector2(240f, 54f));
            _cancelDelete.Button.onClick.AddListener(CloseDeleteDialog);

            _dialogBackdrop.gameObject.SetActive(false);
        }

        public override void Show()
        {
            for (int i = 0; i < SaveSlots.SlotCount; i++)
            {
                int slot = i + 1;
                bool exists = SaveSlots.HasSave(slot);
                _statuses[i].text = exists ? SaveSlots.GetTitle(slot) : "Новая игра — прогресс начнётся с начала";
                _statuses[i].color = exists ? MenuTheme.TextPrimary : MenuTheme.TextMuted;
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
            _dialogMessage.text = "Удалить сохранение из слота " + slot + "?\nЭто действие нельзя отменить.";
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
            Toast.Show(Root, "Сохранение из слота " + slot + " удалено");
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
                Toast.Show(Root, "Сцена «" + GameSceneName + "» не добавлена в Build Settings");
            }
        }
    }
}
