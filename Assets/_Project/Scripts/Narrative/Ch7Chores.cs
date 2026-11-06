using System;
using UnityEngine;

namespace YBR.Narrative
{
    /// <summary>
    /// The three jobs the Witch sets (book XII: the pots and kettles, the floor, the fire; N-168), as small panels in the manner of Among Us: nothing to fail,
    /// each a different hand, 10 to 20 s. Rules only, in fixed steps, so a bot can play them in the editor; Ch7ChorePanel draws them. Pointer is 0-1 across the picture.
    /// </summary>
    public abstract class Ch7Chore
    {
        public float Progress { get; protected set; }
        public bool Done => Progress >= 1f;

        /// <summary>A sound by its code, and how loud.</summary>
        public event Action<string, float> Sounded;
        protected void Sound(string key, float volume) => Sounded?.Invoke(key, volume);

        public abstract void Tick(float dt, Vector2 pointer, bool held, bool pressed);
    }

    /// <summary>
    /// Scrub the pot: hold and rub, the grime comes off under the cloth as far as it moves. Mouse button or F. Where the metal is comes from the clean picture's alpha
    /// when GPT's pictures are in (N-194), else from the drawn pot and kettle.
    /// </summary>
    public class Ch7Scrub : Ch7Chore
    {
        public const int W = 192, H = 120;     // fine enough that the wiped edge is smooth at three fifths of the screen (commander, N-194 review)
        // The brush is soft (commander's review: hard-edged strokes left steps and stripes where they overlapped): it takes most at its middle and nothing at its
        // edge, so it is a little wider and rubs a little harder to clean as fast as before.
        const float k_Brush = 0.08f, k_Rub = 2.6f, k_Enough = 0.93f;

        public readonly float[] Grime = new float[W * H];
        readonly float m_Whole;
        Vector2 m_Last;
        bool m_Known;
        float m_NextRub;

        /// <summary>The pot on the left, the kettle with its spout on the right. Shared with the panel's picture.</summary>
        public static bool IsMetal(float u, float v)
        {
            float pot = Sq((u - 0.28f) / 0.19f) + Sq((v - 0.42f) / 0.27f);
            bool potLip = Mathf.Abs(v - 0.70f) < 0.035f && Mathf.Abs(u - 0.28f) < 0.2f;
            float kettle = Sq((u - 0.72f) / 0.15f) + Sq((v - 0.42f) / 0.25f);
            bool spout = u > 0.82f && u < 0.95f && v > 0.40f + (u - 0.82f) * 0.8f && v < 0.50f + (u - 0.82f) * 1.2f;
            return pot < 1f || potLip || kettle < 1f || spout;
        }

        static float Sq(float x) => x * x;

        /// <summary>The grime at (u, v), 0-1, between the cells as the picture shows it.</summary>
        public float GrimeAt(float u, float v)
        {
            float fx = Mathf.Clamp(u * W - 0.5f, 0f, W - 1.001f), fy = Mathf.Clamp(v * H - 0.5f, 0f, H - 1.001f);
            int x = (int)fx, y = (int)fy;
            float tx = fx - x, ty = fy - y;
            float a = Mathf.Lerp(Grime[x + y * W], Grime[x + 1 + y * W], tx);
            float b = Mathf.Lerp(Grime[x + (y + 1) * W], Grime[x + 1 + (y + 1) * W], tx);
            return Mathf.Lerp(a, b, ty);
        }

        public Ch7Scrub(Func<float, float, bool> metal = null)
        {
            metal ??= IsMetal;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if (metal((x + 0.5f) / W, (y + 0.5f) / H))
                    {
                        Grime[x + y * W] = 1f;
                        m_Whole += 1f;
                    }
        }

