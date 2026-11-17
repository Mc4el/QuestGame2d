using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuestMenu.UI
{
    /// <summary>Создание элементов интерфейса кодом (без префабов и сцен).</summary>
    public static class UIFactory
    {
        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.localScale = Vector3.one;
            return rt;
        }

        public static void Stretch(RectTransform rt, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        public static Image CreateImage(Transform parent, string name, Sprite sprite, Color color, bool sliced = false)
        {
            var rt = CreateRect(name, parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (sliced && sprite != null)
            {
                image.type = Image.Type.Sliced;
            }
            return image;
        }

        /// <summary>Текстовый блок. Шрифт по умолчанию — MenuTheme.TextFont.</summary>
        public static TextMeshProUGUI CreateText(Transform parent, string name, string content, float size, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal,
            TMP_FontAsset font = null)
        {
            var rt = CreateRect(name, parent);
            var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = content;
            text.font = font != null ? font : MenuTheme.TextFont;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = style;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>
        /// Кнопка с фоном-картинкой. Если art не задан, берётся UI/Button; без картинки — плашка из MenuTheme.ButtonNormal.
        /// Цвет при наведении не меняется.
        /// </summary>
        public static MenuButton CreateButton(Transform parent, string name, string label, float fontSize = 30f, Sprite art = null)
        {
            var root = CreateRect(name, parent);
            var button = root.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;

            var sprite = art != null ? art : UISprites.ButtonArt;
            var background = CreateImage(root, "Background", sprite != null ? sprite : UISprites.Rounded,
                sprite != null ? MenuTheme.ButtonTint : MenuTheme.ButtonNormal, true);
            background.raycastTarget = true;
            Stretch(background.rectTransform);

            var text = CreateText(root, "Label", label, fontSize, MenuTheme.ButtonText,
                TextAlignmentOptions.Center, FontStyles.Bold, MenuTheme.ButtonFont);
            Stretch(text.rectTransform, 16f, 4f, 16f, 4f);

            button.targetGraphic = background;

            var menuButton = new MenuButton(root, button, background, text);

            root.gameObject.AddComponent<MenuButtonFx>();
            button.onClick.AddListener(menuButton.PlayClickSound);
            return menuButton;
        }

        public static MenuSlider CreateSlider(Transform parent, string label, float height = 74f)
        {
            var root = CreateRect("Slider_" + label, parent);
            AddLayoutHeight(root, height);

            var labelText = CreateText(root, "Label", label, 26f, MenuTheme.SliderText, TextAlignmentOptions.MidlineLeft,
                FontStyles.Normal, MenuTheme.SliderFont);
            var labelRect = labelText.rectTransform;
            labelRect.anchorMin = new Vector2(0f, 1f);
            labelRect.anchorMax = new Vector2(1f, 1f);
            labelRect.pivot = new Vector2(0.5f, 1f);
            labelRect.offsetMin = new Vector2(4f, -36f);
            labelRect.offsetMax = new Vector2(-120f, 0f);

            var valueText = CreateText(root, "Value", "100%", 24f, MenuTheme.SliderValue, TextAlignmentOptions.MidlineRight,
                FontStyles.Normal, MenuTheme.SliderFont);
            var valueRect = valueText.rectTransform;
            valueRect.anchorMin = new Vector2(1f, 1f);
            valueRect.anchorMax = new Vector2(1f, 1f);
            valueRect.pivot = new Vector2(1f, 1f);
            valueRect.anchoredPosition = new Vector2(-4f, 0f);
            valueRect.sizeDelta = new Vector2(120f, 36f);

            var sliderRect = CreateRect("Slider", root);
            sliderRect.anchorMin = new Vector2(0f, 0f);
            sliderRect.anchorMax = new Vector2(1f, 0f);
            sliderRect.pivot = new Vector2(0.5f, 0f);
            sliderRect.offsetMin = new Vector2(8f, 8f);
            sliderRect.offsetMax = new Vector2(-8f, 38f);

            var slider = sliderRect.gameObject.AddComponent<Slider>();
            slider.transition = Selectable.Transition.None;
            slider.direction = Slider.Direction.LeftToRight;

            var track = CreateImage(sliderRect, "Background", UISprites.Rounded, MenuTheme.SliderTrack, true);
            var trackRect = track.rectTransform;
            trackRect.anchorMin = new Vector2(0f, 0.5f);
            trackRect.anchorMax = new Vector2(1f, 0.5f);
            trackRect.pivot = new Vector2(0.5f, 0.5f);
            trackRect.sizeDelta = new Vector2(0f, 10f);
            track.raycastTarget = true;

            var fillArea = CreateRect("Fill Area", sliderRect);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.pivot = new Vector2(0.5f, 0.5f);
            fillArea.sizeDelta = new Vector2(-4f, 10f);

            var fill = CreateImage(fillArea, "Fill", UISprites.Rounded, MenuTheme.SliderFill, true);
            Stretch(fill.rectTransform);

            var handleArea = CreateRect("Handle Slide Area", sliderRect);
            handleArea.anchorMin = new Vector2(0f, 0.5f);
            handleArea.anchorMax = new Vector2(1f, 0.5f);
            handleArea.pivot = new Vector2(0.5f, 0.5f);
            handleArea.sizeDelta = new Vector2(-24f, 24f);

            var handle = CreateImage(handleArea, "Handle", UISprites.Circle, MenuTheme.SliderHandle);
            var handleRect = handle.rectTransform;
            handleRect.anchorMin = new Vector2(0f, 0f);
            handleRect.anchorMax = new Vector2(0f, 1f);
            handleRect.pivot = new Vector2(0.5f, 0.5f);
            handleRect.sizeDelta = new Vector2(24f, 0f);
            handleRect.anchoredPosition = Vector2.zero;
            handle.raycastTarget = true;

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handleRect;
            slider.targetGraphic = handle;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.5f;

            return new MenuSlider(root, slider, labelText, valueText);
        }

        /// <summary>
        /// Переключатель «‹ значение ›». Стрелки — картинки left/right (SwitchToLeft/SwitchToRight);
        /// без картинок используются символы и UI/Button.
        /// </summary>
        public static MenuCycler CreateCycler(Transform parent, string label, string[] options, int startIndex,
            Sprite left = null, Sprite right = null)
        {
            var root = CreateRect("Cycler_" + label, parent);
            AddLayoutHeight(root, 66f);

            var labelText = CreateText(root, "Label", label, 26f, MenuTheme.SliderText, TextAlignmentOptions.MidlineLeft,
                FontStyles.Normal, MenuTheme.SliderFont);
            Place(labelText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(420f, 46f));

            var controls = CreateRect("Controls", root);
            Place(controls, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-4f, 0f), new Vector2(440f, 58f));

            var prev = CreateButton(controls, "Prev", left != null ? string.Empty : "‹", 36f, left);
            Place(prev.Root, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(50f, 50f));

            var next = CreateButton(controls, "Next", right != null ? string.Empty : "›", 36f, right);
            Place(next.Root, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(50f, 50f));

            var value = CreateText(controls, "Value", string.Empty, 26f, MenuTheme.SliderText, TextAlignmentOptions.Center,
                FontStyles.Normal, MenuTheme.SliderFont);
            Place(value.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(330f, 46f));

            var cycler = new MenuCycler(root, prev, next, labelText, value);
            cycler.SetOptions(options, startIndex);
            return cycler;
        }

        public static RectTransform CreateRow(Transform parent, string name, float height)
        {
            var row = CreateRect(name, parent);
            AddLayoutHeight(row, height);
            return row;
        }

        public static LayoutElement AddLayoutHeight(RectTransform rt, float height)
        {
            var element = rt.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
            return element;
        }

        public static VerticalLayoutGroup AddVerticalLayout(RectTransform rt, float spacing, RectOffset padding = null,
            TextAnchor alignment = TextAnchor.UpperLeft)
        {
            var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding ?? new RectOffset(0, 0, 0, 0);
            layout.childAlignment = alignment;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return layout;
        }

        public static HorizontalLayoutGroup AddHorizontalLayout(RectTransform rt, float spacing,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = alignment;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return layout;
        }
    }
}
