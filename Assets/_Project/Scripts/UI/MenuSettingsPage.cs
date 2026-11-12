using UnityEngine;

namespace YBR.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class MenuSettingsPage : MonoBehaviour
    {
        public const string Address = "MenuSettingsPage";
        [SerializeField] internal SettingsPanel m_SettingsPanel;
    }
}
