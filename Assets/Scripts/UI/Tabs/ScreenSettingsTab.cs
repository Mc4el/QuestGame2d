using System.Collections.Generic;
using QuestMenu.Services;
using UnityEngine;

namespace QuestMenu.UI
{
    /// <summary>Вкладка «Экран»: разрешение и режим окна.</summary>
    public sealed class ScreenSettingsTab : SettingsTab
    {
        static readonly FullScreenMode[] Modes =
        {
            FullScreenMode.FullScreenWindow,
            FullScreenMode.MaximizedWindow,
            FullScreenMode.Windowed
        };

        static readonly string[] ModeLabels = { "Полноэкранный", "Без рамки", "Оконный" };

        readonly List<Vector2Int> _resolutions = new List<Vector2Int>();
        readonly List<string> _labels = new List<string>();

        MenuCycler _resolutionCycler;
        MenuCycler _modeCycler;

        public ScreenSettingsTab(RectTransform parent, RectTransform toastParent) : base(parent, "ScreenTab", toastParent)
        {
            AddTitle("ЭКРАН");

            BuildResolutionList();
            _resolutionCycler = UIFactory.CreateCycler(Root, "Разрешение", _labels.ToArray(), 0);
            _modeCycler = UIFactory.CreateCycler(Root, "Режим экрана", ModeLabels, 0);

            AddSpacer(6f);

            var row = AddActionsRow();
            var apply = AddActionButton(row, "ПРИМЕНИТЬ", true, 250f);
            var reset = AddActionButton(row, "СБРОСИТЬ", false, 220f);
            apply.Button.onClick.AddListener(Apply);
            reset.Button.onClick.AddListener(ResetToNative);

            AddSpacer(4f); 
            
            Refresh();
        }

        void BuildResolutionList()
        {
            var seen = new HashSet<long>();
            foreach (var resolution in Screen.resolutions)
            {
                long key = (long)resolution.width * 100000L + resolution.height;
                if (seen.Add(key))
                {
                    _resolutions.Add(new Vector2Int(resolution.width, resolution.height));
                }
            }

            if (_resolutions.Count == 0)
            {
                _resolutions.Add(new Vector2Int(1280, 720));
                _resolutions.Add(new Vector2Int(1600, 900));
                _resolutions.Add(new Vector2Int(1920, 1080));
                _resolutions.Add(new Vector2Int(2560, 1440));
            }

            _resolutions.Sort((a, b) => (a.x * a.y).CompareTo(b.x * b.y));

            _labels.Clear();
            for (int i = 0; i < _resolutions.Count; i++)
            {
                _labels.Add(_resolutions[i].x + " × " + _resolutions[i].y);
            }
        }

        int FindClosestIndex(int width, int height)
        {
            int best = 0;
            long bestDiff = long.MaxValue;
            long targetArea = (long)width * height;

            for (int i = 0; i < _resolutions.Count; i++)
            {
                if (_resolutions[i].x == width && _resolutions[i].y == height)
                {
                    return i;
                }

                long diff = System.Math.Abs((long)_resolutions[i].x * _resolutions[i].y - targetArea);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    best = i;
                }
            }

            return best;
        }

        public override void Refresh()
        {
            if (_resolutionCycler == null)
            {
                return;
            }

            _resolutionCycler.SetIndex(FindClosestIndex(GameSettings.ResolutionWidth, GameSettings.ResolutionHeight));

            int modeIndex = System.Array.IndexOf(Modes, GameSettings.ScreenMode);
            _modeCycler.SetIndex(modeIndex < 0 ? 0 : modeIndex);
        }

        void Apply()
        {
            if (_resolutions.Count == 0)
            {
                return;
            }

            var resolution = _resolutions[_resolutionCycler.Index];
            var mode = Modes[_modeCycler.Index];
            GameSettings.SetResolution(resolution.x, resolution.y, mode);

            Toast.Show(ToastParent, "Экран: " + resolution.x + " × " + resolution.y + ", " + ModeLabels[_modeCycler.Index].ToLower());
        }

        void ResetToNative()
        {
            GameSettings.ResetResolution();
            Refresh();
            Toast.Show(ToastParent, "Восстановлено разрешение монитора");
        }
    }
}
