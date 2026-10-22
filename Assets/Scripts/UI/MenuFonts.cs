using TMPro;
using UnityEngine;

namespace QuestMenu.UI
{
    /// <summary>
    /// Подбирает шрифт для интерфейса.
    /// 1) Ассет Resources/MenuFont (если положить свой TMP-шрифт);
    /// 2) системный шрифт Windows с поддержкой кириллицы (Segoe UI / Arial / ...);
    /// 3) стандартный шрифт TextMeshPro.
    /// </summary>
    public static class MenuFonts
    {
        static TMP_FontAsset _font;
        static bool _resolved;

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

        static TMP_FontAsset Resolve()
        {
            var custom = Resources.Load<TMP_FontAsset>("MenuFont");
            if (custom != null)
            {
                return custom;
            }

            string[] candidates = { "Segoe UI", "Arial", "Tahoma", "Verdana", "Liberation Sans", "DejaVu Sans" };
            for (int i = 0; i < candidates.Length; i++)
            {
                try
                {
                    var osFont = UnityEngine.Font.CreateDynamicFontFromOSFont(candidates[i], 64);
                    if (osFont == null)
                    {
                        continue;
                    }

                    var asset = TMP_FontAsset.CreateFontAsset(osFont);
                    if (asset != null)
                    {
                        asset.name = "RuntimeFont_" + candidates[i];
                        return asset;
                    }
                }
                catch (System.Exception exception)
                {
                    Debug.LogWarning("[QuestMenu] Шрифт \"" + candidates[i] + "\" недоступен: " + exception.Message);
                }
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
    }
}
