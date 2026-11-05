using UnityEngine;
using UnityEngine.UI;

namespace YBR.UI
{
    /// <summary>
    /// The loading mark (the user, 2026-10-29: 「直接生成一颗六边形的水晶……像一个车轮子一样，总是有一个面贴着，然后又变成
    /// 一个角贴着」): an emerald hexagon, one pair of opposite sides longer than the other four, that rolls along an
    /// unseen floor like a wheel. Each step turns it about the front corner of the side it stands on until the next
    /// side lies flat (60°, eased in and out), rests there a moment, and goes on; its middle rises and falls as it
    /// passes over each corner. It rolls two turns across its strip, fades, and starts again from the left.
    /// Drawn as one mesh: a soft halo, six crown facets lit from the upper left (they flash as they turn towards
    /// the light), a pale glowing table in the middle, and a small glint.
    /// </summary>
    // Graphic itself asks only for a RectTransform (RawImage and Image ask for their CanvasRenderer themselves):
    // without this the crystal was added with nothing to draw it, and the loading screen stayed plain black (2026-11-01).
    [RequireComponent(typeof(CanvasRenderer))]
    public class LoadingCrystal : MaskableGraphic
    {
        /// <summary>The long sides and the short ones, in units.</summary>
        public const float LongSide = 1.5f, ShortSide = 0.85f;
        /// <summary>Seconds per step: resting on a side, then turning onto the next.</summary>
        public const float Rest = 0.16f, Turn = 0.46f;
        public const int Laps = 2;
        const float k_Fade = 0.3f;

        [Tooltip("Pixels per unit.")]
        [SerializeField] float m_Unit = 22f;

        /// <summary>Standing still on a long side, in the middle of its rect: an emerald she has, not a load going on (N-89).</summary>
        public bool Still { get; set; }

        /// <summary>Pixels per unit, for one drawn at another size.</summary>
        public float Unit
        {
            get => m_Unit;
            set => m_Unit = value;
        }

        public static Color Mid => k_Mid;
        public static Color Bright => k_Bright;
        public static Color Core => k_Core;

        static readonly Color k_Deep = new(0.01f, 0.20f, 0.10f);
        static readonly Color k_Mid = new(0.04f, 0.46f, 0.22f);
        static readonly Color k_Bright = new(0.28f, 0.86f, 0.46f);
        static readonly Color k_Core = new(0.74f, 1f, 0.82f);

        static readonly float[] s_Sides = { LongSide, ShortSide, ShortSide, LongSide, ShortSide, ShortSide };
        static Vector2[] s_Corners;

        /// <summary>The clock it is drawn at (unscaled seconds since it appeared); set it to sample a frame.</summary>
        public float Clock { get; set; }

        public static float StepSeconds => Rest + Turn;
        public static float LoopSeconds => StepSeconds * 6 * Laps;
        public static float Perimeter => 2f * LongSide + 4f * ShortSide;

        /// <summary>The corners about the middle, counter-clockwise; side i runs from corner i to i + 1, at 60i degrees.</summary>
        public static Vector2[] Corners()
        {
            if (s_Corners != null)
                return s_Corners;
            var corners = new Vector2[6];
            var at = Vector2.zero;
            var sum = Vector2.zero;
            for (int i = 0; i < 6; i++)
            {
                corners[i] = at;
                sum += at;
                float a = i * 60f * Mathf.Deg2Rad;
                at += new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s_Sides[i];
            }
            var middle = sum / 6f;
            for (int i = 0; i < 6; i++)
                corners[i] -= middle;
            return s_Corners = corners;
        }

        /// <summary>
        /// Where the six corners are at a time (units; the floor is y = 0, the strip starts at x = 0), the turn so
        /// far (radians, clockwise negative) and how much of it shows (the fade at each end of a loop).
        /// </summary>
        public static void Pose(float time, Vector2[] corners, out Vector2 middle, out float angle, out float alpha)
        {
            var local = Corners();
            float loop = LoopSeconds;
            float t = Mathf.Repeat(time, loop);
            int step = Mathf.Min(Mathf.FloorToInt(t / StepSeconds), 6 * Laps - 1);
            float into = t - step * StepSeconds;
            float roll = into <= Rest ? 0f : Ease((into - Rest) / Turn);

            int side = step % 6;
            float travelled = 0f;
            for (int i = 0; i < step; i++)
                travelled += s_Sides[i % 6];
            // The front corner of the side it stands on stays put while it turns.
            int front = (side + 1) % 6;
            var pivot = new Vector2(travelled + s_Sides[side], 0f);
            angle = -(step + roll) * 60f * Mathf.Deg2Rad;
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            Vector2 Place(Vector2 p)
            {
                var d = p - local[front];
                return pivot + new Vector2(c * d.x - s * d.y, s * d.x + c * d.y);
            }
            for (int i = 0; i < 6; i++)
                corners[i] = Place(local[i]);
            middle = Place(Vector2.zero);
            alpha = Mathf.SmoothStep(0f, 1f, Mathf.Min(t / k_Fade, (loop - t) / k_Fade));
        }

