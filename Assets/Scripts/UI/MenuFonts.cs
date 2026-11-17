using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace QuestMenu.UI
{
    /// <summary>
    /// Подбирает шрифты для интерфейса.
    /// Для группы (кнопки, ползунки, текст) порядок такой:
    /// 1) TMP-ассет Resources/UI/Fonts/&lt;ключ&gt; или одноимённый TTF;
    /// 2) явно заданный системный шрифт;
    /// 3) TMP-шрифт по умолчанию.
    /// </summary>
    public static class MenuFonts
    {
        static TMP_FontAsset _font;
        static bool _resolved;
        static readonly Dictionary<string, TMP_FontAsset> GroupFonts = new Dictionary<string, TMP_FontAsset>();

        public static TMP_FontAsset Asset
        {
            get
            {
                if (!_resolved)
                {
                    _resolved = true;
                    _font = Resolve();
                }
                return _font;
            }
        }

        public static TMP_FontAsset Get(string key, string osFontName)
        {
            TMP_FontAsset font;
            if (GroupFonts.TryGetValue(key, out font))
            {
                return font;
            }

            font = Resources.Load<TMP_FontAsset>("UI/Fonts/" + key);
            if (font == null)
            {
                font = CreateFromResources(key);
            }
            if (font == null && !string.IsNullOrEmpty(osFontName))
            {
                font = CreateFromOs(osFontName);
            }
            if (font == null)
            {
                font = Asset;
            }

            GroupFonts[key] = font;
            return font;
        }

        static TMP_FontAsset Resolve()
        {
            var custom = Resources.Load<TMP_FontAsset>("MenuFont");
            if (custom != null)
            {
                return custom;
            }

            try
            {
                var fallback = TMP_Settings.defaultFontAsset;
                if (fallback != null)
                {
                    return fallback;
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("[QuestMenu] TMP Settings недоступны: " + exception.Message);
            }

            Debug.LogError("[QuestMenu] Не удалось найти шрифт. Импортируйте TMP Essential Resources " +
                           "(Window > TextMeshPro > Import TMP Essential Resources) или положите TMP-шрифт в Assets/Resources/MenuFont.asset.");
            return null;
        }

        static TMP_FontAsset CreateFromResources(string key)
        {
            var font = Resources.Load<UnityEngine.Font>("UI/Fonts/" + key);
            if (font == null)
            {
                return null;
            }

            try
            {
                var asset = TMP_FontAsset.CreateFontAsset(font);
                if (asset != null)
                {
                    asset.name = "ResourceFont_" + key;
                }
                return asset;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("[QuestMenu] Не удалось создать TMP-шрифт из \"" + key + "\": " + exception.Message);
                return null;
            }
        }

        static TMP_FontAsset CreateFromOs(string name)
        {
            try
            {
                var osFont = UnityEngine.Font.CreateDynamicFontFromOSFont(name, 64);
                if (osFont == null)
                {
                    return null;
                }

                var asset = TMP_FontAsset.CreateFontAsset(osFont);
                if (asset != null)
                {
                    asset.name = "RuntimeFont_" + name;
                }
                return asset;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("[QuestMenu] Шрифт \"" + name + "\" недоступен: " + exception.Message);
                return null;
            }
        }
    }
}
