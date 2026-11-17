using UnityEngine;

namespace QuestMenu.UI
{
    /// <summary>
    /// Процедурные спрайты (скруглённые плашки, круглый ползунок, градиент фона).
    /// Если в Assets/Resources/UI лежат свои картинки, они используются вместо процедурных:
    /// Button, SaveResetButtons, SwitchToLeft, SwitchToRight, SettingsBackground, MainMenuBackground.
    /// </summary>
    public static class UISprites
    {
        static Sprite _rounded;
        static Sprite _circle;

        /// <summary>Картинка обычной кнопки: Assets/Resources/UI/Button.png (или null).</summary>
        public static Sprite ButtonArt
        {
            get { return Resources.Load<Sprite>("UI/Button"); }
        }

        /// <summary>Картинка кнопок «Сохранить», «Сбросить», «Назад»: Assets/Resources/UI/SaveResetButtons.png (или null).</summary>
        public static Sprite SaveResetArt
        {
            get { return Resources.Load<Sprite>("UI/SaveResetButtons"); }
        }

        /// <summary>Картинка кнопки переключения влево: Assets/Resources/UI/SwitchToLeft.png (или null).</summary>
        public static Sprite SwitchLeftArt
        {
            get { return Resources.Load<Sprite>("UI/SwitchToLeft"); }
        }

        /// <summary>Картинка кнопки переключения вправо: Assets/Resources/UI/SwitchToRight.png (или null).</summary>
        public static Sprite SwitchRightArt
        {
            get { return Resources.Load<Sprite>("UI/SwitchToRight"); }
        }

        /// <summary>Фон окна настроек: Assets/Resources/UI/SettingsBackground.png (или null).</summary>
        public static Sprite SettingsBackground
        {
            get { return Resources.Load<Sprite>("UI/SettingsBackground"); }
        }

        /// <summary>Фон главного экрана: Assets/Resources/UI/MainMenuBackground.png (или null).</summary>
        public static Sprite MainMenuBackground
        {
            get { return Resources.Load<Sprite>("UI/MainMenuBackground"); }
        }

        /// <summary>Фон экрана выбора сохранения: Assets/Resources/UI/SaveMenuBackground.png (или null).</summary>
        public static Sprite SaveMenuBackground
        {
            get { return Resources.Load<Sprite>("UI/SaveMenuBackground"); }
        }

        /// <summary>Фон подтверждения удаления сохранения.</summary>
        public static Sprite ConfirmDeleteSaveBackground
        {
            get { return Resources.Load<Sprite>("UI/ConfirmMenuForDeleteSave"); }
        }

        public static Sprite Rounded
        {
            get
            {
                if (_rounded == null)
                {
                    _rounded = CreateRounded("UI_Rounded", 64, 18);
                }
                return _rounded;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (_circle == null)
                {
                    _circle = CreateRounded("UI_Circle", 96, 48);
                }
                return _circle;
            }
        }

        static Sprite CreateRounded(string name, int size, int radius)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = name + "_Tex";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            float inner = half - radius;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f - half;
                    float py = y + 0.5f - half;
                    float dx = Mathf.Max(Mathf.Abs(px) - inner, 0f);
                    float dy = Mathf.Max(Mathf.Abs(py) - inner, 0f);
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            texture.hideFlags = HideFlags.HideAndDontSave;

            bool sliceable = radius * 2 < size;
            var border = sliceable ? new Vector4(radius, radius, radius, radius) : Vector4.zero;
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        public static Sprite CreateVerticalGradient(string name, Color top, Color bottom, int height = 256)
        {
            var texture = new Texture2D(1, height, TextureFormat.RGBA32, false);
            texture.name = name + "_Tex";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            for (int y = 0; y < height; y++)
            {
                float t = height <= 1 ? 1f : (float)y / (height - 1);
                texture.SetPixel(0, y, Color.Lerp(bottom, top, t));
            }

            texture.Apply();
            texture.hideFlags = HideFlags.HideAndDontSave;

            var sprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
