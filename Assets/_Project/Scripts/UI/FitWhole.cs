using UnityEngine;

namespace YBR.UI
{
    /// <summary>
    /// Scales a fixed-size layout (laid out in pixels at <see cref="m_Design"/>) to sit wholly inside the rect it is in, centred both
    /// ways, larger or smaller as the room needs, never stretched. The journey map's controls use it to stay inside the parchment
    /// (N-190): the parchment itself is fitted whole by an AspectRatioFitter, this rect is its safe middle.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class FitWhole : MonoBehaviour
    {
        [Tooltip("The child laid out at design size.")]
        [SerializeField] RectTransform m_Content;
        [SerializeField] Vector2 m_Design = new(1920f, 1080f);

        public void Configure(RectTransform content, Vector2 design)
        {
            m_Content = content;
            m_Design = design;
            Apply();
        }

        void OnEnable() => Apply();

        void OnRectTransformDimensionsChange() => Apply();

        public void Apply()
        {
            if (m_Content == null || m_Design.x <= 0f || m_Design.y <= 0f)
                return;
            var room = ((RectTransform)transform).rect.size;
            float scale = Mathf.Min(room.x / m_Design.x, room.y / m_Design.y);
            m_Content.anchorMin = m_Content.anchorMax = m_Content.pivot = new Vector2(0.5f, 0.5f);
            m_Content.sizeDelta = m_Design;
            m_Content.localScale = new Vector3(scale, scale, 1f);
            m_Content.anchoredPosition = Vector2.zero;
        }
    }
}
