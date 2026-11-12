using UnityEngine;
using YBR.Gameplay;

namespace YBR.Narrative
{
    /// <summary>
    /// Chapter 1's magic moment on the road (the user, 2026-11-02: "they could open as we come up, or turn their faces to
    /// Dorothy, so we realise Oz is a land of magic and wonder"). Each sunflower rests as a drooping bud. As she comes near
    /// it lifts its head, opens slowly and looks at her, and keeps looking while she passes; when she has gone it closes
    /// slowly again. The nearer ones go first, so it runs along the road ahead of her like a wave. Step advances by a fixed
    /// amount of time, so edit-mode samples run the same numbers.
    /// </summary>
    public class SunflowerField : MonoBehaviour
    {
        const float k_Near = 8.5f, k_Far = 12f;
        const float k_RoadsideOffset = 4.6f;   // the outer edge of the rows just behind the fences
        const float k_OpenSeconds = 2.6f, k_CloseSeconds = 5.5f;
        const float k_TurnHalfLife = 0.35f;
        const float k_MaxTurn = 80f;            // from the way the plant stands, so the neck never twists round
        const float k_RestNod = 22f;
        const float k_RestOpen = 0.12f;         // a little yellow shows on the buds, also from afar
        const float k_EyeHeight = 1.25f;
        const float k_PollenAt = 0.6f;
        const float k_WindSway = 1.3f;          // degrees
        const float k_WindGust = 2.6f;

        class Flower
        {
            public Transform Root, Head;
            public SkinnedMeshRenderer Skin;
            public Quaternion Shape;            // from "looks along +z" to the head's rotation, as modelled
            public Quaternion Rest;             // the plant's own rotation, out of the wind
            public Vector3 Centre;
            public float NearSquared, FarSquared;
            public float Open, Delay, Waited, Shown = -1f;
            public Vector3 Look;
            public bool Pollen;
        }

        [SerializeField] ParticleSystem m_Pollen;

        Flower[] m_Flowers;
        Transform m_Player;

        void Awake() => Gather();

        void Gather()
        {
            var heads = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            m_Flowers = new Flower[heads.Length];
            var road = FindYellowRoad();
            var still = new MaterialPropertyBlock();
            for (int i = 0; i < heads.Length; i++)
            {
                var head = heads[i].transform;
                var root = head.parent;
                float extraReach = 0f;
                if (road != null)
                {
                    road.Locate(root.position, out float across);
                    // Give flowers farther from the bricks the same window along the road as the fence-side row.
                    extraReach = Mathf.Max(0f, across * across - k_RoadsideOffset * k_RoadsideOffset);
                }
                var f = new Flower
                {
                    Root = root,
                    Head = head,
                    Skin = heads[i],
                    Shape = Quaternion.Inverse(Quaternion.LookRotation(root.forward)) * head.rotation,
                    Rest = root.localRotation,
                    Centre = heads[i].bounds.center,
                    NearSquared = k_Near * k_Near + extraReach,
                    FarSquared = k_Far * k_Far + extraReach,
                    Delay = Mathf.Repeat(i * 0.618f, 1f) * 0.45f,
                };
                f.Look = RestLook(f);
                m_Flowers[i] = f;
                // Out of the shader's wind (Chapter 2's whole plants, on the same material, have it): Lean moves these.
                foreach (var part in root.GetComponentsInChildren<Renderer>(true))
                {
                    still.Clear();
                    part.GetPropertyBlock(still);
                    still.SetFloat("_YBR_WindStill", 1f);
                    part.SetPropertyBlock(still);
                }
                Pose(f);
            }
        }