        static float Ease(float x)
        {
            x = Mathf.Clamp01(x);
            return x < 0.5f ? 4f * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 3f) / 2f;
        }

        /// <summary>The strip it rolls along, in pixels (its width and the height it needs).</summary>
        public Vector2 StripSize => new Vector2(Laps * Perimeter + 2f * LongSide, 2.2f) * m_Unit;

        void Update()
        {
            if (Still)
                return;
            Clock += Time.unscaledDeltaTime;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var corners = new Vector2[6];
            Pose(Still ? 0f : Clock, corners, out var middle, out float angle, out float alpha);
            if (Still)
                alpha = 1f;
            if (alpha <= 0.001f)
                return;
            var rect = GetPixelAdjustedRect();
            // Start far enough in that the first corner is inside the strip.
            var origin = Still ? rect.center - middle * m_Unit : new Vector2(rect.xMin + LongSide * 0.5f * m_Unit, rect.yMin);
            Vector2 Px(Vector2 u) => origin + u * m_Unit;
            var mid = Px(middle);
            float tint = color.a * alpha;

            // Halo: a ring from the crystal's edge out to nothing.
            for (int i = 0; i < 6; i++)
            {
                int j = (i + 1) % 6;
                var a = Px(corners[i]);
                var b = Px(corners[j]);
                var a2 = mid + (a - mid) * 1.7f;
                var b2 = mid + (b - mid) * 1.7f;
                Quad(vh, a, b, b2, a2, With(k_Mid, 0.28f * tint), With(k_Mid, 0.28f * tint), With(k_Mid, 0f), With(k_Mid, 0f));
            }

            // Crown facets, between the outline and the table (half way in), lit from the upper left.
            var light = new Vector2(-0.55f, 0.83f);
            for (int i = 0; i < 6; i++)
            {
                int j = (i + 1) % 6;
                var a = Px(corners[i]);
                var b = Px(corners[j]);
                var ta = mid + (a - mid) * 0.5f;
                var tb = mid + (b - mid) * 0.5f;
                var edge = (b - a).normalized;
                var outward = new Vector2(edge.y, -edge.x);
                float lit = Mathf.Clamp01(Vector2.Dot(outward, light));
                var outer = Color.Lerp(k_Deep, k_Bright, lit * lit);
                var inner = Color.Lerp(k_Mid, k_Bright, 0.35f + 0.5f * lit);
                Quad(vh, a, b, tb, ta, With(outer, tint), With(outer, tint), With(inner, tint), With(inner, tint));
            }

            // The table: a fan from a glowing middle.
            int centre = vh.currentVertCount;
            vh.AddVert(mid, With(k_Core, tint), Vector2.zero);
            for (int i = 0; i < 6; i++)
                vh.AddVert(mid + (Px(corners[i]) - mid) * 0.5f, With(Color.Lerp(k_Bright, k_Mid, 0.3f), tint), Vector2.zero);
            for (int i = 0; i < 6; i++)
                vh.AddTriangle(centre, centre + 1 + i, centre + 1 + (i + 1) % 6);

            // A glint on the upper-left facet, brightest as a side swings into the light.
            float swing = Mathf.Abs(Mathf.Sin(angle * 3f));
            var glint = mid + new Vector2(-0.32f, 0.36f) * m_Unit;
            float g = (0.25f + 0.75f * swing) * tint;
            float r = 0.22f * m_Unit * (0.7f + 0.3f * swing);
            // A four-pointed star: bright in the middle, gone at the tips.
            int star = vh.currentVertCount;
            vh.AddVert(glint, With(Color.white, g), Vector2.zero);
            for (int k = 0; k < 8; k++)
            {
                float a = k * 45f * Mathf.Deg2Rad;
                bool tip = k % 2 == 0;
                vh.AddVert(glint + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (tip ? r * 1.8f : r * 0.3f), With(Color.white, tip ? 0f : 0.5f * g), Vector2.zero);
            }
            for (int k = 0; k < 8; k++)
                vh.AddTriangle(star, star + 1 + k, star + 1 + (k + 1) % 8);
        }

        static Color32 With(Color c, float a) => new Color(c.r, c.g, c.b, a);

        static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 ca, Color32 cb, Color32 cc, Color32 cd)
        {
            int i = vh.currentVertCount;
            vh.AddVert(a, ca, Vector2.zero);
            vh.AddVert(b, cb, Vector2.zero);
            vh.AddVert(c, cc, Vector2.zero);
            vh.AddVert(d, cd, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }
    }
}
