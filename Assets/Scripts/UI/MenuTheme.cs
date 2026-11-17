using TMPro;
using UnityEngine;

namespace QuestMenu.UI
{
    /// <summary>
    /// Единая палитра, шрифты и тексты интерфейса.
    /// Меняйте цвета и шрифты здесь — они применяются ко всем экранам.
    /// Шрифт группы: TMP-ассет Assets/Resources/UI/Fonts/&lt;ключ&gt; (Buttons, MainMenuButtons, Sliders, Text),
    /// иначе системный шрифт с указанным именем, иначе шрифт по умолчанию.
    /// </summary>
    public static class MenuTheme
    {
        public const string Version = "v0.1";

        // Системные шрифты Windows по имени (например "Georgia", "Consolas"). null — шрифт по умолчанию.
        public const string ButtonFontName = null;
        public const string MainMenuButtonFontName = null;
        public const string SliderFontName = null;
        public const string TextFontName = null;

        public static readonly Color BackgroundTop = new Color32(0x0F, 0x13, 0x22, 0xFF);
        public static readonly Color BackgroundBottom = new Color32(0x1B, 0x22, 0x3A, 0xFF);

        public static readonly Color Panel = new Color32(0x15, 0x1B, 0x2C, 0xF0);
        public static readonly Color TextPrimary = new Color32(0xEC, 0xF0, 0xFA, 0xFF);
        public static readonly Color TextMuted = new Color32(0x8C, 0x97, 0xB2, 0xFF);
        public static readonly Color Accent = new Color32(0xE8, 0xB4, 0x4C, 0xFF);
        public static readonly Color AccentText = new Color32(0x14, 0x18, 0x26, 0xFF);
        public static readonly Color Danger = new Color32(0xE0, 0x6C, 0x6C, 0xFF);

        // Кнопки. Tint — цвет картинки кнопки (белый = без подкраски); ButtonNormal — цвет плашки без картинки.
        public static readonly Color ButtonNormal = Color.white;
        public static readonly Color ButtonTint = Color.white;
        public static readonly Color ButtonText = new Color32(0xEC, 0xF0, 0xFA, 0xFF);

        // Кнопки главного меню.
        public static readonly Color MainMenuButtonTint = Color.white;
        public static readonly Color MainMenuButtonText = new Color32(0xB0, 0x9E, 0x87, 0xFF);

        // Весь текст окна настроек (заголовки, подписи, значения, кнопки).
        public static readonly Color SettingsText = new Color32(0x00, 0x00, 0x00, 0xFF);

        // Ползунки.
        public static readonly Color SliderTrack = new Color32(0x46, 0x46, 0x46, 0xFF);
        public static readonly Color SliderFill = new Color32(0x00, 0x00, 0x00, 0xFF);
        public static readonly Color SliderHandle = new Color32(0x00, 0x00, 0x00, 0xFF);
        public static readonly Color SliderText = new Color32(0xEC, 0xF0, 0xFA, 0xFF);
        public static readonly Color SliderValue = new Color32(0xE8, 0xB4, 0x4C, 0xFF);

        public static TMP_FontAsset TextFont
        {
            get { return MenuFonts.Get("Text", TextFontName); }
        }

        public static TMP_FontAsset ButtonFont
        {
            get { return MenuFonts.Get("Buttons", ButtonFontName); }
        }

        public static TMP_FontAsset MainMenuButtonFont
        {
            get { return MenuFonts.Get("MainMenuButtons", MainMenuButtonFontName); }
        }

        public static TMP_FontAsset SliderFont
        {
            get { return MenuFonts.Get("Sliders", SliderFontName); }
        }

        public static TMP_FontAsset SettingsFont
        {
            get { return MenuFonts.Get("ButtonsSlidersText", null); }
        }
    }
}
