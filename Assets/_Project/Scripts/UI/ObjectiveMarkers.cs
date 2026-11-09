using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;
using YBR.Core;
using YBR.Gameplay;

namespace YBR.UI
{
    /// <summary>
    /// The way-marker: a small white diamond with a thin dark edge and one line of distance under it, and nothing else
    /// (N-5; the user, 2026-11-03: 「就应该有最为简单的、明确的元素，不要有太多的装饰，就起到一个引导的作用」). Over the world it sits
    /// on the place; off screen or behind it stays at the screen's edge with a small arrow toward the place. It fades in,
    /// fades out when the step is done. Over something to press F on it stays until the F prompt is up, and comes back if the
    /// prompt goes: one of the two is always there (N-74; the user, 2026-11-04: 「这俩在同一时刻至少得存在一个」). Over a place to
    /// reach it fades in the last two metres, nearer than any step that waits for her to get there. It is drawn on the
    /// HUD, so it shows through walls and trees. The emerald version it replaced is kept in
    /// docs/reviews/ui-motion-20261102/old_emerald_marker/. Time is passed to <see cref="Step"/>, so it can be sampled.
    /// </summary>
    public class ObjectiveMarkers : MonoBehaviour
    {
#pragma warning disable CS0414, CS0649
        // Filled by the chapter builders; the first round marker's pictures, no longer drawn.
        [SerializeField] Texture2D m_Glow;
        [SerializeField] Texture2D m_Dot;
#pragma warning restore CS0414, CS0649

        const float k_Lift = 1.0f;              // above the target's origin (m)
        const float k_DiamondSize = 32f;        // the picture; the diamond fills about 85% of it
        const float k_ArrowSize = 20f;
        const float k_ArrowFromCentre = 25f;
        const float k_LabelBelow = 25f;
        const float k_EdgeTop = 96f;
        const float k_EdgeBottom = 170f;        // clear of the subtitles and prompts
        const float k_EdgeSides = 80f;
        const float k_FadeIn = 0.25f;
        const float k_FadeOut = 0.2f;
        const float k_NearGone = 1f;            // m: a place's marker fully faded
        const float k_NearStart = 2f;           // m: starts to fade

        // Four dark copies round the digits give them the same thin edge as the diamond, without a font material.
        static readonly Vector2[] k_EdgeOffsets = { new(-1.2f, -1.2f), new(1.2f, -1.2f), new(-1.2f, 1.2f), new(1.2f, 1.2f) };
        static readonly Color k_Ink = new(0.05f, 0.06f, 0.07f, 1f);

        class Marker
        {
            public Transform Target;
            public RectTransform Root;
            public Image Diamond, Arrow;
            public TMP_Text Label;
            public readonly TMP_Text[] LabelEdge = new TMP_Text[k_EdgeOffsets.Length];
            public float Born, Leaving = -1f, EdgeAngle, EdgeSpin, OnScreen, Unprompted = 1f;
            public Interactable Point;
            public bool Placed;
            public Vector3 World;
            public int Shown = -1;
        }

        readonly List<Marker> m_Markers = new();
        readonly List<Marker> m_Leaving = new();
        readonly Stack<Marker> m_Pool = new();
        RectTransform m_Root;
        Camera m_Camera;
        PlayerInteractor m_Player;
        float m_FindAt, m_Now;
        TMP_FontAsset m_Font;
        LocalizedString m_DistanceText;
        string m_DistanceFormat = "{0} m";

        void Awake()
        {
            m_Root = (RectTransform)transform;
            m_Now = Time.unscaledTime;
            m_DistanceText = Loc.Get(Loc.UI, "ui_marker_distance");
            m_DistanceText.StringChanged += OnDistanceText;
            FindFont();
        }

        void FindFont()
        {
            if (transform.parent == null)
                return;
            foreach (var text in transform.parent.GetComponentsInChildren<TMP_Text>(true))
                if (text.font != null)
                {
                    m_Font = text.font;
                    if (text.transform.parent.name == "Prompt")
                        break;
                }
        }

        void OnDestroy()
        {
            if (m_DistanceText != null)
                m_DistanceText.StringChanged -= OnDistanceText;
        }

        void OnDistanceText(string value)
        {
            if (string.IsNullOrEmpty(value))
                return;
            m_DistanceFormat = value;
            foreach (var marker in m_Markers)
                marker.Shown = -1;
        }

        /// <summary>Marks <paramref name="target"/> (no-op if already marked).</summary>
        public void Show(Transform target)
        {
            if (target == null || m_Markers.Exists(m => m.Target == target))
                return;
            // Marked again as it was leaving: it just stays.
            int leaving = m_Leaving.FindIndex(m => m.Target == target);
            Marker marker;
            if (leaving >= 0)
            {
                marker = m_Leaving[leaving];
                m_Leaving.RemoveAt(leaving);
                marker.Leaving = -1f;
            }
            else
            {
                marker = m_Pool.Count > 0 ? m_Pool.Pop() : Create();
                marker.Target = target;
                marker.Point = target.GetComponent<Interactable>();
                marker.Unprompted = 1f;
                marker.Born = m_Now;
                marker.Leaving = -1f;
                marker.Placed = false;
                marker.Shown = -1;
                marker.Root.gameObject.SetActive(true);
            }
            m_Markers.Add(marker);
        }

