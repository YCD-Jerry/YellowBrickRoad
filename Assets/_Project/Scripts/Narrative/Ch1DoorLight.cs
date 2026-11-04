using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using YBR.UI;

namespace YBR.Narrative
{
    /// <summary>
    /// The door of Chapter 1, in light (the user, 2026-11-02; docs/reviews/ch1-door-light-20261102/BRIEF.md). Before it opens
    /// the room is dim, with thin light at the door's edges and dust in the air. As it opens the light pours in and the picture
    /// overexposes, the more the wider the door, then falls back and shows Oz. Every frame is a pure function of the time since
    /// the door began to turn (ApplyAt), so the edit-mode samples run the very same numbers. After k_End everything is back at
    /// its normal value wherever she is, and leaving the scene puts the sky's light back too. The door opens on a washed-out, overexposed
    /// Oz in the doorway, with the room still to be seen (k_Waiting); the climb to full white waits for her own feet (Play; N-72).
    /// </summary>
    public class Ch1DoorLight : MonoBehaviour
    {
        [SerializeField] Light m_RoomLight;
        [SerializeField] Light m_Flood;
        [Tooltip("The door's thin edges of light: seen from the room only.")]
        [SerializeField] Renderer[] m_Edges = System.Array.Empty<Renderer>();
        [SerializeField] Renderer m_FloorGlow;
        [SerializeField] ParticleSystem m_Dust;
        [Tooltip("Everything that exists for this moment only; off once it is over.")]
        [SerializeField] GameObject m_Effects;

        /// <summary>Seconds of the door's swing (Ch1Director) and of the climb, the fall and the whole.</summary>
        public const float k_DoorSeconds = 0.9f;
        public const float k_Rise = 0.8f;
        /// <summary>How long the picture stays white (audit, 2026-11-03): Dorothy steps out of the room inside this (Ch1Director).</summary>
        public const float k_Hold = 0.25f;
        public const float k_Fall = 3f;
        public const float k_End = k_Rise + k_Hold + k_Fall;
        /// <summary>How far up the climb the light waits while she is still in the room: Oz in the doorway is pale and burnt out, the room still readable.</summary>
        public const float k_Waiting = 0.3f;

        const float k_PeakStops = 7.5f;         // over the normal exposure, at the top: the whole picture goes white
        const float k_DimStops = -0.35f;        // the dim room
        const float k_DimLamp = 0.05f;
        const float k_DimAmbient = 0.12f;
        const float k_FloodCandela = 60f;
        const float k_BloomAtPeak = 7f;         // on top of the normal bloom: the doorway's light spreads over the picture
        const float k_ScatterAtPeak = 0.9f;
        const float k_FloorGlow = 0.22f;
        /// <summary>Oz, once the door has opened: a little richer than the room (the user, 2026-11-02).</summary>
        public const float k_OzSaturation = 14f;

        Volume m_Volume;
        ColorAdjustments m_Adjustments;
        Bloom m_Bloom;
        float m_BaseExposure, m_BaseBloom, m_BaseScatter, m_BaseLamp, m_BaseReflections;
        SphericalHarmonicsL2 m_BaseAmbient;
        bool m_Applied, m_Outside;
        MaterialPropertyBlock m_Block;
        static readonly int k_BaseColor = Shader.PropertyToID("_BaseColor");

        /// <summary>How far the door has turned at time t, as RotateLocal turns it.</summary>
        public static float DoorOpen(float t) => Mathf.SmoothStep(0f, 1f, t / k_DoorSeconds);

        /// <summary>0 to 1: up with an ease-out, scaled by the door, then down with an ease-out whose start is soft.</summary>
        public static float Over(float t)
        {
            if (t <= 0f)
                return 0f;
            if (t < k_Rise)
                return EaseOut(t / k_Rise) * Mathf.Lerp(0.25f, 1f, DoorOpen(t));
            return Over(k_Rise - 1e-4f) * Mathf.Pow(1f - SoftStart((t - k_Rise - k_Hold) / k_Fall), 3f);
        }

        /// <summary>0 dim to 1 normal: the room stays dark through the climb, so her silhouette holds, then comes back with the fall.</summary>
        public static float Room(float t)
        {
            if (t < k_Rise + k_Hold)
                return 0f;
            float left = 1f - SoftStart((t - k_Rise - k_Hold) / k_Fall);
            return 1f - left * left;
        }

        static float EaseOut(float u)
        {
            u = 1f - Mathf.Clamp01(u);
            return 1f - u * u * u;
        }

        /// <summary>Starts flat so the peak has no corner, ends at 1.</summary>
        static float SoftStart(float u)
        {
            const float soft = 0.12f;
            u = Mathf.Clamp01(u);
            return u * u / (u + soft) * (1f + soft);
        }

        /// <summary>Takes the normal values, from the scene's volume.</summary>
        public void Bind(Volume volume)
        {
            if (m_Applied)
                Restore();
            m_Volume = volume;
            m_Volume.profile.TryGet(out m_Adjustments);
            m_Volume.profile.TryGet(out m_Bloom);
            m_BaseExposure = m_Adjustments != null ? m_Adjustments.postExposure.value : 0f;
            m_BaseBloom = m_Bloom != null ? m_Bloom.intensity.value : 0f;
            m_BaseScatter = m_Bloom != null ? m_Bloom.scatter.value : 0f;
            m_BaseLamp = m_RoomLight != null ? m_RoomLight.intensity : 0f;
            m_BaseAmbient = RenderSettings.ambientProbe;
            m_BaseReflections = RenderSettings.reflectionIntensity;
        }

