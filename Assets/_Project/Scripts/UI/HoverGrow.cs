using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace YBR.UI
{
    /// <summary>
    /// A word-only button swells a little under the mouse and dips when pressed, so it still reads as
    /// something to click with nothing drawn behind it. Unscaled time: it works in the pause menu too.
    /// </summary>
    public class HoverGrow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] float m_Hover = 1.08f;
        [SerializeField] float m_Pressed = 0.96f;

        Selectable m_Selectable;
        bool m_Over, m_Down;

        void Awake() => m_Selectable = GetComponent<Selectable>();

        void OnDisable()
        {
            m_Over = m_Down = false;
            transform.localScale = Vector3.one;
        }

        public void OnPointerEnter(PointerEventData eventData) => m_Over = true;
        public void OnPointerExit(PointerEventData eventData) => m_Over = m_Down = false;
        public void OnPointerDown(PointerEventData eventData) => m_Down = true;
        public void OnPointerUp(PointerEventData eventData) => m_Down = false;

        void Update()
        {
            bool live = m_Selectable == null || m_Selectable.IsInteractable();
            float target = !live ? 1f : m_Down ? m_Pressed : m_Over ? m_Hover : 1f;
            float scale = Mathf.MoveTowards(transform.localScale.x, target, Time.unscaledDeltaTime * 1.2f);
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
