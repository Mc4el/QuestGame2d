using System;
using UnityEngine;

namespace QuestMenu.Services
{
    /// <summary>Три слота сохранений. Пока хранится только факт сохранения и дата.</summary>
    public static class SaveSlots
    {
        public const int SlotCount = 3;

        const string ActiveSlotKey = "questmenu.activeSlot";
        const string ExistsKey = "questmenu.slot{0}.exists";
        const string DateKey = "questmenu.slot{0}.savedAt";
        const string ChapterKey = "questmenu.slot{0}.chapter";

        public static int ActiveSlot { get; private set; }

        static SaveSlots()
        {
            ActiveSlot = Mathf.Clamp(PlayerPrefs.GetInt(ActiveSlotKey, 1), 1, SlotCount);
        }

        public static bool HasSave(int slot)
        {
            return PlayerPrefs.GetInt(string.Format(ExistsKey, slot), 0) == 1;
        }

        public static string GetTitle(int slot)
        {
            if (!HasSave(slot))
            {
                return Localization.Get(LanguageLines.NewGameTitle);
            }

            string chapter = PlayerPrefs.GetString(string.Format(ChapterKey, slot), string.Empty);
            string date = PlayerPrefs.GetString(string.Format(DateKey, slot), string.Empty);

            if (string.IsNullOrEmpty(chapter) && string.IsNullOrEmpty(date))
            {
                return Localization.Get(LanguageLines.SaveTitle);
            }

            string localizedChapter = chapter == "Начало" ? Localization.Get(LanguageLines.BeginningChapter) : chapter;
            if (string.IsNullOrEmpty(date))
            {
                return localizedChapter;
            }
            return string.IsNullOrEmpty(localizedChapter)
                ? Localization.Get(LanguageLines.SavedAt, date)
                : localizedChapter + "  ·  " + date;
        }

        public static void StartSlot(int slot)
        {
            slot = Mathf.Clamp(slot, 1, SlotCount);
            ActiveSlot = slot;
            PlayerPrefs.SetInt(ActiveSlotKey, slot);

            if (!HasSave(slot))
            {
                PlayerPrefs.SetInt(string.Format(ExistsKey, slot), 1);
                PlayerPrefs.SetString(string.Format(DateKey, slot), DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
                PlayerPrefs.SetString(string.Format(ChapterKey, slot), "Начало");
            }

            PlayerPrefs.Save();
        }

        public static void Delete(int slot)
        {
            PlayerPrefs.DeleteKey(string.Format(ExistsKey, slot));
            PlayerPrefs.DeleteKey(string.Format(DateKey, slot));
            PlayerPrefs.DeleteKey(string.Format(ChapterKey, slot));
            PlayerPrefs.Save();
        }
    }
}
