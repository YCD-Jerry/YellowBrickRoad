using System.Collections.Generic;
using UnityEngine;
using YBR.Core;

namespace YBR.UI
{
    /// <summary>
    /// The top-left line as a guide (G-3, the user 2026-11-02). When she stands about or wanders for a long time without the
    /// step moving on, the line pulses softly a few times to bring her eye back to it. It no longer writes a line of its own:
    /// with nothing asked of her the corner stays empty, and the road line is written by the directors only where she must walk
    /// on for the story to go on (N-161, the user: it was popping up even on the raft; the list is in docs/backlog/2026-11-05-playtest.md).
    /// </summary>
    public class ObjectiveGuide : MonoBehaviour
    {
        // ---- The thresholds, all in seconds of play (a pause, a page or a line being spoken doesn't count) or metres. ----

        /// <summary>The step hasn't moved on for this long: the line may start to pulse.</summary>
        public static float NudgeAfter = 45f;
        /// <summary>...if over this many seconds she has got nowhere:</summary>
        public static float LostWindow = 25f;
        /// <summary>...less than this far from where she was (standing, or running in circles),</summary>
        public static float LostRadius = 10f;
        /// <summary>...or, when the step has a marker, less than this much nearer to it (walking the wrong way).</summary>
        public static float MinApproach = 3f;
        /// <summary>Between one pulse and the next while she stays lost.</summary>
        public static float NudgeRepeat = 20f;
        /// <summary>One nudge: three soft pulses across this long.</summary>
        public const float PulseLength = 2.7f;

        const int k_Pulses = 3;
        const float k_PulseEdge = 0.25f;
        const float k_DimTo = 0.55f;
        const float k_Swell = 0.022f;
        static readonly Color k_Gold = new(1f, 0.83f, 0.45f, 1f);

        struct Sample
        {
            public float Time;
            public Vector3 Position;
            public float Distance;      // to the nearest marker, or -1
        }

        Hud m_Hud;
        int m_Stamp = -1;
        float m_Stuck;
        float m_NextNudge;
        float m_Clock;
        float m_NextSample;
        readonly Queue<Sample> m_Samples = new();
        float m_PulseT = -1f;
        Color m_TextColor;

        public void Bind(Hud hud)
        {
            m_Hud = hud;
            m_NextNudge = NudgeAfter;
        }

        void Update()
        {
            if (m_Hud == null)
                return;
            float dt = Time.deltaTime;
            bool free = m_Hud.PlayerHasControl && !m_Hud.NarrationShowing && m_Hud.FadeAlpha < 0.5f && !LoadingScreen.Showing;
            bool talking = m_Hud.SubtitleShowing;

            if (m_Hud.ObjectiveStamp != m_Stamp)
                ResetProgress();
            if (!free || !m_Hud.ObjectiveShowing)
            {
                StopPulse();
                return;
            }
            if (talking)
                return;
            m_Stuck += dt;
            m_Clock += dt;
            var player = m_Hud.PlayerTransform;
            if (player == null)
                return;
            float distance = m_Hud.Markers != null && m_Hud.Markers.NearestDistance(player.position, out float d) ? d : -1f;
            if (m_Clock >= m_NextSample)
            {
                m_NextSample = m_Clock + 1f;
                m_Samples.Enqueue(new Sample { Time = m_Clock, Position = player.position, Distance = distance });
                while (m_Samples.Count > 1 && m_Clock - m_Samples.Peek().Time > LostWindow + 1f)
                    m_Samples.Dequeue();
            }
            if (m_PulseT < 0f && m_Stuck >= m_NextNudge && !m_Hud.PlayerHasTarget && IsLost(player.position, distance))
            {
                m_NextNudge = m_Stuck + NudgeRepeat;
                m_PulseT = 0f;
                m_TextColor = m_Hud.ObjectiveLabel.Text.color;
            }
        }

        bool IsLost(Vector3 position, float distance)
        {
            if (m_Samples.Count == 0)
                return false;
            var then = m_Samples.Peek();
            if (m_Clock - then.Time < LostWindow)
                return false;
            if (Vector3.Distance(position, then.Position) < LostRadius)
                return true;
            return distance >= 0f && then.Distance >= 0f && then.Distance - distance < MinApproach;
        }

        void ResetProgress()
        {
            m_Stamp = m_Hud.ObjectiveStamp;
            m_Stuck = 0f;
            m_NextNudge = NudgeAfter;
            m_Samples.Clear();
            StopPulse();
        }

        void LateUpdate()
        {
            if (m_PulseT < 0f)
                return;
            m_PulseT += Time.deltaTime;
            if (m_PulseT >= PulseLength)
            {
                StopPulse();
                return;
            }
            Pulse(m_PulseT, out float gold, out float alpha);
            var color = Color.Lerp(m_TextColor, k_Gold, gold);
            color.a = m_TextColor.a * alpha;
            m_Hud.ObjectiveLabel.Text.color = color;
            m_Hud.ObjectiveRect.localScale = Vector3.one * (1f + k_Swell * gold);
        }

        void StopPulse()
        {
            if (m_PulseT < 0f)
                return;
            m_PulseT = -1f;
            m_Hud.ObjectiveLabel.Text.color = m_TextColor;
            m_Hud.ObjectiveRect.localScale = Vector3.one;
        }

        /// <summary>
        /// The nudge as a pure function of time, so it can be checked by sampling: it starts and ends exactly at rest,
        /// and in between the line warms to gold and swells a hair at each peak, and dims gently between them. Sine,
        /// never a hard on/off: it should draw the eye, not flash.
        /// </summary>
        public static void Pulse(float t, out float gold, out float alpha)
        {
            float envelope = Mathf.SmoothStep(0f, 1f, t / k_PulseEdge) * Mathf.SmoothStep(0f, 1f, (PulseLength - t) / k_PulseEdge);
            float phase = Mathf.PI * k_Pulses * t / PulseLength;
            float wave = Mathf.Sin(phase);
            gold = envelope * (1f - wave * wave);
            alpha = 1f - envelope * (1f - k_DimTo) * wave * wave;
        }
    }
}
