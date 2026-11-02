using System.Collections.Generic;
using UnityEngine;
using YBR.Core;

namespace YBR.UI
{
    /// <summary>
    /// The top-left line as a guide (G-2, G-3, the user 2026-11-02). When nothing is asked of the player but she can
    /// walk, it says "Follow the yellow brick road", on every chapter with a road, by itself, so a director needs no
    /// call for it and any SetObjective simply takes over. When she stands about or wanders for a long time without
    /// the step moving on, the line pulses softly a few times to bring her eye back to it.
    /// </summary>
    public class ObjectiveGuide : MonoBehaviour
    {
        // ---- The thresholds, all in seconds of play (a pause, a page or a line being spoken doesn't count) or metres. ----

        /// <summary>Free to walk with no objective and nobody talking for this long: the road line appears.</summary>
        public static float RoadLineDelay = 6f;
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

        // No road to follow: the Kansas farm, and inside the Emerald City.
        static readonly string[] k_NoRoad = { "Ch0_Prologue", "Ch6_EmeraldCity" };

        struct Sample
        {
            public float Time;
            public Vector3 Position;
            public float Distance;      // to the nearest marker, or -1
        }

        Hud m_Hud;
        bool m_RoadAllowed;
        float m_Calm;
        bool m_RoadLine;
        int m_RoadStamp;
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
            m_RoadAllowed = System.Array.IndexOf(k_NoRoad, gameObject.scene.name) < 0;
            m_NextNudge = NudgeAfter;
        }

        void Update()
        {
            if (m_Hud == null)
                return;
            float dt = Time.deltaTime;
            bool free = m_Hud.PlayerHasControl && !m_Hud.NarrationShowing && m_Hud.FadeAlpha < 0.5f && !LoadingScreen.Showing;
            bool talking = m_Hud.SubtitleShowing;

            UpdateRoadLine(free, talking, dt);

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

        void UpdateRoadLine(bool free, bool talking, float dt)
        {
            if (m_RoadLine && m_Hud.ObjectiveStamp != m_RoadStamp)
                m_RoadLine = false;     // a director has spoken
            m_Calm = free && !talking ? m_Calm + dt : 0f;
            if (m_RoadLine && !free)
            {
                m_Hud.ClearObjective();
                m_RoadLine = false;
            }
            else if (m_RoadAllowed && free && !m_Hud.ObjectiveShowing && m_Calm >= RoadLineDelay)
            {
                m_Hud.SetObjective(Loc.Get(Loc.UI, "hud_follow_road"));
                m_RoadLine = true;
                m_RoadStamp = m_Hud.ObjectiveStamp;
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
