using UnityEngine;
using YBR.Core;

namespace YBR.UI
{
    /// <summary>A label whose string-table key is fixed in the scene (menu buttons, row names).</summary>
    [RequireComponent(typeof(LocalizedTMP))]
    public class StaticLabel : MonoBehaviour
    {
        [SerializeField] string m_Table = Loc.UI;
        [SerializeField] string m_Key;

        public void Configure(string table, string key)
        {
            m_Table = table;
            m_Key = key;
        }

        void Start()
        {
            if (!string.IsNullOrEmpty(m_Key))
                GetComponent<LocalizedTMP>().Set(Loc.Get(m_Table, m_Key));
        }
    }
}
