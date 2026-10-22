using TMPro;
using UnityEngine;

namespace QuestMenu.UI
{
    /// <summary>
    /// Единая палитра и тексты интерфейса.
    /// Меняйте цвета и название игры здесь — они применяются ко всем экранам.
    /// </summary>
    public static class MenuTheme
    {
        public const string GameTitle = "пельмени";
        public const string GameSubtitle = "2D-квест";
        public const string Version = "v0.1";

        public static readonly Color BackgroundTop = new Color32(0x0F, 0x13, 0x22, 0xFF);
        public static readonly Color BackgroundBottom = new Color32(0x1B, 0x22, 0x3A, 0xFF);

        public static readonly Color Panel = new Color32(0x15, 0x1B, 0x2C, 0xF0);
        public static readonly Color TextPrimary = new Color32(0xEC, 0xF0, 0xFA, 0xFF);
        public static readonly Color TextMuted = new Color32(0x8C, 0x97, 0xB2, 0xFF);
        public static readonly Color Accent = new Color32(0xE8, 0xB4, 0x4C, 0xFF);
        public static readonly Color AccentText = new Color32(0x14, 0x18, 0x26, 0xFF);
        public static readonly Color Danger = new Color32(0xE0, 0x6C, 0x6C, 0xFF);

        public static readonly Color ButtonNormal = new Color32(0x23, 0x2B, 0x44, 0xFF);
        public static readonly Color ButtonHover = new Color32(0x31, 0x3C, 0x5E, 0xFF);
        public static readonly Color ButtonPressed = new Color32(0x18, 0x1E, 0x31, 0xFF);

        public static readonly Color SliderTrack = new Color32(0x26, 0x2E, 0x47, 0xFF);

        public static TMP_FontAsset Font
        {
            get { return MenuFonts.Asset; }
        }
    }
}
