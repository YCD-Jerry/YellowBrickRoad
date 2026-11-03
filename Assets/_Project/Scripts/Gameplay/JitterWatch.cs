using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Notices a companion shaking on the spot (N-20; the user: "as soon as this has gone on for a second, solve it"): over
    /// the last second he has moved or turned a fair way, got almost nowhere, and changed direction at least twice.
    /// Walking, turning once, standing and small steering wobbles don't count. Plain logic with no Unity objects, so
    /// RoadWalkChecks can feed it made-up motion in the editor.
    /// </summary>
    public sealed class JitterWatch
    {
        const float k_Span = 1f;            // s looked back over
        const float k_SampleEvery = 0.04f;  // s
        const float k_MinPath = 0.25f;      // m travelled in the span before it counts
        const float k_MinTurn = 40f;        // degrees turned in the span before it counts
        const float k_MaxNet = 0.4f;        // what he got, as a part of what he travelled
        const float k_StepNoise = 0.004f;   // m between samples: less is standing
        const float k_TurnNoise = 0.8f;     // degrees between samples: less is standing
        const int k_MinReversals = 2;

        struct Sample
        {
            public float Time, Yaw;
            public Vector3 Position;
        }

        readonly Sample[] m_Samples = new Sample[64];
        int m_First, m_Count;
        float m_Time, m_LastSample = -1f;

        public void Reset()
        {
            m_Count = 0;
            m_First = 0;
            m_LastSample = -1f;
        }

        /// <summary>Feeds this frame; true when he has been shaking for the last second.</summary>
        public bool Feed(float dt, Vector3 position, float yaw)
        {
            m_Time += dt;
            if (m_LastSample >= 0f && m_Time - m_LastSample < k_SampleEvery)
                return false;
            m_LastSample = m_Time;
            if (m_Count == m_Samples.Length)
            {
                m_First = (m_First + 1) % m_Samples.Length;
                m_Count--;
            }
            m_Samples[(m_First + m_Count) % m_Samples.Length] = new Sample { Time = m_Time, Yaw = yaw, Position = position };
            m_Count++;
            while (m_Count > 2 && m_Time - m_Samples[(m_First + 1) % m_Samples.Length].Time >= k_Span)
            {
                m_First = (m_First + 1) % m_Samples.Length;
                m_Count--;
            }
            if (m_Time - m_Samples[m_First].Time < k_Span * 0.95f)
                return false;
            return Shaking();
        }

        bool Shaking()
        {
            float path = 0f, turn = 0f, netTurn = 0f, lastTurn = 0f;
            int moves = 0, turns = 0;
            var lastStep = Vector3.zero;
            for (int i = 1; i < m_Count; i++)
            {
                var a = m_Samples[(m_First + i - 1) % m_Samples.Length];
                var b = m_Samples[(m_First + i) % m_Samples.Length];
                var step = b.Position - a.Position;
                step.y = 0f;
                if (step.magnitude > k_StepNoise)
                {
                    path += step.magnitude;
                    if (lastStep != Vector3.zero && Vector3.Dot(step, lastStep) < 0f)
                        moves++;
                    lastStep = step;
                }
                float degrees = Mathf.DeltaAngle(a.Yaw, b.Yaw);
                netTurn += degrees;
                if (Mathf.Abs(degrees) > k_TurnNoise)
                {
                    turn += Mathf.Abs(degrees);
                    if (lastTurn != 0f && degrees * lastTurn < 0f)
                        turns++;
                    lastTurn = degrees;
                }
            }
            var net = m_Samples[(m_First + m_Count - 1) % m_Samples.Length].Position - m_Samples[m_First].Position;
            net.y = 0f;
            return (path > k_MinPath && net.magnitude < path * k_MaxNet && moves >= k_MinReversals)
                || (turn > k_MinTurn && Mathf.Abs(netTurn) < turn * k_MaxNet && turns >= k_MinReversals);
        }
    }
}
