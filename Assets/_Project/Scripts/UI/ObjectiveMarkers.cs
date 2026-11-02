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
    /// The way-marker (G-10; the user, 2026-11-02: 「非常简单的2D 黄色圆圈……能不能把它弄得高级一点？」): a small emerald on its point,
    /// the point resting on the place, with a soft ink shadow and a gold bezel so it holds on sky, grass and yellow brick alike.
    /// Over the world it tracks exactly; a soft ring lies on the ground beneath it when the ground there is in view, which is
    /// what ties it to the world. Off screen or behind, it slides to a rounded edge of the screen and a gold arrowhead turns
    /// round it toward the place (directly behind, it sits low and points down). A quiet distance shows from far away, gone
    /// within ten metres. Getting close folds the stone away so it never covers the thing; finishing the step (Hide)
    /// sends up one ripple and it is gone. Everything runs through <see cref="Step"/> with explicit time, so it can be sampled.
    /// </summary>
    public class ObjectiveMarkers : MonoBehaviour
    {
#pragma warning disable CS0414, CS0649
        // Filled by the chapter builders; the old round marker's pictures, no longer drawn.
        [SerializeField] Texture2D m_Glow;
        [SerializeField] Texture2D m_Dot;
#pragma warning restore CS0414, CS0649

        const float k_Lift = 1.0f;              // the stone's point, above the target's origin (m)
        const float k_GemSize = 84f;
        const float k_TipBelowCentre = 0.445f;  // the stone's point under the picture's middle, of its size (gen_ui_art.py)
        const float k_EdgeTop = 108f;
        const float k_EdgeBottom = 190f;        // clear of the subtitles and prompts
        const float k_EdgeSides = 96f;
        const float k_RippleEvery = 3.6f;
        const float k_RippleSeconds = 1.5f;
        const float k_LeaveSeconds = 0.46f;
        const float k_GroundRadius = 0.75f;     // m
        const float k_LabelFrom = 10f;          // no number nearer than this (m)

        static readonly Color k_Gold = new(0.98f, 0.82f, 0.45f, 1f);
        static readonly Color k_Cream = new(1f, 0.97f, 0.86f, 1f);
        static readonly Color k_Ink = new(0.055f, 0.105f, 0.085f, 1f);

        class Marker
        {
            public Transform Target;
            public RectTransform Root, Gem;
            public Image Halo, Warm, Stone, Glint, Chevron, Ripple, Ground, LabelBack;
            public TMP_Text Label, LabelShadow;
            public float Born, Leaving = -1f, EdgeAngle, EdgeSpin, OnScreen, Seed;
            public bool Arrived, Placed, GroundFound, Blocked;
            public Vector3 World, GroundPoint;
            public float NextProbe, NextBlock;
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
        int m_Seed;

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
                marker.Born = m_Now;
                marker.Leaving = -1f;
                marker.Placed = marker.GroundFound = marker.Blocked = false;
                marker.NextProbe = marker.NextBlock = 0f;
                marker.Shown = -1;
                marker.Root.gameObject.SetActive(true);
            }
            m_Markers.Add(marker);
        }

        public void Hide(Transform target)
        {
            int index = m_Markers.FindIndex(m => m.Target == target);
            if (index < 0)
                return;
            var marker = m_Markers[index];
            m_Markers.RemoveAt(index);
            marker.Leaving = m_Now;
            // On screen: a small arrival. Off it: it simply goes quickly.
            marker.Arrived = marker.Placed && marker.OnScreen > 0.5f;
            m_Leaving.Add(marker);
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
            if (m_Font == null)
                FindFont();
            var go = new GameObject("Marker", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var root = (RectTransform)go.transform;
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = Vector2.zero;

            var marker = new Marker { Root = root, Seed = (m_Seed++ % 7) * 0.9f };
            marker.Ground = UiMotion.Part("Ground", root, "Marker_Ground", 100f, k_Gold);
            var gemGo = new GameObject("Gem", typeof(RectTransform));
            gemGo.transform.SetParent(root, false);
            marker.Gem = (RectTransform)gemGo.transform;
            marker.Gem.sizeDelta = Vector2.zero;
            marker.Ripple = UiMotion.Part("Ripple", marker.Gem, "Ring_Thin", 100f, k_Gold);
            marker.Halo = UiMotion.Part("Halo", marker.Gem, "Marker_Halo", k_GemSize * 1.9f, Color.white);
            marker.Warm = UiMotion.Part("Warm", marker.Gem, "Soft_Disc", k_GemSize * 1.3f, k_Gold);
            marker.Chevron = UiMotion.Part("Chevron", marker.Gem, "Marker_Chevron", 54f, Color.white);
            marker.Stone = UiMotion.Part("Stone", marker.Gem, "Marker_Gem", k_GemSize, Color.white);
            marker.Glint = UiMotion.Part("Glint", marker.Gem, "Marker_Glint", k_GemSize, k_Cream);
            marker.LabelBack = UiMotion.Part("LabelBack", root, "Marker_Halo", 100f, Color.white);
            ((RectTransform)marker.LabelBack.transform).sizeDelta = new Vector2(150f, 150f);
            marker.LabelShadow = Label("Shadow", root, k_Ink);
            marker.Label = Label("Distance", root, k_Cream);
            return marker;
        }

        TMP_Text Label(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            if (m_Font != null)
                text.font = m_Font;
            text.fontSize = 24f;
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
                float seconds = marker.Arrived ? k_LeaveSeconds : 0.18f;
                if (now - marker.Leaving >= seconds)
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

        // The rounded edge they slide along: a superellipse, so the corners stay clear of the objective text.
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

            // Where it falls on the canvas.
            var v = view.WorldToViewportPoint(m.World);
            bool behind = v.z < 0f;
            var point = Vector2.Scale(new Vector2(v.x - 0.5f, v.y - 0.5f), canvas);
            if (behind)
            {
                // Mirrored through the centre, and kept low: directly behind reads as "turn round".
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
            // On screen it is locked to the world; along the edge it glides (a target swinging behind must not jump across).
            m.EdgeAngle = Mathf.SmoothDampAngle(m.EdgeAngle * Mathf.Rad2Deg, angle * Mathf.Rad2Deg, ref m.EdgeSpin, 0.09f, Mathf.Infinity, Mathf.Max(dt, 0.0001f)) * Mathf.Deg2Rad;
            m.OnScreen = Mathf.MoveTowards(m.OnScreen, on ? 1f : 0f, dt / 0.16f);
            float w = UiMotion.InOutCubic(m.OnScreen);
            var edge = EdgePoint(m.EdgeAngle, canvas);
            var exact = on ? point : EdgePoint(angle, canvas);
            var position = Vector2.Lerp(edge, exact, w);
            m.Root.anchoredPosition = position;

            float distance = Vector3.Distance(player, m.Target != null ? m.Target.position : m.World);
            float age = now - m.Born;

            // Coming: a soft spring up from half size. Close to it: folds away. Done: one last swell.
            float appear = UiMotion.OutCubic(age / 0.38f);
            float pop = Mathf.Lerp(0.5f, 1f, UiMotion.Spring(age, 0.72f, 2.6f));
            float near = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.4f, 4.2f, distance));
            float far = Mathf.Lerp(0.82f, 1f, Mathf.InverseLerp(60f, 10f, distance));
            float leave = 1f, swell = 1f;
            if (m.Leaving >= 0f)
            {
                float t = (now - m.Leaving) / (m.Arrived ? k_LeaveSeconds : 0.18f);
                leave = 1f - UiMotion.InQuad(t);
                if (m.Arrived)
                    swell = 1f + 0.28f * UiMotion.OutQuint(t);
                near = Mathf.Max(near, 0.6f);   // finishing right beside it still shows the arrival
            }

            if (now >= m.NextBlock && m.Leaving < 0f)
                Probe(m, now, view);

            float master = appear * leave * (m.Blocked && on ? 0.72f : 1f);
            float scale = pop * swell * far * Mathf.Lerp(0.35f, 1f, near) * Mathf.Lerp(0.86f, 1f, w);

            // The stone: its point on the place when over the world, its middle on the edge when not.
            float bob = 2.5f * Mathf.Sin(now * 1.4f + m.Seed) * w;
            m.Gem.anchoredPosition = new Vector2(0f, k_GemSize * k_TipBelowCentre * scale * w + bob);
            m.Gem.localScale = Vector3.one * scale;
            float stone = master * near;
            UiMotion.Tint(m.Stone, Color.white, stone);
            UiMotion.Tint(m.Halo, Color.white, stone * 0.62f);
            UiMotion.Tint(m.Warm, k_Gold, stone * 0.3f);
            float shimmer = 0.25f + 0.35f * (0.5f + 0.5f * Mathf.Sin((now + m.Seed) * Mathf.PI * 2f / k_RippleEvery));
            UiMotion.Tint(m.Glint, k_Cream, stone * shimmer);

            // The ripple: every few seconds, and at once when it first comes and as it leaves.
            float rippleT = age < k_RippleSeconds ? age / k_RippleSeconds : Mathf.Repeat(now + m.Seed, k_RippleEvery) / k_RippleSeconds;
            if (m.Leaving >= 0f)
                rippleT = (now - m.Leaving) / k_LeaveSeconds;
            float rippleAlpha = rippleT < 1f ? (1f - rippleT) * (1f - rippleT) * (m.Leaving >= 0f ? 0.9f : 0.55f) : 0f;
            m.Ripple.transform.localScale = Vector3.one * Mathf.Lerp(0.42f, 1.5f, UiMotion.OutCubic(rippleT));
            UiMotion.Tint(m.Ripple, k_Gold, rippleAlpha * master * near);

            // The arrowhead, only off screen, turning round the stone toward the place.
            var chevron = (RectTransform)m.Chevron.transform;
            chevron.anchoredPosition = new Vector2(Mathf.Cos(m.EdgeAngle), Mathf.Sin(m.EdgeAngle)) * 58f;
            chevron.localEulerAngles = new Vector3(0f, 0f, m.EdgeAngle * Mathf.Rad2Deg);
            UiMotion.Tint(m.Chevron, Color.white, (1f - w) * master);

            DrawGround(m, view, canvas, distance, now, w, leave);
            DrawLabel(m, distance, position, canvas, w, master);
        }

        /// <summary>Looks down for the ground under the target and asks whether the place can be seen, a few times a second.</summary>
        void Probe(Marker m, float now, Camera view)
        {
            m.NextBlock = now + 0.25f;
            if (m.Target == null)
                return;
            if (now >= m.NextProbe)
            {
                m.NextProbe = now + 1f;
                m.GroundFound = Physics.Raycast(m.Target.position + Vector3.up * 1.2f, Vector3.down, out var ground, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (m.GroundFound)
                    m.GroundPoint = ground.point;
            }
            var to = m.GroundFound ? m.GroundPoint + Vector3.up * 0.3f : m.World;
            m.Blocked = false;
            if (Physics.Linecast(view.transform.position, to, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                (hit.point - to).sqrMagnitude > 1f &&
                (m_Player == null || !hit.transform.IsChildOf(m_Player.transform.root)))
                m.Blocked = true;
        }

        /// <summary>A ring lying on the ground, in the picture's own perspective: this is what seats the stone in the world.</summary>
        void DrawGround(Marker m, Camera view, Vector2 canvas, float distance, float now, float w, float leave)
        {
            float alpha = 0f;
            if (m.GroundFound && !m.Blocked && w > 0.5f)
                alpha = Mathf.InverseLerp(28f, 18f, distance) * Mathf.InverseLerp(0.6f, 1.6f, distance);
            if (alpha <= 0.001f)
            {
                UiMotion.Tint(m.Ground, k_Gold, 0f);
                return;
            }
            float radius = k_GroundRadius * (1f + 0.05f * Mathf.Sin(now * 1.1f + m.Seed)) * (2f - leave);
            var centre = view.WorldToViewportPoint(m.GroundPoint);
            var flatForward = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up).normalized;
            var side = view.WorldToViewportPoint(m.GroundPoint + view.transform.right * radius);
            var ahead = view.WorldToViewportPoint(m.GroundPoint + flatForward * radius);
            if (centre.z <= 0f || side.z <= 0f || ahead.z <= 0f)
            {
                UiMotion.Tint(m.Ground, k_Gold, 0f);
                return;
            }
            var rect = (RectTransform)m.Ground.transform;
            rect.anchoredPosition = Vector2.Scale(new Vector2(centre.x - 0.5f, centre.y - 0.5f), canvas) - m.Root.anchoredPosition;
            float rx = Vector2.Scale(new Vector2(side.x - centre.x, side.y - centre.y), canvas).magnitude;
            float ry = Vector2.Scale(new Vector2(ahead.x - centre.x, ahead.y - centre.y), canvas).magnitude;
            // Its line sits at 0.92 of the picture's half.
            rect.sizeDelta = new Vector2(rx, Mathf.Max(ry, 2f)) * (2f / 0.92f);
            UiMotion.Tint(m.Ground, k_Gold, alpha * 0.9f * leave);
        }

        void DrawLabel(Marker m, float distance, Vector2 position, Vector2 canvas, float w, float master)
        {
            float alpha = Mathf.InverseLerp(k_LabelFrom - 2f, k_LabelFrom + 2f, distance) * master * 0.92f;
            if (alpha <= 0.001f)
            {
                if (m.Label.enabled)
                    m.Label.enabled = m.LabelShadow.enabled = false;
                UiMotion.Tint(m.LabelBack, Color.white, 0f);
                return;
            }
            // Nearest metre under a hundred, then fives: nothing flickers as she walks.
            int shown = distance < 100f ? Mathf.RoundToInt(distance) : Mathf.RoundToInt(distance / 5f) * 5;
            if (shown != m.Shown)
            {
                m.Shown = shown;
                m.Label.text = m.LabelShadow.text = m_DistanceFormat.Replace("{0}", shown.ToString());
            }
            if (!m.Label.enabled)
                m.Label.enabled = m.LabelShadow.enabled = true;
            // Under the point over the world, under the stone on the edge; above it when the arrowhead is the one pointing down.
            float below = Mathf.Lerp(Mathf.Sin(m.EdgeAngle) < -0.5f ? -60f : 60f, 20f, w);
            var at = new Vector2(0f, -below);
            ((RectTransform)m.LabelBack.transform).anchoredPosition = at;
            UiMotion.Tint(m.LabelBack, Color.white, alpha * 0.72f);
            m.Label.rectTransform.anchoredPosition = at;
            m.LabelShadow.rectTransform.anchoredPosition = at + new Vector2(1.4f, -1.4f);
            var color = k_Cream;
            color.a = alpha;
            m.Label.color = color;
            var shadow = k_Ink;
            shadow.a = alpha * 0.8f;
            m.LabelShadow.color = shadow;
        }
    }
}
