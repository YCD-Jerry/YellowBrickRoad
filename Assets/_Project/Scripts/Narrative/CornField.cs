using System.Collections.Generic;
using UnityEngine;
using YBR.Audio;
using YBR.Gameplay;

namespace YBR.Narrative
{
    /// <summary>
    /// Chapter 2's magic answer (docs/QUALITY_BAR.md, section 5; Chapter 1's is the sunflowers): the corn knows she is there.
    /// As Dorothy comes along it the nearest stalks lean away and make room, each a moment behind the next, and stand up
    /// again when she has gone. Stalks between the player's view and her bow right down: the corn has no colliders, so the
    /// camera stands in it, and leaves must never hide the Scarecrow's first steps. When the Scarecrow finds his feet a long wave of wind runs out from him through the whole
    /// field, throwing up a little gold dust. Stalks lean about their base on top of their shader's wind. Step advances by a
    /// fixed amount of time, so edit-mode samples run the same numbers. No colliders: corn is walked through.
    /// </summary>
    public class CornField : MonoBehaviour
    {
        const float k_Near = 4.5f;              // she moves stalks this far off (m)
        const float k_Part = 13f;               // degrees, right beside her
        const float k_HalfLife = 0.28f;
        const float k_ViewWidth = 1.5f;         // stalks this close to her line of view bow (m)
        const float k_ViewLean = 74f;           // degrees, on the line itself
        const float k_WaveSpeed = 3.6f;         // m/s
        const float k_WaveWidth = 4.2f;         // m
        const float k_WaveLean = 42f;           // degrees at its start
        const float k_WaveFade = 6f;            // seconds to about a third: still strong at the far fence
        const float k_WaveRecoil = 0.4f;        // the corn swings back this share of the way toward him behind the front
        const float k_WaveLife = 10f;
        const float k_AmongCorn = 1f;           // she is among the corn this near a stalk (m)
        const float k_RustleEvery = 1.1f;       // she rustles it every so many metres

        [SerializeField] ParticleSystem m_Dust;

        struct Stalk
        {
            public Transform Root;
            public Quaternion Rest;
            public Vector3 At, Lean;
            public float Stagger;
            public int DustedWave;
        }

        Stalk[] m_Stalks;
        readonly List<(Vector3 from, float at)> m_Waves = new();
        Transform m_Player;
        float m_Time;
        int m_WaveCount;
        float m_NearestStalk = float.MaxValue;
        Vector3 m_LastRustle;

        public void Configure(ParticleSystem dust) => m_Dust = dust;

        void Gather()
        {
            m_Stalks = new Stalk[transform.childCount];
            var random = new System.Random(7);
            int n = 0;
            foreach (Transform child in transform)
            {
                if (child == m_Dust?.transform)
                    continue;
                m_Stalks[n++] = new Stalk { Root = child, Rest = child.rotation, At = child.position, Stagger = (float)random.NextDouble() };
            }
            System.Array.Resize(ref m_Stalks, n);
        }

        /// <summary>A wave of wind starting at `from` and running out through the corn.</summary>
        public void Wave(Vector3 from)
        {
            m_WaveCount++;
            m_Waves.Add((from, m_Time));
            AudioDirector.PlayAt("SFX-63", from, 0.75f);
        }

        void Update()
        {
            if (m_Player == null)
            {
                var player = FindFirstObjectByType<PlayerController>();
                if (player == null)
                    return;
                m_Player = player.transform;
            }
            var view = Camera.main;
            Step(Time.deltaTime, m_Player.position, view != null ? view.transform.position : m_Player.position);
            if (m_NearestStalk < k_AmongCorn && Vector3.Distance(m_Player.position, m_LastRustle) > k_RustleEvery)
            {
                m_LastRustle = m_Player.position;
                AudioDirector.PlayAt("SFX-62", m_Player.position, 0.4f);
            }
        }

        /// <summary>Moves the field on by `dt` seconds with Dorothy at `her` and the player's view at `eye`.</summary>
        public void Step(float dt, Vector3 her, Vector3 eye)
        {
            if (m_Stalks == null)
                Gather();
            m_Time += dt;
            m_Waves.RemoveAll(w => m_Time - w.at > k_WaveLife);
            m_NearestStalk = float.MaxValue;
            for (int i = 0; i < m_Stalks.Length; i++)
            {
                ref var stalk = ref m_Stalks[i];
                var want = Vector3.zero;

                // Away from her: more the nearer she is.
                var fromHer = stalk.At - her;
                fromHer.y = 0f;
                float distance = fromHer.magnitude;
                m_NearestStalk = Mathf.Min(m_NearestStalk, distance);
                if (distance < k_Near && distance > 0.01f)
                {
                    float near = 1f - distance / k_Near;
                    want += fromHer / distance * (k_Part * near * Mathf.Sqrt(near));
                }
                // Out of the line from the view to her, to whichever side the stalk stands.
                var line = new Vector3(her.x - eye.x, 0f, her.z - eye.z);
                float lineLength = line.magnitude;
                if (lineLength > 0.01f)
                {
                    line /= lineLength;
                    var fromEye = new Vector3(stalk.At.x - eye.x, 0f, stalk.At.z - eye.z);
                    float along = Mathf.Clamp(Vector3.Dot(fromEye, line), 0f, lineLength);
                    var sideways = fromEye - line * along;
                    float off = sideways.magnitude;
                    if (off < k_ViewWidth)
                    {
                        var side = off > 0.05f ? sideways / off : new Vector3(-line.z, 0f, line.x) * (stalk.Stagger < 0.5f ? -1f : 1f);
                        float near = 1f - off / k_ViewWidth;
                        want += side * (k_ViewLean * Mathf.Sqrt(near));
                    }
                }
                // Out from each wave's start, as its front goes by.
                foreach (var (from, at) in m_Waves)
                {
                    var away = stalk.At - from;
                    away.y = 0f;
                    float out_ = away.magnitude;
                    float front = (m_Time - at) * k_WaveSpeed;
                    float off = (out_ - front) / k_WaveWidth;
                    if (off > 2.5f || off < -4.5f || out_ < 0.01f)
                        continue;
                    float behind = off + 1.8f;
                    float gust = Mathf.Exp(-off * off) - k_WaveRecoil * Mathf.Exp(-behind * behind);
                    want += away / out_ * (k_WaveLean * gust * Mathf.Exp(-(m_Time - at) / k_WaveFade));
                    if (off > -0.2f && off < 0.2f && stalk.DustedWave != m_WaveCount && stalk.Stagger < 0.16f)
                    {
                        stalk.DustedWave = m_WaveCount;
                        if (m_Dust != null)
                        {
                            m_Dust.transform.position = stalk.At + Vector3.up * 1.7f;
                            m_Dust.Emit(8);
                        }
                    }
                }
                if (want.sqrMagnitude < 1e-4f && stalk.Lean.sqrMagnitude < 1e-4f)
                    continue;
                // Each a moment behind its neighbour, so it reads as something moving through.
                float halfLife = k_HalfLife * (0.7f + 0.8f * stalk.Stagger);
                stalk.Lean = Vector3.Lerp(want, stalk.Lean, Mathf.Pow(0.5f, dt / halfLife));
                float degrees = stalk.Lean.magnitude;
                stalk.Root.rotation = degrees < 0.02f
                    ? stalk.Rest
                    : Quaternion.AngleAxis(degrees, Vector3.Cross(Vector3.up, stalk.Lean / degrees)) * stalk.Rest;
            }
        }
    }
}
