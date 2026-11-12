using UnityEngine;
using UnityEngine.UI;

namespace YBR.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class MenuAchievementsPage : MonoBehaviour
    {
        public const string Address = "MenuAchievementsPage";
        [SerializeField] internal Button m_AchievementsBack;
        [SerializeField] internal LocalizedTMP m_AchievementCount;
        [SerializeField] internal string[] m_AchievementIds;
        [SerializeField] internal LocalizedTMP[] m_AchievementNames;
        [SerializeField] internal LocalizedTMP[] m_AchievementLines;
        [SerializeField] internal LocalizedTMP[] m_AchievementStates;
        [SerializeField] internal CanvasGroup[] m_AchievementRows;
        [SerializeField] internal CanvasGroup[] m_EmeraldSlots;
        [SerializeField] internal LocalizedTMP[] m_EmeraldStates;
    }
}
