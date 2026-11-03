using System.Text;
using UnityEditor;
using UnityEngine;
using YBR.Gameplay;

namespace YBR.EditorTools
{
    /// <summary>
    /// Data checks for N-14 and N-20, in edit mode, never in Play: the real <see cref="PartyStroll"/> walking a straight
    /// road with a Dorothy who walks, stops and drifts across it, and the real <see cref="JitterWatch"/> fed made-up motion.
    /// No NavMesh and no avoidance: each stands for what the numbers ask of the party, not for how it looks.
    /// </summary>
    public static class RoadWalkChecks
    {
        const float k_Step = 0.1f, k_Half = 1.2f;

        [MenuItem("YBR/Check/Companions on the road")]
        static void Menu() => Debug.Log(Run());

        public static string Run()
        {
            var report = new StringBuilder();
            foreach (var temper in new[] { PartyStroll.Temper.Lively, PartyStroll.Temper.Roamer, PartyStroll.Temper.Steady, PartyStroll.Temper.Laggard })
                report.AppendLine(Walk(temper));
            report.AppendLine(Shake("walks straight", t => new Vector3(0f, 0f, 1.4f * t), t => 0f));
            report.AppendLine(Shake("walks a curve", t => new Vector3(Mathf.Sin(t) * 3f, 0f, Mathf.Cos(t) * 3f), t => t * Mathf.Rad2Deg));
            report.AppendLine(Shake("stands, tiny drift", t => new Vector3(Mathf.Sin(t * 20f) * 0.002f, 0f, 0f), t => 0f));
            report.AppendLine(Shake("turns once to look", t => Vector3.zero, t => Mathf.Min(t, 1.5f) * 80f));
            report.AppendLine(Shake("side to side, 4 Hz", t => new Vector3(Mathf.Sin(t * 25f) * 0.08f, 0f, 0f), t => 0f));
            report.AppendLine(Shake("side to side, 1 Hz", t => new Vector3(Mathf.Sin(t * 6.3f) * 0.25f, 0f, 0f), t => 0f));
            report.AppendLine(Shake("yaw to and fro", t => Vector3.zero, t => Mathf.Sin(t * 12f) * 25f));
            return report.ToString();
        }

        static string Walk(PartyStroll.Temper temper)
        {
            var stroll = new PartyStroll(temper, 7);
            var random = new System.Random(3);
            float her = 0f, herAcross = 0f, drift = 0f, stopUntil = 0f, he = -2f, heAcross = 0.8f;
            int samples = 0, onRoad = 0, pausedSteps = 0, pauses = 0;
            bool wasPaused = false;
            var gaps = new System.Collections.Generic.List<float>();
            for (float t = 0f; t < 300f; t += k_Step)
            {
                if (t >= stopUntil && random.NextDouble() < 0.002)
                    stopUntil = t + 3f;
                float herSpeed = t < stopUntil ? 0f : 1.4f;
                if (random.NextDouble() < 0.02)
                    drift = (float)random.NextDouble() * 1.6f - 0.8f;
                herAcross = Mathf.MoveTowards(herAcross, drift, 0.5f * k_Step);
                her += herSpeed * k_Step;
                float gap = new Vector2(he - her, heAcross - herAcross).magnitude;
                stroll.TickRoad(t, her, herAcross, 1, herSpeed, he, gap, k_Half);
                bool paused = stroll.Current == PartyStroll.Gait.Pause;
                if (paused && herSpeed > 0.4f)
                {
                    if (!wasPaused)
                        pauses++;
                    pausedSteps++;
                }
                if (!paused)
                {
                    float speed = stroll.RoadSpeedNow(4.5f);
                    he += Mathf.Sign(stroll.RoadAlong - he) * Mathf.Min(speed * k_Step, Mathf.Abs(stroll.RoadAlong - he));
                    heAcross = Mathf.MoveTowards(heAcross, stroll.RoadAcross, 0.8f * k_Step);
                }
                wasPaused = paused;
                samples++;
                if (Mathf.Abs(heAcross) <= k_Half + 0.3f)
                    onRoad++;
                if (herSpeed > 0.4f)
                    gaps.Add(gap);
            }
            gaps.Sort();
            return $"{temper,-8} on the road {100f * onRoad / samples:F0}%; gap while she walks p50 {gaps[gaps.Count / 2]:F1} p95 {gaps[gaps.Count * 95 / 100]:F1} max {gaps[^1]:F1} m; stops while she walks {pauses} in 5 min, {pausedSteps * k_Step:F0} s in all";
        }

        static string Shake(string name, System.Func<float, Vector3> position, System.Func<float, float> yaw)
        {
            var watch = new JitterWatch();
            for (float t = 0f; t < 6f; t += 1f / 60f)
                if (watch.Feed(1f / 60f, position(t), yaw(t)))
                    return $"{name}: shaking noticed at {t:F2} s";
            return $"{name}: not noticed";
        }
    }
}
