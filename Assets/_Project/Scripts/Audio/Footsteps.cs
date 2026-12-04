using System.Collections.Generic;
using UnityEngine;
using YBR.Core;
using YBR.Gameplay;

namespace YBR.Audio
{
    /// <summary>
    /// Steps for anything that walks: every stride of travel plays a step whose sound follows the ground
    /// underneath: wooden floorboards (SFX-02), brick road and stone streets (SFX-31), dirt (SFX-84) or grass (SFX-01).
    /// A run has its own sets (SFX-81..85, 87) and its own cadence: the stride grows with speed, as a walker's and a
    /// runner's do (N-153, 2026-11-05: the old fixed 0.62 m stride fired nearly seven steps a second at a run).
    /// Toto (SFX-06) is told by his sound code: a small dog's quick, light taps on every ground.
    /// </summary>
    public class Footsteps : MonoBehaviour
    {
        [SerializeField] string m_GroundSound = "SFX-01";
        [SerializeField] string m_WoodSound = "SFX-02";
        [SerializeField] string m_BrickSound;            // empty: no brick roads in this scene
        [SerializeField] float m_Stride = 0.62f;         // scales a person's whole range of step lengths (0.62 is the standard)
        [SerializeField] float m_Volume = 0.5f;
        [SerializeField] float m_MinSpeed = 0.4f;

        // The run set of each walk set; a run falls back to the walk set when its clips are not in the scene yet.
        static readonly Dictionary<string, string> k_Run = new()
        {
            { "SFX-01", "SFX-81" }, { "SFX-02", "SFX-82" }, { "SFX-31", "SFX-83" }, { "SFX-84", "SFX-85" }, { "SFX-06", "SFX-87" },
            // The companions (docs/audio/sfx_gaps_20261106.md, P0 #2): the Scarecrow's straw, the Tin Woodman's joints, the Lion's pads.
            { "SFX-120", "SFX-165" }, { "SFX-121", "SFX-166" }, { "SFX-122", "SFX-167" },
        };

        Vector3 m_Last;
        float m_Travel;
        float m_Speed;
        float m_NextStride = 0.7f;
        RoadPath[] m_Roads;

        bool IsDog => m_GroundSound == "SFX-06";

        public void Configure(string ground, string wood, float stride, float volume, string brick = null)
        {
            m_GroundSound = ground;
            m_WoodSound = wood;
            m_BrickSound = brick;
            m_Stride = stride;
            m_Volume = volume;
        }

        void OnEnable()
        {
            m_Last = transform.position;
            m_Travel = 0f;
            m_Speed = 0f;
            m_Roads = string.IsNullOrEmpty(m_BrickSound) ? System.Array.Empty<RoadPath>() : FindObjectsByType<RoadPath>(FindObjectsSortMode.None);
        }

        void Update()
        {
            var delta = transform.position - m_Last;
            m_Last = transform.position;
            // The balloon moves Dorothy in world space while she stands still in the basket.
            if (ChapterFlow.Riding || (TryGetComponent<CompanionAnimator>(out var companion) && companion.Riding))
                return;
            delta.y = 0f;
            float distance = delta.magnitude;
            // Teleports and script moves (cutscenes, the trap door) are not steps.
            if (distance > 1f || Time.deltaTime <= 0f || distance / Time.deltaTime < m_MinSpeed)
                return;
            m_Speed = Mathf.Lerp(m_Speed, distance / Time.deltaTime, 1f - Mathf.Exp(-12f * Time.deltaTime));
            m_Travel += distance;
            if (m_Travel < m_NextStride)
                return;
            m_Travel = 0f;

            bool dog = IsDog;
            float walkSpeed = dog ? 2.6f : 1.4f, runSpeed = dog ? 6f : 4.2f;
            float t = Mathf.InverseLerp(walkSpeed, runSpeed, m_Speed);
            bool run = m_Speed > (dog ? 4.2f : 2.8f);
            // Step length: a walker's about 0.72 m (a small dog's paw 0.6 m), a runner's twice that, a little different every time.
            float stride = dog ? Mathf.Lerp(0.6f, 1.15f, t) : Mathf.Lerp(0.72f, 1.45f, t) * (m_Stride / 0.62f);
            m_NextStride = stride * Random.Range(0.94f, 1.06f);

            string key = SurfaceSound();
            if (run && k_Run.TryGetValue(key, out var runKey) && AudioDirector.Has(runKey))
                key = runKey;
            float volume = m_Volume * (run ? 1.3f : 0.85f);
            AudioDirector.PlayAt(key, transform.position, volume);
        }

        // Toto and the three companions have one sound on every ground.
        bool SingleSurface => IsDog || m_GroundSound == "SFX-120" || m_GroundSound == "SFX-121" || m_GroundSound == "SFX-122";

        string SurfaceSound()
        {
            if (SingleSurface)
                return m_GroundSound;
            if (OnWood())
                return m_WoodSound;
            if (OnBricks())
                return m_BrickSound;
            int chapter = AudioDirector.CurrentChapter();
            // Cities of marble ring like stone; the prologue's plain, the forests' floors and the Wicked Witch's waste are dirt.
            if (chapter == 6 && !string.IsNullOrEmpty(m_BrickSound))
                return m_BrickSound;
            if ((chapter == 0 || chapter == 3 || chapter == 4 || chapter == 7) && AudioDirector.Has("SFX-84"))
                return "SFX-84";
            return m_GroundSound;
        }

        // The roads have no colliders of their own (the ground mesh carries walking), so ask each road how far
        // across we are from its centre line.
        bool OnBricks()
        {
            foreach (var road in m_Roads)
            {
                if (road == null)
                    continue;
                road.Locate(transform.position, out float across);
                if (across <= road.HalfWidth)
                    return true;
            }
            return false;
        }

        bool OnWood()
        {
            if (!Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var hit, 0.8f, ~0, QueryTriggerInteraction.Ignore))
                return false;
            var name = hit.collider.name;
            return name.StartsWith("Floor") || name.StartsWith("Doorstep") || name.StartsWith("Plug");
        }
    }
}
