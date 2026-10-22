using QuestMenu.Services;
using UnityEngine;

namespace QuestMenu.UI
{
    /// <summary>Вкладка «Звук»: четыре ползунка громкости.</summary>
    public sealed class AudioSettingsTab : SettingsTab
    {
        MenuSlider _master;
        MenuSlider _music;
        MenuSlider _sfx;
        MenuSlider _ui;

        public AudioSettingsTab(RectTransform parent, RectTransform toastParent) : base(parent, "AudioTab", toastParent)
        {
            AddTitle("ЗВУК");

            _master = AddVolumeSlider("Общая громкость", GameSettings.MasterVolume, GameSettings.SetMasterVolume);
            _music = AddVolumeSlider("Музыка", GameSettings.MusicVolume, GameSettings.SetMusicVolume);
            _sfx = AddVolumeSlider("Эффекты", GameSettings.SfxVolume, GameSettings.SetSfxVolume);
            _ui = AddVolumeSlider("Интерфейс", GameSettings.UiVolume, GameSettings.SetUiVolume);

            AddSpacer(2f);

        }

        MenuSlider AddVolumeSlider(string label, float value, System.Action<float> onChanged)
        {
            var slider = UIFactory.CreateSlider(Root, label);
            slider.SetValueSilently(value);
            slider.Slider.onValueChanged.AddListener(newValue =>
            {
                slider.UpdateValueLabel();
                onChanged(newValue);
            });
            return slider;
        }

        public override void Refresh()
        {
            if (_master == null)
            {
                return;
            }

            _master.SetValueSilently(GameSettings.MasterVolume);
            _music.SetValueSilently(GameSettings.MusicVolume);
            _sfx.SetValueSilently(GameSettings.SfxVolume);
            _ui.SetValueSilently(GameSettings.UiVolume);
        }
    }
}
