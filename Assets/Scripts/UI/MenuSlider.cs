using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuestMenu.UI
{
    /// <summary>Готовый ползунок настроек (подпись + дорожка + значение в процентах).</summary>
    public sealed class MenuSlider
    {
        public RectTransform Root { get; private set; }
        public Slider Slider { get; private set; }
        public TextMeshProUGUI Label { get; private set; }
        public TextMeshProUGUI ValueLabel { get; private set; }

        public MenuSlider(RectTransform root, Slider slider, TextMeshProUGUI label, TextMeshProUGUI valueLabel)
        {
            Root = root;
            Slider = slider;
            Label = label;
            ValueLabel = valueLabel;
        }

        public void SetValueSilently(float value)
        {
            Slider.SetValueWithoutNotify(Mathf.Clamp01(value));
            UpdateValueLabel();
        }

        public void UpdateValueLabel()
        {
            if (ValueLabel != null)
            {
                ValueLabel.text = Mathf.RoundToInt(Slider.value * 100f) + "%";
            }
        }
    }
}
