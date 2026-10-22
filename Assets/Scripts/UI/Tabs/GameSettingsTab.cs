using UnityEngine;

namespace QuestMenu.UI
{
    /// <summary>Вкладка «Игра» — пока только заглушка.</summary>
    public sealed class GameSettingsTab : SettingsTab
    {
        public GameSettingsTab(RectTransform parent, RectTransform toastParent) : base(parent, "GameTab", toastParent)
        {
            AddTitle("РАЗДЕЛ В РАЗРАБОТКЕ");
        }
    }
}