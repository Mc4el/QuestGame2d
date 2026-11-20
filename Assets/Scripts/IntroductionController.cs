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
            KeyCode.F12
        };

        static readonly KeyCode[] KeyboardKeys = (KeyCode[])Enum.GetValues(typeof(KeyCode));

        void Awake()
        {
            GameSettings.Load();
        }

        void OnEnable()
        {
            Localization.LanguageChanged += RefreshText;
            RefreshText();
        }

        void OnDisable()
        {
            Localization.LanguageChanged -= RefreshText;
        }

        void Update()
        {
            if (HasDismissalKeyDown())
            {
                gameObject.SetActive(false);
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
            if (!Input.anyKeyDown || Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt))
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
