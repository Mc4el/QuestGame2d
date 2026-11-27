using System;
using UnityEngine;

namespace QuestMenu.Services
{
    [Serializable]
    public sealed class GameSaveData
    {
        public int version = 1;
        public string savedAt;
        public float playerX;
        public float playerY;
        public bool carUnlocked;
        public bool keyCollected;
        public bool doorUnlocked;
        public bool watchExamined;
        public bool deadEngineerInteracted;
        public bool spannerInteracted;
        public bool clueSynthesisDialogueShown;
        public bool boardConclusionDialogueShown;
        public bool criticalPressureGaugeExamined;
        public bool valveLubricated;
        public bool valveCompleted;
        public float valveRotationProgress;
        public bool transitioned;
        public int locationIndex;
        public bool thirdLocationUnlocked;
        public bool poisonTimerActive;
        public float poisonTimeRemaining;
        public string sceneName;
        public float leftBarrierX;
        public float rightBarrierX;
        public bool leftBarrierActive;
        public bool rightBarrierActive;
        public bool backgroundActive;
        public bool interactiveObjectsActive;
        public bool rightDoorActive;
        public bool leftDoorActive;
        public int keyInventorySlot = -1;
        public string[] inventoryItems;
        public int[] boardInventoryCards;
        public BoardCardSave[] boardCards;
        public BoardThreadSave[] boardThreads;
        public SceneObjectSave[] sceneObjects;
    }

    [Serializable]
    public sealed class SceneObjectSave
    {
        public string path;
        public bool active;
        public float x;
        public float y;
        public float z;
    }

    [Serializable]
    public sealed class BoardCardSave
    {
        public int cardNumber;
        public bool flipped;
        public float x;
        public float y;
        public float z;
    }

    [Serializable]
    public sealed class BoardThreadSave
    {
        public int firstCardNumber;
        public int secondCardNumber;
        public float threadWidth;
    }

    /// <summary>Три слота сохранений с игровыми данными и метаданными.</summary>
    public static class SaveSlots
    {
        public const int SlotCount = 3;
        const string PendingLoadKey = "questmenu.pendingLoadSlot";
        const string PendingSaveIndexKey = "questmenu.pendingSaveIndex";

        const string ActiveSlotKey = "questmenu.activeSlot";
        const string ExistsKey = "questmenu.slot{0}.exists";
        const string DateKey = "questmenu.slot{0}.savedAt";
        const string ChapterKey = "questmenu.slot{0}.chapter";
        const string DataKey = "questmenu.slot{0}.data";
        const string SaveCountKey = "questmenu.slot{0}.saveCount";
        const string SnapshotDataKey = "questmenu.slot{0}.save{1}.data";
        const string SnapshotDateKey = "questmenu.slot{0}.save{1}.savedAt";

        public static int ActiveSlot { get; private set; }

        static SaveSlots()
        {
            ActiveSlot = Mathf.Clamp(PlayerPrefs.GetInt(ActiveSlotKey, 1), 1, SlotCount);
        }

        public static bool HasSave(int slot)
        {
            return slot >= 1 && slot <= SlotCount &&
                   (PlayerPrefs.GetInt(string.Format(ExistsKey, slot), 0) == 1 || GetSaveCount(slot) > 0);
        }

        public static int GetSaveCount(int slot)
        {
            if (slot < 1 || slot > SlotCount) return 0;
            int count = Mathf.Max(0, PlayerPrefs.GetInt(string.Format(SaveCountKey, slot), 0));
            if (count == 0 && PlayerPrefs.HasKey(string.Format(DataKey, slot))) return 1;
            return count;
        }

        public static string GetSaveDate(int slot, int saveIndex)
        {
            if (slot < 1 || slot > SlotCount || saveIndex < 1 || saveIndex > GetSaveCount(slot))
                return string.Empty;
            if (PlayerPrefs.HasKey(string.Format(SnapshotDateKey, slot, saveIndex)))
                return PlayerPrefs.GetString(string.Format(SnapshotDateKey, slot, saveIndex), string.Empty);
            return saveIndex == 1 ? PlayerPrefs.GetString(string.Format(DateKey, slot), string.Empty) : string.Empty;
        }

        public static string GetSaveTitle(int slot, int saveIndex)
        {
            string title = Localization.Get(LanguageLines.SaveSlotTitle, saveIndex);
            string date = GetSaveDate(slot, saveIndex);
            return string.IsNullOrEmpty(date) ? title : title + "  ·  " + date;
        }

        public static string GetTitle(int slot)
        {
            if (!HasSave(slot))
            {
                return Localization.Get(LanguageLines.NewGameTitle);
            }

            int saveCount = GetSaveCount(slot);
            if (saveCount > 0) return GetSaveTitle(slot, saveCount);
            return Localization.Get(LanguageLines.NewGameTitle);
        }