        RoadPath FindYellowRoad()
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var road in root.GetComponentsInChildren<RoadPath>())
                    if (road.name == "YellowBrickRoad" && road.Points != null && road.Points.Length >= 2)
                        return road;
            return null;
        }

        static Vector3 RestLook(Flower f) => Quaternion.AngleAxis(k_RestNod, f.Root.right) * f.Root.forward;

        void Update()
        {
            if (m_Player == null)
            {
                var player = FindFirstObjectByType<PlayerController>();
                if (player == null)
                    return;
                m_Player = player.transform;
            }
            Step(m_Player.position, Time.deltaTime);
            Lean(Time.time);
        }

        /// <summary>
        /// The meadow's wind (OzGrass's direction and gusts) on the whole plant: its head is an object of its own, so
        /// YBR/OzFoliage's bend, worked out per object, would part it from the stem. The head's own look (Pose) is untouched.
        /// </summary>
        void Lean(float time)
        {
            if (m_Flowers == null)
                return;
            var wind = new Vector3(0.871f, 0f, 0.491f);
            float t = time * 1.3f;
            foreach (var f in m_Flowers)
            {
                var p = f.Root.position;
                float gust = Mathf.PerlinNoise(p.x / 14f - wind.x * t * 0.32f, p.z / 14f - wind.z * t * 0.32f);
                float sway = Mathf.Sin(t * 0.9f + f.Delay * 20f + p.x * 0.12f) * 0.5f + 0.5f;
                float degrees = k_WindSway * (0.25f + 0.75f * sway) + k_WindGust * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.85f, gust));
                var axis = Vector3.Cross(Vector3.up, wind);
                if (f.Root.parent != null)
                    axis = f.Root.parent.InverseTransformDirection(axis);
                f.Root.localRotation = Quaternion.AngleAxis(degrees, axis) * f.Rest;
            }
        }

        /// <summary>Advances every flower by dt with Dorothy standing at `dorothy`.</summary>
        public void Step(Vector3 dorothy, float dt)
        {
            if (m_Flowers == null)
                Gather();
            var eye = dorothy + Vector3.up * k_EyeHeight;
            foreach (var f in m_Flowers)
            {
                var flat = f.Centre - dorothy;
                flat.y = 0f;
                float away = flat.sqrMagnitude;
                bool wanted = away < f.NearSquared || (f.Open > 0f && away < f.FarSquared);
                if (!wanted && f.Open <= 0f)
                    continue;
                if (wanted)
                {
                    f.Waited += dt;
                    if (f.Waited >= f.Delay)
                        f.Open = Mathf.Min(1f, f.Open + dt / k_OpenSeconds);
                }
                else
                {
                    f.Waited = 0f;
                    f.Open = Mathf.Max(0f, f.Open - dt / k_CloseSeconds);
                }
                // Clamped to what its neck can do, and swung there softly.
                var want = wanted ? Vector3.RotateTowards(f.Root.forward, (eye - f.Centre).normalized, k_MaxTurn * Mathf.Deg2Rad, 0f) : RestLook(f);
                f.Look = Vector3.Slerp(f.Look, want, 1f - Mathf.Pow(0.5f, dt / k_TurnHalfLife)).normalized;
                Pose(f);
                float shown = Eased(f.Open);
                if (!f.Pollen && shown > k_PollenAt && wanted)
                {
                    f.Pollen = true;
                    if (m_Pollen != null)
                    {
                        var burst = new ParticleSystem.EmitParams { position = f.Centre, applyShapeToPosition = true };
                        m_Pollen.Emit(burst, 9);
                    }
                }
                else if (shown < 0.2f)
                    f.Pollen = false;
            }
        }

        static float Eased(float u) => u * u * u * (u * (6f * u - 15f) + 10f);

        void Pose(Flower f)
        {
            float shown = Eased(f.Open);
            // The head rises from its nod as it opens; its own tilt (the way the plant was modelled) stays.
            var rest = RestLook(f);
            var look = Vector3.Slerp(rest, f.Look, Mathf.Clamp01(shown * 1.4f));
            f.Head.rotation = Quaternion.LookRotation(look) * f.Shape;
            float closed = 100f * (1f - Mathf.Lerp(k_RestOpen, 1f, shown));
            if (!Mathf.Approximately(closed, f.Shown))
            {
                f.Shown = closed;
                f.Skin.SetBlendShapeWeight(0, closed);
            }
        }
    }
}
