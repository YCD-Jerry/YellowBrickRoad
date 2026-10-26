using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace YBR.UI
{
    /// <summary>Visible ink feedback for paper buttons, including keyboard focus.</summary>
    public class BookInkFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        bool m_Hovered;
        bool m_Selected;
        public void OnPointerEnter(PointerEventData _) { m_Hovered = true; Refresh(); }
        public void OnPointerExit(PointerEventData _) { m_Hovered = false; Refresh(); }
        public void OnSelect(BaseEventData _) { m_Selected = true; Refresh(); }
        public void OnDeselect(BaseEventData _) { m_Selected = false; Refresh(); }
        void OnDisable() { m_Hovered = m_Selected = false; Refresh(); }
        void Refresh()
        {
            var color = m_Hovered || m_Selected ? new Color(0.48f, 0.22f, 0.08f) : new Color(0.22f, 0.12f, 0.065f);
            foreach (var text in GetComponentsInChildren<TMP_Text>(true))
                text.color = color;
        }
    }
}