        public static void SetPendingLoad(int slot)
        {
            SetPendingLoad(slot, GetSaveCount(slot));
        }

        public static void SetPendingLoad(int slot, int saveIndex)
        {
            slot = Mathf.Clamp(slot, 1, SlotCount);
            saveIndex = Mathf.Clamp(saveIndex, 1, Mathf.Max(1, GetSaveCount(slot)));
            PlayerPrefs.SetInt(PendingLoadKey, slot);
            PlayerPrefs.SetInt(PendingSaveIndexKey, saveIndex);
            SetActiveSlot(slot);
        }

        public static int ConsumePendingSaveIndex()
        {
            int saveIndex = PlayerPrefs.GetInt(PendingSaveIndexKey, 0);
            PlayerPrefs.DeleteKey(PendingSaveIndexKey);
            PlayerPrefs.Save();
            return saveIndex;
        }

        public static int ConsumePendingLoad()
        {
            int slot = PlayerPrefs.GetInt(PendingLoadKey, 0);
            PlayerPrefs.DeleteKey(PendingLoadKey);
            PlayerPrefs.Save();
            return slot >= 1 && slot <= SlotCount ? slot : 0;
        }

        public static void SetActiveSlot(int slot)
        {
            ActiveSlot = Mathf.Clamp(slot, 1, SlotCount);
            PlayerPrefs.SetInt(ActiveSlotKey, ActiveSlot);
            PlayerPrefs.Save();
        }

        public static void StartSlot(int slot)
        {
            slot = Mathf.Clamp(slot, 1, SlotCount);
            SetActiveSlot(slot);
            PlayerPrefs.DeleteKey(PendingLoadKey);
            PlayerPrefs.DeleteKey(PendingSaveIndexKey);

            int saveCount = GetSaveCount(slot);
            if (saveCount > 0)
            {
                SetPendingLoad(slot, saveCount);
            }
            else
            {
                PlayerPrefs.SetInt(string.Format(ExistsKey, slot), 1);
                PlayerPrefs.Save();
            }
        }

        public static bool HasGameData(int slot)
        {
            return GetSaveCount(slot) > 0;
        }

        public static void SaveGame(int slot, GameSaveData data)
        {
            slot = Mathf.Clamp(slot, 1, SlotCount);
            if (data == null) throw new ArgumentNullException(nameof(data));

            int saveIndex = GetSaveCount(slot) + 1;
            data.savedAt = DateTime.Now.ToString("dd.MM.yyyy HH:mm");
            PlayerPrefs.SetString(string.Format(SnapshotDataKey, slot, saveIndex), JsonUtility.ToJson(data));
            PlayerPrefs.SetString(string.Format(SnapshotDateKey, slot, saveIndex), data.savedAt);
            PlayerPrefs.SetInt(string.Format(SaveCountKey, slot), saveIndex);
            PlayerPrefs.SetInt(string.Format(ExistsKey, slot), 1);
            PlayerPrefs.SetString(string.Format(DateKey, slot), data.savedAt);
            PlayerPrefs.SetString(string.Format(ChapterKey, slot), "Начало");
            PlayerPrefs.Save();
        }

        public static GameSaveData LoadGame(int slot)
        {
            return LoadGame(slot, GetSaveCount(slot));
        }

        public static GameSaveData LoadGame(int slot, int saveIndex)
        {
            if (slot < 1 || slot > SlotCount || saveIndex < 1 || saveIndex > GetSaveCount(slot)) return null;
            string key = string.Format(SnapshotDataKey, slot, saveIndex);
            string json;
            if (PlayerPrefs.HasKey(key))
            {
                json = PlayerPrefs.GetString(key, string.Empty);
            }
            else if (saveIndex == 1)
            {
                json = PlayerPrefs.GetString(string.Format(DataKey, slot), string.Empty);
            }
            else
            {
                return null;
            }
            return string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<GameSaveData>(json);
        }

        public static void Delete(int slot)
        {
            PlayerPrefs.DeleteKey(string.Format(ExistsKey, slot));
            PlayerPrefs.DeleteKey(string.Format(DateKey, slot));
            PlayerPrefs.DeleteKey(string.Format(ChapterKey, slot));
            PlayerPrefs.DeleteKey(string.Format(DataKey, slot));
            int saveCount = GetSaveCount(slot);
            for (int i = 1; i <= saveCount; i++)
            {
                PlayerPrefs.DeleteKey(string.Format(SnapshotDataKey, slot, i));
                PlayerPrefs.DeleteKey(string.Format(SnapshotDateKey, slot, i));
            }
            PlayerPrefs.DeleteKey(string.Format(SaveCountKey, slot));
            PlayerPrefs.Save();
        }
    }
}
