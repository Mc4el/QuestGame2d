using TMPro;
using UnityEngine;

namespace QuestMenu.UI
{
    /// <summary>Переключатель значения стрелками: «‹ 1920 × 1080 ›».</summary>
    public sealed class MenuCycler
    {
        public RectTransform Root { get; private set; }
        public MenuButton PrevButton { get; private set; }
        public MenuButton NextButton { get; private set; }
        public TextMeshProUGUI Label { get; private set; }
        public TextMeshProUGUI ValueLabel { get; private set; }
        public int Index { get; private set; }

        public event System.Action<int> Changed;

        string[] _options = new string[0];

        public MenuCycler(RectTransform root, MenuButton prev, MenuButton next, TextMeshProUGUI label, TextMeshProUGUI valueLabel)
        {
            Root = root;
            Label = label;
            PrevButton = prev;
            NextButton = next;
            ValueLabel = valueLabel;
            if (prev != null)
            {
                prev.Button.onClick.AddListener(() => Step(-1));
            }
            if (next != null)
            {
                next.Button.onClick.AddListener(() => Step(1));
            }
        }

        public int Count
        {
            get { return _options.Length; }
        }

        public void SetOptions(string[] options, int index, bool notify = false)
        {
            _options = options ?? new string[0];
            Index = _options.Length == 0 ? 0 : Mathf.Clamp(index, 0, _options.Length - 1);
            RefreshLabel();
            if (notify)
            {
                Raise();
            }
        }

        public void SetIndex(int index, bool notify = false)
        {
            if (_options.Length == 0)
            {
                return;
            }

            int clamped = Mathf.Clamp(index, 0, _options.Length - 1);
            if (clamped == Index)
            {
                return;
            }

            Index = clamped;
            RefreshLabel();
            if (notify)
            {
                Raise();
            }
        }

        public void Step(int delta)
        {
            if (_options.Length == 0)
            {
                return;
            }

            Index = (Index + delta + _options.Length) % _options.Length;
            RefreshLabel();
            Raise();
        }

        public string Current
        {
            get { return _options.Length == 0 ? string.Empty : _options[Index]; }
        }

        void RefreshLabel()
        {
            if (ValueLabel != null)
            {
                ValueLabel.text = Current;
            }
        }

        void Raise()
        {
            if (Changed != null)
            {
                Changed(Index);
            }
        }
    }
}
