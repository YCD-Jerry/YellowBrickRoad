using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace YBR.UI
{
    /// <summary>
    /// Little glowing points over the places the current step wants the player to go (like Genshin's
    /// markers). They are drawn on the HUD, so they show through walls and trees; a target behind the
    /// camera or off screen sits on the screen edge, pointing the way. They fade as the player gets
    /// close, so they never cover the thing itself.
    /// </summary>
    public class ObjectiveMarkers : MonoBehaviour
    {
        [SerializeField] Texture2D m_Glow;
        [SerializeField] Texture2D m_Dot;
        [SerializeField] float m_Size = 46f;
        [SerializeField] float m_EdgeMargin = 70f;
        [Tooltip("Distance (m) inside which a marker fades out.")]
        [SerializeField] float m_NearFade = 2.5f;
        [SerializeField] float m_Lift = 0.6f;

        class Marker
        {
            public Transform Target;
            public RectTransform Rect;
            public CanvasGroup Group;
        }

        readonly List<Marker> m_Markers = new();
        readonly Stack<Marker> m_Pool = new();
        RectTransform m_Root;
        Camera m_Camera;

        void Awake() => m_Root = (RectTransform)transform;

        /// <summary>Marks <paramref name="target"/> (no-op if already marked).</summary>
        public void Show(Transform target)
        {
            if (target == null || m_Markers.Exists(m => m.Target == target))
                return;
            var marker = m_Pool.Count > 0 ? m_Pool.Pop() : Create();
            marker.Target = target;
            marker.Rect.gameObject.SetActive(true);
            m_Markers.Add(marker);
        }

        public void Hide(Transform target)
        {
            int index = m_Markers.FindIndex(m => m.Target == target);
            if (index < 0)
                return;
            var marker = m_Markers[index];
            m_Markers.RemoveAt(index);
            marker.Rect.gameObject.SetActive(false);
            marker.Target = null;
            m_Pool.Push(marker);
        }

        /// <summary>How far the nearest marked target is from a point; false when nothing is marked.</summary>
        public bool NearestDistance(Vector3 from, out float distance)
        {
            distance = float.MaxValue;
            foreach (var marker in m_Markers)
                if (marker.Target != null && marker.Target.gameObject.activeInHierarchy)
                    distance = Mathf.Min(distance, Vector3.Distance(from, marker.Target.position));
            return distance < float.MaxValue;
        }

        public void Clear()
        {
            while (m_Markers.Count > 0)
                Hide(m_Markers[0].Target);
        }

        Marker Create()
        {
            var go = new GameObject("Marker", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = Vector2.one * m_Size;
            var group = go.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Layer("Glow", rect, m_Glow, new Color(1f, 0.86f, 0.5f, 0.9f), 2.4f);
            Layer("Dot", rect, m_Dot, new Color(1f, 0.97f, 0.85f, 1f), 0.42f);
            return new Marker { Rect = rect, Group = group };
        }

        static void Layer(string name, RectTransform parent, Texture texture, Color color, float scale)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = parent.sizeDelta * scale;
            var image = go.AddComponent<RawImage>();
            image.texture = texture;
            image.color = color;
            image.raycastTarget = false;
        }

        void LateUpdate()
        {
            if (m_Markers.Count == 0)
                return;
            if (m_Camera == null)
                m_Camera = Camera.main;
            if (m_Camera == null)
                return;
            var canvasSize = m_Root.rect.size;
            float pulse = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 3f);
            foreach (var marker in m_Markers)
            {
                if (marker.Target == null || !marker.Target.gameObject.activeInHierarchy)
                {
                    marker.Group.alpha = 0f;
                    continue;
                }
                var world = marker.Target.position + Vector3.up * m_Lift;
                var view = m_Camera.WorldToViewportPoint(world);
                bool behind = view.z < 0f;
                var point = new Vector2(view.x - 0.5f, view.y - 0.5f);
                if (behind)
                    point = -point;
                // Inside the screen: right over the target. Outside (or behind): on the edge, toward it.
                var half = canvasSize / 2f - Vector2.one * m_EdgeMargin;
                var position = Vector2.Scale(point, canvasSize);
                bool onScreen = !behind && Mathf.Abs(position.x) <= half.x && Mathf.Abs(position.y) <= half.y;
                if (!onScreen)
                {
                    if (position.sqrMagnitude < 0.0001f)
                        position = Vector2.down;
                    float k = Mathf.Min(half.x / Mathf.Max(0.001f, Mathf.Abs(position.x)), half.y / Mathf.Max(0.001f, Mathf.Abs(position.y)));
                    position *= k;
                }
                marker.Rect.anchoredPosition = position;
                marker.Rect.localScale = Vector3.one * (onScreen ? pulse : 0.8f * pulse);
                float distance = Vector3.Distance(m_Camera.transform.position, world);
                float near = Mathf.InverseLerp(m_NearFade, m_NearFade + 2.5f, distance);
                marker.Group.alpha = onScreen ? Mathf.Lerp(0f, 1f, near) : 0.85f;
            }
        }
    }
}