        public override void Tick(float dt, Vector2 pointer, bool held, bool pressed)
        {
            float moved = m_Known ? (pointer - m_Last).magnitude : 0f;
            m_Last = pointer;
            m_Known = true;
            m_NextRub -= dt;
            if (!held || moved <= 0f || Done)
                return;
            float take = Mathf.Min(0.5f, moved * k_Rub);     // at most half the grime a frame: a fast stroke still leaves a soft edge
            float left = 0f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = x + y * W;
                    if (Grime[i] <= 0f)
                        continue;
                    float du = (x + 0.5f) / W - pointer.x, dv = ((y + 0.5f) / H - pointer.y) * 0.625f;
                    float near = 1f - (du * du + dv * dv) / (k_Brush * k_Brush);
                    if (near > 0f)
                        Grime[i] = Mathf.Max(0f, Grime[i] - take * near * near);
                    left += Grime[i];
                }
            Progress = Mathf.Clamp01((1f - left / m_Whole) / k_Enough);
            if (m_NextRub <= 0f)
            {
                m_NextRub = 0.34f;
                Sound("SFX-136_cloth_wipe", 0.4f);       // a light wet rub on copper (音效, 2026-11-07)
            }
        }
    }

    /// <summary>Sweep the floor: the broom goes where the pointer goes and pushes the ash with it, into the pan. No button.</summary>
    public class Ch7Sweep : Ch7Chore
    {
        public const int Count = 20;
        const float k_Reach = 0.1f;
        public static readonly Rect Pan = new(0.84f, 0.3f, 0.14f, 0.4f);

        public readonly Vector2[] Ash = new Vector2[Count];
        public readonly bool[] Gathered = new bool[Count];
        public Vector2 Broom { get; private set; } = new(0.1f, 0.5f);
        public float Lean { get; private set; }
        Vector2 m_Last;
        bool m_Known;
        float m_NextSwish;
        int m_Gathered;

        public Ch7Sweep(int seed = 7)
        {
            var random = new System.Random(seed);
            for (int i = 0; i < Count; i++)
                Ash[i] = new Vector2(0.08f + (float)random.NextDouble() * 0.62f, 0.14f + (float)random.NextDouble() * 0.72f);
        }

        public override void Tick(float dt, Vector2 pointer, bool held, bool pressed)
        {
            var moved = m_Known ? pointer - m_Last : Vector2.zero;
            m_Last = pointer;
            m_Known = true;
            Broom = pointer;
            Lean = Mathf.Lerp(Lean, Mathf.Clamp(moved.x * 90f, -1f, 1f), 1f - Mathf.Exp(-dt / 0.08f));
            m_NextSwish -= dt;
            bool pushed = false;
            for (int i = 0; i < Count; i++)
            {
                if (Gathered[i] || (Ash[i] - pointer).sqrMagnitude > k_Reach * k_Reach || moved.sqrMagnitude <= 0f)
                    continue;
                // The stroke toward the pan takes the ash with it; the broom comes back lifted, as a broom does.
                if (Vector2.Dot(moved, Pan.center - Ash[i]) <= 0f)
                    continue;
                Ash[i] += moved;
                // Never into a corner the broom can't get behind.
                Ash[i].x = Mathf.Clamp(Ash[i].x, 0.06f, 0.94f);
                Ash[i].y = Mathf.Clamp(Ash[i].y, 0.06f, 0.94f);
                pushed = true;
                if (Pan.Contains(Ash[i]))
                {
                    Gathered[i] = true;
                    m_Gathered++;
                    Progress = m_Gathered / (float)Count;
                }
            }
            if (pushed && m_NextSwish <= 0f)
            {
                m_NextSwish = 0.3f;
                Sound("SFX-62_corn_rustle", 0.5f);
            }
        }
    }

    /// <summary>
    /// Feed the fire, once (N-194, after Genshin's cooking): a needle swings to and fro over a half dial, slow at the ends and quick in the middle; F or a click while it is in the
    /// bright band lays the log on and the fire takes. Early or late only sends up sparks, and the band moves.
    /// </summary>
    public class Ch7Stoke : Ch7Chore
    {
        public const float ZoneWidth = 0.16f;
        const float k_Swing = 1.7f, k_Rest = 0.45f;

        /// <summary>0 at the dial's left end, 1 at its right.</summary>
        public float Mark { get; private set; }
        public float Zone { get; private set; }
        public float Sparks { get; private set; }
        public float Flare { get; private set; }
        readonly System.Random m_Random;
        float m_Clock, m_Rest;

        public Ch7Stoke(int seed = 11)
        {
            m_Random = new System.Random(seed);
            Zone = NewZone(0.5f);
        }

        float NewZone(float away)
        {
            float next;
            do
                next = 0.18f + (float)m_Random.NextDouble() * 0.64f;
            while (Mathf.Abs(next - away) < 0.2f);
            return next;
        }

        public override void Tick(float dt, Vector2 pointer, bool held, bool pressed)
        {
            m_Clock += dt;
            m_Rest -= dt;
            // A pendulum: a whole swing there and back each k_Swing seconds.
            Mark = 0.5f - 0.5f * Mathf.Cos(m_Clock / k_Swing * 2f * Mathf.PI);
            Sparks = Mathf.Max(0f, Sparks - dt / 0.4f);
            Flare = Mathf.Max(0f, Flare - dt / 0.5f);
            if (!pressed || m_Rest > 0f || Done)
                return;
            m_Rest = k_Rest;
            if (Mathf.Abs(Mark - Zone) > ZoneWidth * 0.5f)
            {
                Sparks = 1f;
                Sound("SFX-03_stick", 0.35f);
                Zone = NewZone(Zone);
                return;
            }
            Flare = 1f;
            Progress = 1f;
            Sound("SFX-05_stick_land", 0.9f);
        }
    }

    /// <summary>
    /// Take the rubbish out (N-194, after sweeping; as in Among Us): hold the bag by its knot and draw it straight up out of the bin. Pulled to one side it catches on the rim
    /// and won't come; straight, it follows the hand. Done when its bottom clears the rim.
    /// </summary>
    public class Ch7Trash : Ch7Chore
    {
        public const float BinX = 0.5f, BinHalf = 0.13f, Rim = 0.62f, BagHalf = 0.1f, BagHeight = 0.52f, Start = 0.12f;
        const float k_Straight = 0.045f, k_Clear = 0.03f;

        /// <summary>The bag's bottom, 0-1 up the picture.</summary>
        public float Bottom { get; private set; } = Start;
        /// <summary>Where across it hangs, and how far it leans toward the hand (-1 to 1) while caught.</summary>
        public float X { get; private set; } = BinX;
        public float Lean { get; private set; }
        public bool Caught { get; private set; }
        bool m_Holding;
        float m_Grip, m_NextRustle, m_NextBump;

        public override void Tick(float dt, Vector2 pointer, bool held, bool pressed)
        {
            m_NextRustle -= dt;
            m_NextBump -= dt;
            float top = Bottom + BagHeight;
            if (pressed && Mathf.Abs(pointer.x - X) < BagHalf * 1.6f && pointer.y > top - 0.22f && pointer.y < top + 0.1f)
            {
                m_Holding = true;
                m_Grip = pointer.y - Bottom;
            }
            if (!held)
                m_Holding = false;
            float off = pointer.x - BinX;
            bool inside = Bottom < Rim + k_Clear;
            Caught = m_Holding && inside && Mathf.Abs(off) > k_Straight;
            float leanTo = Caught ? Mathf.Clamp(off / 0.15f, -1f, 1f) : 0f;
            Lean = Mathf.Lerp(Lean, leanTo, 1f - Mathf.Exp(-dt / 0.06f));
            if (!m_Holding || Done)
                return;
            if (Caught)
            {
                // Caught on the rim: it leans toward the hand and stays where it is.
                X = BinX + Mathf.Clamp(off, -0.012f, 0.012f);
                if (m_NextBump <= 0f && pointer.y - m_Grip > Bottom + 0.01f)
                {
                    m_NextBump = 0.5f;
                    Sound("SFX-03_stick", 0.4f);
                }
                return;
            }
            // Straight up: it follows the hand, never back down into the bin.
            float want = Mathf.Clamp(pointer.y - m_Grip, Start, 1f);
            if (want > Bottom + 0.002f && m_NextRustle <= 0f)
            {
                m_NextRustle = 0.3f;
                Sound("SFX-23_quilt_rustle", 0.5f);
            }
            Bottom = Mathf.Max(Bottom, want);
            X = inside ? BinX + Mathf.Clamp(off, -k_Straight, k_Straight) : pointer.x;
            Progress = Mathf.Clamp01((Bottom - Start) / (Rim + k_Clear - Start));
        }
    }
}
