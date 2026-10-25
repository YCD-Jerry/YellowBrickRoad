using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace YBR.UI
{
    /// <summary>
    /// One stop on the journey map: a round picture in a gold ring. Places already reached are in
    /// full colour; the rest are pale ink in the mist, like the planets on littleprince.dev.
    /// It grows a little under the mouse and when selected.
    /// </summary>
    public class ChapterNode : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] RawImage m_Picture;
        [SerializeField] Graphic m_Ring;
        [SerializeField] Graphic m_Glow;

        int m_Index;
        bool m_Open;
        bool m_Hover;
        bool m_Selected;
        Action<int> m_OnSelect;

        public bool Open => m_Open;

        public void Setup(int index, bool open, Action<int> onSelect)
        {
            m_Index = index;
            m_Open = open;
            m_OnSelect = onSelect;
            m_Picture.color = open ? Color.white : new Color(0.8f, 0.82f, 0.88f, 0.32f);
            m_Ring.color = open ? new Color(0.86f, 0.68f, 0.32f, 1f) : new Color(0.75f, 0.72f, 0.65f, 0.3f);
        }

        public void SetSelected(bool selected) => m_Selected = selected;

        public void OnPointerEnter(PointerEventData eventData) => m_Hover = true;

        public void OnPointerExit(PointerEventData eventData) => m_Hover = false;

        public void OnPointerClick(PointerEventData eventData) => m_OnSelect?.Invoke(m_Index);

        void Update()
        {
            float target = m_Selected ? 1.1f : m_Hover ? 1.05f : 1f;
            float scale = Mathf.MoveTowards(transform.localScale.x, target, Time.unscaledDeltaTime * 0.8f);
            transform.localScale = Vector3.one * scale;
            if (m_Glow != null)
            {
                var color = m_Glow.color;
                float glow = m_Selected ? 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 2.2f) : m_Hover ? 0.45f : 0f;
                color.a = Mathf.MoveTowards(color.a, m_Open ? glow : glow * 0.4f, Time.unscaledDeltaTime * 3f);
                m_Glow.color = color;
            }
        }
    }
}