        /// <summary>The picture at t seconds after the door began to turn; below 0, the dim room before it.</summary>
        public void ApplyAt(float t) => Apply(Over(t), Room(t), t <= 0f ? 1f : 1f - Mathf.Clamp01(DoorOpen(t) * 5f));

        void Apply(float over, float room, float edge)
        {
            m_Applied = true;
            if (m_Adjustments != null)
            {
                m_Adjustments.postExposure.value = m_BaseExposure + (1f - room) * k_DimStops + over * k_PeakStops;
                m_Adjustments.saturation.value = k_OzSaturation * room;
            }
            if (m_Bloom != null)
            {
                m_Bloom.intensity.value = m_BaseBloom + over * k_BloomAtPeak;
                m_Bloom.scatter.value = Mathf.Lerp(m_BaseScatter, k_ScatterAtPeak, over);
            }
            if (m_RoomLight != null)
                m_RoomLight.intensity = m_BaseLamp * Mathf.Lerp(k_DimLamp, 1f, room);
            RenderSettings.ambientProbe = m_BaseAmbient * Mathf.Lerp(k_DimAmbient, 1f, room);
            RenderSettings.reflectionIntensity = m_BaseReflections * Mathf.Lerp(k_DimAmbient, 1f, room);
            if (m_Flood != null)
                m_Flood.intensity = m_Outside ? 0f : k_FloodCandela * over;
            Tint(m_Edges, edge);
            Tint(m_FloorGlow, edge * k_FloorGlow);
            if (m_Dust != null)
                Tint(m_Dust.GetComponent<Renderer>(), 1f - room);
        }

        void Tint(Renderer[] renderers, float alpha)
        {
            foreach (var r in renderers)
                Tint(r, alpha);
        }

        void Tint(Renderer renderer, float alpha)
        {
            if (renderer == null)
                return;
            m_Block ??= new MaterialPropertyBlock();
            renderer.GetPropertyBlock(m_Block);
            m_Block.SetColor(k_BaseColor, new Color(1f, 0.93f, 0.78f, alpha));
            renderer.SetPropertyBlock(m_Block);
        }

        /// <summary>The dim room, from the start of the chapter to the door. Under a skip the room just stays normal.</summary>
        public void Dim(Volume volume)
        {
            Bind(volume);
            if (Skipping)
            {
                Finish();
                return;
            }
            if (m_Effects != null)
                m_Effects.SetActive(true);
            if (m_Dust != null)
                m_Dust.Play();
            ApplyAt(-1f);
        }

        /// <summary>
        /// The door has begun to turn: up to k_Waiting, held there until <paramref name="stepping"/> (she is in the doorway),
        /// then on to full white and down over Oz. All of it at once under a skip.
        /// </summary>
        public IEnumerator Play(System.Func<bool> stepping)
        {
            float doorway = 0f;
            for (; doorway < k_Rise && !Skipping; doorway += Time.deltaTime)
            {
                Apply(Over(doorway) * k_Waiting, 0f, 1f - Mathf.Clamp01(DoorOpen(doorway) * 5f));
                yield return null;
            }
            float waiting = Over(k_Rise - 1e-4f) * k_Waiting;
            while (!stepping() && !Skipping)
            {
                Apply(waiting, 0f, 0f);
                yield return null;
            }
            for (float t = 0f; t < k_Rise && !Skipping; t += Time.deltaTime)
            {
                Apply(Mathf.Lerp(waiting, Over(k_Rise - 1e-4f), EaseOut(t / k_Rise)), 0f, 0f);
                yield return null;
            }
            m_Outside = true;       // the room's flood no longer falls on her
            for (float t = k_Rise; t < k_End && !Skipping; t += Time.deltaTime)
            {
                ApplyAt(t);
                yield return null;
            }
            Finish();
        }

        static bool Skipping => Hud.SceneSkipping || Hud.SkipMode;

        /// <summary>The end state: every value normal, the effects off.</summary>
        public void Finish()
        {
            Restore();
            if (m_Effects != null)
                m_Effects.SetActive(false);
        }

        void Restore()
        {
            if (!m_Applied && m_Volume != null)
                return;
            m_Applied = false;
            if (m_Volume == null)
                return;
            if (m_Adjustments != null)
            {
                m_Adjustments.postExposure.value = m_BaseExposure;
                m_Adjustments.saturation.value = k_OzSaturation;
            }
            if (m_Bloom != null)
            {
                m_Bloom.intensity.value = m_BaseBloom;
                m_Bloom.scatter.value = m_BaseScatter;
            }
            if (m_RoomLight != null)
                m_RoomLight.intensity = m_BaseLamp;
            RenderSettings.ambientProbe = m_BaseAmbient;
            RenderSettings.reflectionIntensity = m_BaseReflections;
            if (m_Flood != null)
                m_Flood.intensity = 0f;
        }

        void OnDisable()
        {
            if (m_Applied)
                Restore();
        }
    }
}
