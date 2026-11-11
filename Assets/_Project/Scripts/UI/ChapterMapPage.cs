using UnityEngine;
using UnityEngine.UI;

namespace YBR.UI
{
    /// <summary>Scene-local references that travel with the on-demand map prefab in a split Web build.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class ChapterMapPage : MonoBehaviour
    {
        public const string Address = "ChapterMap";

        [SerializeField] internal ChapterNode[] m_Nodes;
        [SerializeField] internal CanvasGroup m_Info;
        [SerializeField] internal LocalizedTMP m_ChapterNumber;
        [SerializeField] internal LocalizedTMP m_ChapterName;
        [SerializeField] internal LocalizedTMP m_ChapterLine;
        [SerializeField] internal Button m_Go;
        [SerializeField] internal LocalizedTMP m_GoLabel;
        [SerializeField] internal ChoiceLettering m_ChapterNumberLettering;
        [SerializeField] internal ChoiceLettering m_ChapterNameLettering;
        [SerializeField] internal ChoiceLettering m_GoLettering;
        [SerializeField] internal Button m_MapBack;
        [SerializeField] internal Button m_MapSettings;
    }
}