        /// <summary>The road guide's spot (N-279). It hops on as she nears it, so getting nearer to it says nothing about getting anywhere (ObjectiveGuide).</summary>
        public Transform Roving { get; set; }

        public void Hide(Transform target)
        {
            int index = m_Markers.FindIndex(m => m.Target == target);
            if (index < 0)
                return;
            var marker = m_Markers[index];
            m_Markers.RemoveAt(index);
            marker.Leaving = m_Now;
            m_Leaving.Add(marker);
        }

        /// <summary>How far the nearest marked target is from a point; false when nothing is marked.</summary>
        public bool NearestDistance(Vector3 from, out float distance)
        {
            distance = float.MaxValue;
            foreach (var marker in m_Markers)
                if (marker.Target != null && marker.Target != Roving && marker.Target.gameObject.activeInHierarchy)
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
            if (m_Font == null)
                FindFont();
            var go = new GameObject("Marker", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var root = (RectTransform)go.transform;
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = Vector2.zero;

            var marker = new Marker { Root = root };
            marker.Arrow = UiMotion.Part("Arrow", root, "Marker_Arrow", k_ArrowSize, Color.white);
            marker.Diamond = UiMotion.Part("Diamond", root, "Marker_Diamond", k_DiamondSize, Color.white);
            for (int i = 0; i < k_EdgeOffsets.Length; i++)
            {
                marker.LabelEdge[i] = Label("Edge", root, k_Ink);
                marker.LabelEdge[i].rectTransform.anchoredPosition = new Vector2(0f, -k_LabelBelow) + k_EdgeOffsets[i];
            }
            marker.Label = Label("Distance", root, Color.white);
            marker.Label.rectTransform.anchoredPosition = new Vector2(0f, -k_LabelBelow);
            return marker;
        }

        TMP_Text Label(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            if (m_Font != null)
                text.font = m_Font;
            text.fontSize = 22f;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.rectTransform.sizeDelta = new Vector2(140f, 30f);
            return text;
        }

        void LateUpdate()
        {
            if (m_Markers.Count == 0 && m_Leaving.Count == 0)
                return;
            if (m_Camera == null)
                m_Camera = Camera.main;
            if (m_Camera == null)
                return;
            if (m_Player == null && Time.unscaledTime >= m_FindAt)
            {
                m_FindAt = Time.unscaledTime + 1f;
                m_Player = FindAnyObjectByType<PlayerInteractor>();
            }
            var player = m_Camera.transform.position;
            if (m_Player != null)
                player = m_Player.Origin != null ? m_Player.Origin.position : m_Player.transform.position;
            Step(Time.unscaledTime, Time.unscaledDeltaTime, m_Camera, player);
        }

        /// <summary>Every marker's look at <paramref name="now"/>, seen by <paramref name="view"/> with the player at <paramref name="player"/>.</summary>
        public void Step(float now, float dt, Camera view, Vector3 player)
        {
            m_Now = now;
            if (m_Root == null)
                m_Root = (RectTransform)transform;
            var canvas = m_Root.rect.size;
            foreach (var marker in m_Markers)
                Draw(marker, now, dt, view, player, canvas);
            for (int i = m_Leaving.Count - 1; i >= 0; i--)
            {
                var marker = m_Leaving[i];
                if (now - marker.Leaving >= k_FadeOut)
                {
                    m_Leaving.RemoveAt(i);
                    marker.Root.gameObject.SetActive(false);
                    marker.Target = null;
                    m_Pool.Push(marker);
                    continue;
                }
                Draw(marker, now, dt, view, player, canvas);
            }
        }

        // The line it stays inside: a rounded rectangle, so the corners stay clear of the objective text.
        static Vector2 EdgeCentre => new(0f, (k_EdgeBottom - k_EdgeTop) * 0.5f);

        static Vector2 EdgeHalf(Vector2 canvas) =>
            new(canvas.x * 0.5f - k_EdgeSides, canvas.y * 0.5f - (k_EdgeBottom + k_EdgeTop) * 0.5f);

        static float EdgeValue(Vector2 point, Vector2 canvas)
        {
            var half = EdgeHalf(canvas);
            var p = point - EdgeCentre;
            float x = p.x / half.x, y = p.y / half.y;
            x *= x;
            y *= y;
            return x * x + y * y;
        }

        static Vector2 EdgePoint(float radians, Vector2 canvas)
        {
            var half = EdgeHalf(canvas);
            float c = Mathf.Cos(radians), s = Mathf.Sin(radians);
            float x = c / half.x, y = s / half.y;
            x *= x;
            y *= y;
            return EdgeCentre + new Vector2(c, s) * Mathf.Pow(x * x + y * y, -0.25f);
        }

        void Draw(Marker m, float now, float dt, Camera view, Vector3 player, Vector2 canvas)
        {
            bool live = m.Target != null && m.Target.gameObject.activeInHierarchy;
            if (live)
                m.World = m.Target.position + Vector3.up * k_Lift;
            else if (m.Leaving < 0f)
            {
                m.Root.gameObject.SetActive(false);
                return;
            }
            if (!m.Root.gameObject.activeSelf)
                m.Root.gameObject.SetActive(true);

            var v = view.WorldToViewportPoint(m.World);
            bool behind = v.z < 0f;
            var point = Vector2.Scale(new Vector2(v.x - 0.5f, v.y - 0.5f), canvas);
            if (behind)
            {
                // Mirrored through the centre, and kept low: directly behind, the arrow points down.
                point = -point;
                point.y = -Mathf.Abs(point.y) - canvas.y * 0.2f;
            }
            bool on = !behind && EdgeValue(point, canvas) <= 1f;
            var fromCentre = point - EdgeCentre;
            float angle = fromCentre.sqrMagnitude < 1f ? -Mathf.PI * 0.5f : Mathf.Atan2(fromCentre.y, fromCentre.x);

            if (!m.Placed)
            {
                m.Placed = true;
                m.EdgeAngle = angle;
                m.EdgeSpin = 0f;
                m.OnScreen = on ? 1f : 0f;
            }
            // Locked to the world on screen; along the edge it only glides enough that a turn never makes it jump across.
            m.EdgeAngle = Mathf.SmoothDampAngle(m.EdgeAngle * Mathf.Rad2Deg, angle * Mathf.Rad2Deg, ref m.EdgeSpin, 0.08f, Mathf.Infinity, Mathf.Max(dt, 0.0001f)) * Mathf.Deg2Rad;
            m.OnScreen = Mathf.MoveTowards(m.OnScreen, on ? 1f : 0f, dt / 0.15f);
            float w = Mathf.SmoothStep(0f, 1f, m.OnScreen);
            var exact = on ? point : EdgePoint(angle, canvas);
            m.Root.anchoredPosition = Vector2.Lerp(EdgePoint(m.EdgeAngle, canvas), exact, w);

            float distance = Vector3.Distance(player, m.Target != null ? m.Target.position : m.World);
            float alpha = Mathf.Clamp01((now - m.Born) / k_FadeIn);
            if (m.Point != null && m.Point.enabled)
            {
                bool prompted = m_Player != null && m_Player.isActiveAndEnabled && m_Player.Current == m.Point;
                m.Unprompted = Mathf.MoveTowards(m.Unprompted, prompted ? 0f : 1f, dt / k_FadeOut);
                alpha *= m.Unprompted;
            }
            else
                alpha *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_NearGone, k_NearStart, distance));
            if (m.Leaving >= 0f)
                alpha *= 1f - Mathf.Clamp01((now - m.Leaving) / k_FadeOut);

