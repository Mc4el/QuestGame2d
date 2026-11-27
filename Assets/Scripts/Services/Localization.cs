using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace QuestMenu.Services
{
    /// <summary>Загружает переводы из Resources/Lang/&lt;язык&gt;.txt по номерам строк (с первой строки).</summary>
    public static class Localization
    {
        static readonly Dictionary<string, string[]> Languages = new Dictionary<string, string[]>();
        static string _language = "ru";

        public static event Action LanguageChanged;

        public static string Language
        {
            get { return _language; }
        }

        public static void SetLanguage(string language)
        {
            string normalized = string.Equals(language, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "ru";
            Load(normalized);
            if (_language == normalized)
            {
                return;
            }

            _language = normalized;
            if (LanguageChanged != null)
            {
                LanguageChanged();
            }
        }

        public static string Get(int lineNumber, params object[] arguments)
        {
            string[] lines = Load(_language);
            if (lineNumber < 1 || lineNumber > lines.Length)
            {
                Debug.LogWarning("[QuestMenu] Строка локализации " + lineNumber + " отсутствует в " + _language + ".txt");
                return "[" + lineNumber + "]";
            }

            string result = lines[lineNumber - 1];
            if (arguments != null && arguments.Length > 0)
            {
                try
                {
                    result = string.Format(result, arguments);
                }
                catch (FormatException exception)
                {
                    Debug.LogWarning("[QuestMenu] Ошибка формата строки локализации " + lineNumber + ": " + exception.Message);
                }
            }
            return result;
        }

        static string[] Load(string language)
        {
            string[] lines;
            if (Languages.TryGetValue(language, out lines))
            {
                return lines;
            }

            TextAsset file = Resources.Load<TextAsset>("Lang/" + language);
            if (file == null && language != "ru")
            {
                file = Resources.Load<TextAsset>("Lang/ru");
            }

            if (file == null)
            {
                Debug.LogError("[QuestMenu] Не найден файл Resources/Lang/" + language + ".txt");
                lines = new string[0];
            }
            else
            {
                lines = file.text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
                if (lines.Length > 0 && lines[lines.Length - 1].Length == 0)
                {
                    Array.Resize(ref lines, lines.Length - 1);
                }
            }

            Languages[language] = lines;
            return lines;
        }
    }

    /// <summary>Обновляет привязанную надпись при смене языка.</summary>
    public sealed class LocalizedText : MonoBehaviour
    {
        TextMeshProUGUI _text;
        int _lineNumber;
        object[] _arguments;

        public static void Bind(TextMeshProUGUI text, int lineNumber, params object[] arguments)
        {
            var localized = text.GetComponent<LocalizedText>();
            if (localized == null)
            {
                localized = text.gameObject.AddComponent<LocalizedText>();
            }
            localized._text = text;
            localized._lineNumber = lineNumber;
            localized._arguments = arguments;
            localized.Refresh();
        }

        void OnEnable()
        {
            Localization.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            Localization.LanguageChanged -= Refresh;
        }

        void Refresh()
        {
            if (_text != null && _lineNumber > 0)
            {
                _text.text = Localization.Get(_lineNumber, _arguments);
            }
        }
    }

    /// <summary>Стабильные номера строк в файлах Lang/ru.txt и Lang/en.txt (нумерация с 1).</summary>
    public static class LanguageLines
    {
        public const int Play = 1;
        public const int Settings = 2;
        public const int Quit = 3;
        public const int MainMenuHint = 4;
        public const int Version = 5;
        public const int SavesTitle = 6;
        public const int SavesSubtitle = 7;
        public const int Back = 8;
        public const int SettingsTitle = 9;
        public const int SoundSection = 10;
        public const int MasterVolume = 11;
        public const int Music = 12;
        public const int Effects = 13;
        public const int Interface = 14;
        public const int ScreenSection = 15;
        public const int Resolution = 16;
        public const int ScreenMode = 17;
        public const int Fullscreen = 18;
        public const int Windowed = 19;
        public const int GameSection = 20;
        public const int GameLanguage = 21;
        public const int Russian = 22;
        public const int English = 23;
        public const int SaveSettings = 24;
        public const int ResetSettings = 25;
        public const int SettingsSaved = 26;
        public const int Delete = 27;
        public const int Cancel = 28;
        public const int SlotTitle = 29;
        public const int NewGameStatus = 30;
        public const int DeleteConfirmation = 31;
        public const int DeleteIrreversible = 32;
        public const int SaveDeleted = 33;
        public const int SceneMissing = 34;
        public const int PlaceholderTitle = 35;
        public const int ActiveSlot = 36;
        public const int PlaceholderNote = 37;
        public const int BackToMenu = 38;
        public const int NewGameTitle = 39;
        public const int SaveTitle = 40;
        public const int SavedAt = 41;
        public const int BeginningChapter = 42;
        public const int MusicCreditsTitle = 43;
        public const int VibingOverVenusCredits = 44;
        public const int CreditsLicense = 45;
        public const int IntroductionPrompt = 46;
        public const int IntroductionStory = 47;
        public const int ResumeGame = 48;
        public const int PauseSave = 49;
        public const int PauseLoad = 50;
        public const int ExitToMenu = 51;
        public const int ExitGame = 52;
        public const int LockDescription = 53;
        public const int InsertItemPrompt = 54;
        public const int UseItem = 55;
        public const int SaveCompleted = 56;
        public const int SaveSlotTitle = 57;
        public const int NoSavesInSlot = 58;
        public const int DeadEngineerDialogue = 59;
        public const int DeadEngineerClueTitle = 60;
        public const int EngineerSchemeClueTitle = 61;
        public const int SpannerBloodDialogue = 62;
        public const int WatchDialogue = 63;
        public const int SpannerBloodClueTitle = 64;
        public const int DeadEngineerCardBack = 65;
        public const int SpannerCardBack = 66;
        public const int SchemeCardBack = 67;
        public const int MovementHint = 68;
        public const int BoardHint = 69;
        public const int ClueSynthesisDialogue = 70;
        public const int BoardConclusionDialogue = 71;
        public const int CriticalPressureGaugeDialogue = 72;
        public const int ValveStuckDialogue = 73;
        public const int PressureNormalDialogue = 74;
        public const int HatchClosedDialogue = 75;
        public const int ToxicChemicalSuppliersTitle = 76;
        public const int MaskedPersonPhotographTitle = 77;
        public const int ToxicChemicalSuppliersCardBack = 78;
        public const int MaskedPersonPhotographCardBack = 79;
        public const int ThreateningLetterTitle = 80;
        public const int ThreateningLetterCardBack = 81;
        public const int EncryptedDiaryTitle = 82;
        public const int EncryptedDiaryCardBack = 83;
        public const int DeathScreenTitle = 84;
        public const int DevelopmentPlaceholder = 85;
    }
}
