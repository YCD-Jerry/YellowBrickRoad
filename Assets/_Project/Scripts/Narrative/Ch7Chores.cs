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

    /// <summary>Scrub the pot and the kettle: hold and rub, the grime comes off under the cloth as far as it moves. Mouse button or F.</summary>
    public class Ch7Scrub : Ch7Chore
    {
        public const int W = 64, H = 40;
        const float k_Brush = 0.06f, k_Rub = 1.6f, k_Enough = 0.93f;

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

        public Ch7Scrub()
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if (IsMetal((x + 0.5f) / W, (y + 0.5f) / H))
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
            float take = Mathf.Min(1f, moved * k_Rub);
            float left = 0f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = x + y * W;
                    if (Grime[i] <= 0f)
                        continue;
                    float du = (x + 0.5f) / W - pointer.x, dv = ((y + 0.5f) / H - pointer.y) * 0.625f;
                    if (du * du + dv * dv < k_Brush * k_Brush)
                        Grime[i] = Mathf.Max(0f, Grime[i] - take);
                    left += Grime[i];
                }
            Progress = Mathf.Clamp01((1f - left / m_Whole) / k_Enough);
            if (m_NextRub <= 0f)
            {
                m_NextRub = 0.34f;
                Sound("SFX-23_quilt_rustle", 0.55f);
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

    /// <summary>Feed the fire: a mark runs along the bar, F or a click as it crosses the good place puts a log on. Early or late only sends up sparks.</summary>
    public class Ch7Stoke : Ch7Chore
    {
        public const int Logs = 8;
        public const float ZoneWidth = 0.2f;
        const float k_Crossing = 1.25f, k_Rest = 0.3f;

        public float Mark { get; private set; }
        public float Zone { get; private set; } = 0.62f;
        public int Laid { get; private set; }
        public float Sparks { get; private set; }
        public float Flare { get; private set; }
        readonly System.Random m_Random;
        float m_Clock, m_Rest;

        public Ch7Stoke(int seed = 11) => m_Random = new System.Random(seed);

        public override void Tick(float dt, Vector2 pointer, bool held, bool pressed)
        {
            m_Clock += dt;
            m_Rest -= dt;
            Mark = Mathf.PingPong(m_Clock / k_Crossing, 1f);
            Sparks = Mathf.Max(0f, Sparks - dt / 0.4f);
            Flare = Mathf.Max(0f, Flare - dt / 0.5f);
            if (!pressed || m_Rest > 0f || Done)
                return;
            m_Rest = k_Rest;
            if (Mathf.Abs(Mark - Zone) > ZoneWidth * 0.5f)
            {
                Sparks = 1f;
                Sound("SFX-03_stick", 0.35f);
                return;
            }
            Laid++;
            Flare = 1f;
            Progress = Laid / (float)Logs;
            Sound("SFX-05_stick_land", 0.9f);
            // Somewhere else along the bar, not next door.
            float next;
            do
                next = 0.14f + (float)m_Random.NextDouble() * 0.72f;
            while (Mathf.Abs(next - Zone) < 0.25f);
            Zone = next;
        }
    }
}
