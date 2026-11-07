using UnityEngine;

namespace YBR.UI
{
    /// <summary>
    /// The map page's background (N-210): a 3:2 painted picture with the paper as a 16:9 block in its middle, laid over the screen so the
    /// paper is always whole. It fills the screen when the paper still fits, else the paper wins and a little night shows round the edge.
    /// It also puts the page's "Sheet" (the paper's block) and "Safe" (the controls' box) where the paper is, from MapLayout.json.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class MapBackdrop : MonoBehaviour
    {
        [SerializeField] RectTransform m_Image;
        [SerializeField] RectTransform m_Sheet;
        [SerializeField] RectTransform m_Safe;
        [SerializeField] Vector2 m_PictureSize = new(1536f, 1024f);
        MapBackdropData m_Data = new MapBackdropData();

        public void Setup(RectTransform image, RectTransform sheet, RectTransform safe, Vector2 pictureSize)
        {
            m_Image = image;
            m_Sheet = sheet;
            m_Safe = safe;
            m_PictureSize = pictureSize;
            Layout();
        }

        /// <summary>Takes the paper's place from the layout file.</summary>
        public void Configure(MapBackdropData data)
        {
            if (data != null)
                m_Data = data;
            Layout();
        }

        void OnEnable() => Layout();

        void OnRectTransformDimensionsChange() => Layout();

        public void Layout()
        {
            if (m_Image == null || m_Sheet == null || m_Safe == null || m_PictureSize.x <= 0f || m_PictureSize.y <= 0f)
                return;
            var room = ((RectTransform)transform).rect.size;
            if (room.x <= 0f || room.y <= 0f)
                return;
            var d = m_Data;
            float w = m_PictureSize.x, h = m_PictureSize.y;
            float paperW = Mathf.Max(0.05f, d.paperW) * w, paperH = Mathf.Max(0.05f, d.paperH) * h;
            float fit = Mathf.Min(room.x / paperW, room.y / paperH);          // the paper just fills the screen
            float cover = Mathf.Max(room.x / w, room.y / h);                  // the picture just fills the screen
            float scale = Mathf.Max(fit * (1f - Mathf.Clamp(d.margin, -0.2f, 0.4f)), Mathf.Min(cover, fit));

            m_Image.anchorMin = m_Image.anchorMax = m_Image.pivot = new Vector2(0.5f, 0.5f);
            m_Image.sizeDelta = new Vector2(w * scale, h * scale);
            float paperCx = d.paperX + d.paperW / 2f, paperCy = d.paperY + d.paperH / 2f;     // fractions, y from the top
            m_Image.anchoredPosition = new Vector2((0.5f - paperCx) * w * scale, (paperCy - 0.5f) * h * scale);

            m_Sheet.anchorMin = m_Sheet.anchorMax = m_Sheet.pivot = new Vector2(0.5f, 0.5f);
            m_Sheet.sizeDelta = new Vector2(paperW * scale, paperH * scale);
            m_Sheet.anchoredPosition = Vector2.zero;

            m_Safe.anchorMin = new Vector2(d.safeX0, 1f - d.safeY1);
            m_Safe.anchorMax = new Vector2(d.safeX1, 1f - d.safeY0);
            m_Safe.offsetMin = m_Safe.offsetMax = Vector2.zero;
        }
    }
}
