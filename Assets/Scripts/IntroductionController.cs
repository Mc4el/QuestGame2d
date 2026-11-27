using System;
using QuestMenu.Services;
using UnityEngine;
using UnityEngine.UI;

namespace QuestMenu
{
    /// <summary>Локализует подсказку вступления и закрывает вступление по клавише.</summary>
    public sealed class IntroductionController : MonoBehaviour
    {
        [SerializeField] Text promptText;
        [SerializeField] Text storyText;

        AudioSource _audioSource;
        static IntroductionController _activeInstance;

        static readonly KeyCode[] SystemKeys =
        {
            KeyCode.Escape,
            KeyCode.Print,
            KeyCode.SysReq,
            KeyCode.Pause,
            KeyCode.ScrollLock,
            KeyCode.Numlock,
            KeyCode.LeftWindows,
            KeyCode.RightWindows,
            KeyCode.Menu,
            KeyCode.LeftAlt,
            KeyCode.RightAlt,
            KeyCode.LeftControl,
            KeyCode.RightControl,
            KeyCode.LeftShift,
            KeyCode.RightShift,
            KeyCode.CapsLock,
            KeyCode.F1,
            KeyCode.F2,
            KeyCode.F3,
            KeyCode.F4,
            KeyCode.F5,
            KeyCode.F6,
            KeyCode.F7,
            KeyCode.F8,
            KeyCode.F9,
            KeyCode.F10,
            KeyCode.F11,
            KeyCode.F12,
            KeyCode.F13,
            KeyCode.F14,
            KeyCode.F15
        };

        static readonly KeyCode[] KeyboardKeys = (KeyCode[])Enum.GetValues(typeof(KeyCode));

        void Awake()
        {
            GameSettings.Load();
            GameSettings.ApplyAudio();
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource != null)
            {
                _audioSource.spatialBlend = 0f;
                _audioSource.loop = true;
                _audioSource.volume = GameSettings.SfxVolume;
            }
        }

        void OnEnable()
        {
            _activeInstance = this;
            Localization.LanguageChanged += RefreshText;
            RefreshText();
            if (_audioSource != null && !_audioSource.isPlaying && _audioSource.clip != null)
            {
                _audioSource.Play();
            }
        }

        void OnDisable()
        {
            Localization.LanguageChanged -= RefreshText;
            if (_audioSource != null)
            {
                _audioSource.Stop();
            }
            if (_activeInstance == this)
            {
                _activeInstance = null;
            }
        }

        public static void SetSoundVolume(float volume)
        {
            if (_activeInstance != null && _activeInstance._audioSource != null)
            {
                _activeInstance._audioSource.volume = Mathf.Clamp01(volume);
            }
        }

        void Update()
        {
            if (HasDismissalKeyDown())
            {
                gameObject.SetActive(false);
                ClueHintController.NotifyIntroductionDismissed();
            }
        }

        void RefreshText()
        {
            if (promptText != null)
            {
                promptText.text = Localization.Get(LanguageLines.IntroductionPrompt);
            }

            if (storyText != null)
            {
                storyText.text = Localization.Get(LanguageLines.IntroductionStory);
            }
        }

        static bool HasDismissalKeyDown()
        {
            if (!Input.anyKeyDown || Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt) ||
                Input.GetKey(KeyCode.LeftWindows) || Input.GetKey(KeyCode.RightWindows))
            {
                return false;
            }

            for (int i = 0; i < KeyboardKeys.Length; i++)
            {
                KeyCode key = KeyboardKeys[i];
                if (IsIgnoredKey(key) && Input.GetKeyDown(key))
                {
                    return false;
                }
            }

            for (int i = 0; i < KeyboardKeys.Length; i++)
            {
                KeyCode key = KeyboardKeys[i];
                if (key != KeyCode.None && !IsIgnoredKey(key) && Input.GetKeyDown(key))
                {
                    return true;
                }
            }

            return false;
        }

        static bool IsIgnoredKey(KeyCode key)
        {
            int keyCode = (int)key;
            if ((keyCode >= (int)KeyCode.Mouse0 && keyCode <= (int)KeyCode.Mouse6) ||
                (keyCode >= (int)KeyCode.JoystickButton0 && keyCode <= (int)KeyCode.Joystick8Button19))
            {
                return true;
            }

            for (int i = 0; i < SystemKeys.Length; i++)
            {
                if (key == SystemKeys[i])
                {
                    return true;
                }
            }

            return false;
        }
    }
}
