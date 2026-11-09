using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Where the road guide is along its road and how it moves (N-279; the user: 「当玩家靠得越来越近的时候，那个引导点就会再往后跳一段，这样
    /// 可以持续引导玩家向前跑」). No scene objects, no springs to integrate: every pose is a pure function of the hop's clock, so a long
    /// frame cannot upset it and a robot can run it at any step. Distances are metres along the road.
    /// She comes within <see cref="Trigger"/>: it hops on. She turns back: it waits where it is, and bobs up now and then to be seen;
    /// only if she goes far off does it fade and come back to her. It stops at the end of the step, which is never past a seam
    /// that isn't open, and goes out when she reaches it.
    /// </summary>
    public sealed class RoadGuideWalk
    {
        /// <summary>Metres from her at which it first stands, and about where a hop leaves it.</summary>
        public const float Lead = 16f;
        /// <summary>She is this close: it goes (the user: 2 m). It lands about Lead ahead of her, so at her running 4.2 m/s that is a hop about every 3.3 s.</summary>
        public const float Trigger = 2f;
        public const float HopLength = 11f;
        /// <summary>This far ahead or behind her along the road (she turned back, or took a short cut): it comes back to her.</summary>
        public const float TooFarAhead = 60f, TooFarBehind = 25f;
        /// <summary>Hops longer than this would cross half the view: it fades and comes back instead.</summary>
        public const float LongestHop = 30f;
        /// <summary>Standing this long, it bobs up where it is: this way.</summary>
        public const float IdleEvery = 5f;
        /// <summary>She is at its last stop: it goes out, rather than stand in the camera's way.</summary>
        public const float GoesOutAt = 2.5f;
        const float k_Appear = 0.35f;

        // The hop. One hero move: a short crouch, the flight, a settle. Rises with the distance, within reason.
        const float k_Crouch = 0.09f, k_Settle = 0.34f;

        readonly float m_End, m_Sign;
        float m_From, m_To, m_Clock, m_Flight, m_Rise, m_Rest;
        bool m_Hopping, m_ComingBack;

        /// <summary>Where it stands, or where it is leaving from.</summary>
        public float Along => m_Hopping ? m_From : m_To;
        /// <summary>0 out of sight, 1 all there.</summary>
        public float Seen { get; private set; }
        public int Hops { get; private set; }
        public bool Hopping => m_Hopping;
        public bool AtEnd => Mathf.Abs(m_To - m_End) < 0.01f;

        public RoadGuideWalk(float her, float end)
        {
            m_End = end;
            m_Sign = end >= her ? 1f : -1f;
            m_To = m_From = Ahead(her);
        }

        /// <summary>This far ahead of her, but never past the end of the step.</summary>
        float Ahead(float her)
        {
            float wanted = her + m_Sign * Lead;
            return m_Sign > 0f ? Mathf.Min(wanted, m_End) : Mathf.Max(wanted, m_End);
        }

        /// <param name="her">How far along the road she is.</param>
        /// <param name="near">How far she is from it on the map.</param>
        /// <param name="show">The step is on and she can walk.</param>
        public void Step(float dt, float her, float near, bool show)
        {
            dt = Mathf.Max(dt, 0f);
            float gap = (m_To - her) * m_Sign;
            bool gone = AtEnd && !m_Hopping && near < GoesOutAt;
            bool wanted = show && !m_ComingBack && !gone;
            Seen = Mathf.MoveTowards(Seen, wanted ? 1f : 0f, dt / k_Appear);

            if (m_Hopping)
            {
                m_Clock += dt;
                if (m_Clock >= k_Crouch + m_Flight + k_Settle)
                {
                    m_Hopping = false;
                    m_From = m_To;
                    m_Rest = 0f;
                }
                return;
            }
            if (m_ComingBack)
            {
                if (Seen <= 0f)
                {
                    m_To = m_From = Ahead(her);
                    m_ComingBack = false;
                    m_Rest = 0f;
                }
                return;
            }
            if (!show || Seen <= 0f)
                return;
            if (gap > TooFarAhead || gap < -TooFarBehind)
            {
                m_ComingBack = true;
                return;
            }
            m_Rest += dt;
            if (near < Trigger || gap < Trigger)
            {
                float next = (m_To + m_Sign * HopLength - her) * m_Sign < Lead ? Ahead(her) : m_To + m_Sign * HopLength;
                next = m_Sign > 0f ? Mathf.Min(next, m_End) : Mathf.Max(next, m_End);
                float length = Mathf.Abs(next - m_To);
                if (length > LongestHop)
                    m_ComingBack = true;
                else if (length > 0.5f)
                    Begin(next, length);
            }
            if (!m_Hopping && !m_ComingBack && m_Rest >= IdleEvery)
                Begin(m_To, 0f);
        }

        void Begin(float to, float length)
        {
            m_From = m_To;
            m_To = to;
            m_Clock = 0f;
            m_Flight = FlightOf(length);
            m_Rise = RiseOf(length);
            m_Hopping = true;
            m_Rest = 0f;
            if (length > 0f)
                Hops++;
        }

        public static float FlightOf(float length) => Mathf.Clamp(0.42f + length * 0.022f, 0.42f, 0.85f);
        public static float RiseOf(float length) => Mathf.Clamp(0.5f + length * 0.08f, 0.5f, 1.9f);
        public static float LengthOfHop(float flight) => k_Crouch + flight + k_Settle;

        /// <summary>This moment: how far along the road, how high above its rest, how tall (1 at rest).</summary>
        public void Pose(out float along, out float height, out float stretch)
        {
            if (!m_Hopping)
            {
                along = m_To;
                height = 0f;
                stretch = 1f;
                return;
            }
            Hop(m_Clock, m_Flight, m_Rise, out float part, out height, out stretch);
            along = Mathf.Lerp(m_From, m_To, part);
        }

        /// <summary>
        /// A hop as a pure function of time. Crouch ease-in; flight a true parabola over a travel that starts and lands soft, stretching
        /// at speed; on landing it squashes a little and settles, damped, to exactly 1. Nothing here can overshoot along the road.
        /// </summary>
        public static void Hop(float t, float flight, float rise, out float part, out float height, out float stretch)
        {
            if (t < k_Crouch)
            {
                float c = t / k_Crouch;
                part = 0f;
                height = 0f;
                stretch = 1f - 0.22f * c * c;
                return;
            }
            float x = (t - k_Crouch) / flight;
            if (x < 1f)
            {
                float soft = x * x * x * (x * (6f * x - 15f) + 10f);
                part = 0.4f * x + 0.6f * soft;
                height = rise * 4f * x * (1f - x);
                float leaving = Mathf.Clamp01(1f - x / 0.18f);
                stretch = 1f + 0.2f * Mathf.Sin(Mathf.PI * x) - 0.22f * leaving * leaving;
                return;
            }
            float settle = Mathf.Min(t - k_Crouch - flight, k_Settle);
            part = 1f;
            height = 0f;
            stretch = 1f - 0.26f * Mathf.Exp(-8f * settle) * Mathf.Sin(22f * settle) * (1f - settle / k_Settle);
        }
    }
}