            UiMotion.Tint(m.Diamond, Color.white, alpha);

            var arrow = (RectTransform)m.Arrow.transform;
            arrow.anchoredPosition = new Vector2(Mathf.Cos(m.EdgeAngle), Mathf.Sin(m.EdgeAngle)) * k_ArrowFromCentre;
            arrow.localEulerAngles = new Vector3(0f, 0f, m.EdgeAngle * Mathf.Rad2Deg);
            UiMotion.Tint(m.Arrow, Color.white, (1f - w) * alpha);

            DrawLabel(m, distance, alpha);
        }

        void DrawLabel(Marker m, float distance, float alpha)
        {
            bool show = alpha > 0.002f;
            if (m.Label.enabled != show)
            {
                m.Label.enabled = show;
                foreach (var edge in m.LabelEdge)
                    edge.enabled = show;
            }
            if (!show)
                return;
            // Nearest metre under a hundred, then fives: nothing flickers as she walks.
            int shown = distance < 100f ? Mathf.RoundToInt(distance) : Mathf.RoundToInt(distance / 5f) * 5;
            if (shown != m.Shown)
            {
                m.Shown = shown;
                string value = m_DistanceFormat.Replace("{0}", shown.ToString());
                m.Label.text = value;
                foreach (var edge in m.LabelEdge)
                    edge.text = value;
            }
            // When the arrow points down it takes the place under the diamond, so the number goes above.
            float y = Mathf.Sin(m.EdgeAngle) < -0.5f && m.OnScreen < 0.5f ? k_LabelBelow : -k_LabelBelow;
            m.Label.rectTransform.anchoredPosition = new Vector2(0f, y);
            var color = Color.white;
            color.a = alpha;
            m.Label.color = color;
            var ink = k_Ink;
            ink.a = alpha;
            for (int i = 0; i < m.LabelEdge.Length; i++)
            {
                m.LabelEdge[i].rectTransform.anchoredPosition = new Vector2(0f, y) + k_EdgeOffsets[i];
                m.LabelEdge[i].color = ink;
            }
        }
    }
}
