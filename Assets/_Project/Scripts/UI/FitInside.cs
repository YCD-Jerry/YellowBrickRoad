using UnityEngine;

namespace YBR.UI
{
    /// <summary>
    /// Scales a fixed-size layout (laid out in pixels at <see cref="m_Design"/>) down to fit the rect it sits in,
    /// left-aligned and centred up and down; never larger than designed. The journey map's road uses it so the
    /// stops never run under the chapter column on a narrower screen (16:10, 4:3, a narrow browser window).
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class FitInside : MonoBehaviour
    {
        [Tooltip("The child laid out at design size, pivot at its lower left corner.")]
        [SerializeField] RectTransform m_Content;
        [SerializeField] Vector2 m_Design = new(1270f, 900f);

        public void Configure(RectTransform content, Vector2 design)
        {
            m_Content = content;
            m_Design = design;
            Apply();
        }

        void OnEnable() => Apply();

        void OnRectTransformDimensionsChange() => Apply();

        /// <summary>Fits the content to the rect as it is now.</summary>
        public void Apply()
        {
            if (m_Content == null || m_Design.x <= 0f || m_Design.y <= 0f)
                return;
            var room = ((RectTransform)transform).rect.size;
            float scale = Mathf.Min(1f, room.x / m_Design.x, room.y / m_Design.y);
            m_Content.anchorMin = m_Content.anchorMax = m_Content.pivot = Vector2.zero;
            m_Content.sizeDelta = m_Design;
            m_Content.localScale = new Vector3(scale, scale, 1f);
            m_Content.anchoredPosition = new Vector2(0f, Mathf.Max(0f, (room.y - m_Design.y * scale) * 0.5f));
        }
    }
}
