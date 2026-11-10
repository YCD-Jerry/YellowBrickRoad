using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// The prologue's cyclone, seen (the user, 2026-11-10: 「等风来的时候你真的搞一个龙卷风出来」). Built the way games build them (layered
    /// meshes and particles, not a raymarched volume, which is too heavy for the web): one cone of rings drawn in three layers by YBR/Twister
    /// (a dense core, the wall, a wide haze), each turning at its own speed, a skirt of dust where it meets the ground and specks of debris
    /// going round it. It comes down out of the storm's clouds as a funnel (<see cref="Reach"/>), touches down and walks across the prairie;
    /// in the great shot it stands round the house. Everything it shows is a function of its own clock and the numbers here, so edit-mode
    /// shots can pose it at fixed times (<see cref="Pose"/>). Seen only: no colliders. The mesh is made at run time.
    /// </summary>
    public class Twister : MonoBehaviour
    {
        [SerializeField] Material m_Material;
        [Tooltip("Dust thrown up where it meets the ground: rises and goes round, wider than the column.")]
        [SerializeField] ParticleSystem m_Skirt;
        [Tooltip("Specks of debris going round the column.")]
        [SerializeField] ParticleSystem m_Debris;

        [Header("Shape")]
        [SerializeField] float m_Height = 48f;
        [SerializeField] float m_GroundRadius = 5f;
        [SerializeField] float m_CloudRadius = 36f;
        [SerializeField] float m_Flare = 2.6f;
        [SerializeField] Vector2 m_Lean = new(6f, 3f);
        [SerializeField] float m_Sway = 2.5f;

        /// <summary>How far it reaches down from the cloud: 0 only the cloud's flare, 1 on the ground.</summary>
        public float Reach { get; set; } = 1f;
        /// <summary>Its opacity as a whole, for coming and going.</summary>
        public float Opacity { get; set; } = 1f;
        /// <summary>Its own clock, seconds.</summary>
        public float Clock { get; set; }
        /// <summary>Scales its width at the ground (the great shot opens it round the house).</summary>
        public float Girth { get; set; } = 1f;

        // (radius scale, opacity, spin rad/s at the ground, seed), (twist, lumps, erosion, rise m/s)
        static readonly (Vector4 layer, Vector4 look)[] k_Layers =
        {
            (new Vector4(0.62f, 1f, 1.9f, 0.13f), new Vector4(5.5f, 0.1f, 0.12f, 7f)),    // the core: dense, tight, fast
            (new Vector4(1f, 0.85f, 1.25f, 0.57f), new Vector4(4.2f, 0.16f, 0.25f, 5f)),    // the wall
            (new Vector4(1.45f, 0.4f, 0.7f, 0.91f), new Vector4(3f, 0.22f, 0.4f, 3f)),      // the haze round it: wide, slow
        };

        const int k_Round = 48, k_Up = 40;
        const float k_NearVeil = 0.4f;
        const float k_SkirtRate = 70f, k_DebrisRate = 26f;

        static readonly int k_TwTime = Shader.PropertyToID("_TwTime");
        static readonly int k_Cull = Shader.PropertyToID("_Cull");
        static readonly int k_TwPinch = Shader.PropertyToID("_TwPinch");
        static readonly int k_TwShape = Shader.PropertyToID("_TwShape");
        static readonly int k_TwLayer = Shader.PropertyToID("_TwLayer");
        static readonly int k_TwMove = Shader.PropertyToID("_TwMove");
        static readonly int k_TwLook = Shader.PropertyToID("_TwLook");

        Renderer[] m_Layers;
        MaterialPropertyBlock m_Block;

        void Awake() => Build();

        /// <summary>Narrows to a point at its foot even on the ground: the great shot puts it over the house, not round it, so the house is seen.</summary>
        public bool Pinch { get; set; }

        /// <summary>Its clock is set from outside (the great shot) instead of running on its own.</summary>
        public bool Driven { get; set; }

        void Update()
        {
            if (!Driven)
                Clock += Time.deltaTime;
            Pose();
        }

        /// <summary>The mesh and its layers' renderers, once (Awake, or an edit-mode check before it poses).</summary>
        public void Build()
        {
            if (m_Layers != null)
                return;
            var mesh = new Mesh { name = "Twister" };
            var vertices = new Vector3[(k_Round + 1) * (k_Up + 1)];
            var uv = new Vector2[vertices.Length];
            for (int j = 0, i = 0; j <= k_Up; j++)
                for (int k = 0; k <= k_Round; k++, i++)
                {
                    float a = k * Mathf.PI * 2f / k_Round;
                    vertices[i] = new Vector3(Mathf.Cos(a), j / (float)k_Up, Mathf.Sin(a));
                    uv[i] = new Vector2(k / (float)k_Round, j / (float)k_Up);
                }
            var triangles = new int[k_Round * k_Up * 6];
            for (int j = 0, n = 0; j < k_Up; j++)
                for (int k = 0; k < k_Round; k++)
                {
                    int a = j * (k_Round + 1) + k, b = a + k_Round + 1;
                    triangles[n++] = a; triangles[n++] = b; triangles[n++] = a + 1;
                    triangles[n++] = a + 1; triangles[n++] = b; triangles[n++] = b + 1;
                }
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            // The shader moves every vertex: bounds for the whole column, lean, sway and the widest layer included.
            float wide = m_CloudRadius * 1.6f + m_Lean.magnitude + m_Sway + 10f;
            mesh.bounds = new Bounds(new Vector3(0f, m_Height * 0.5f, 0f), new Vector3(wide * 2f, m_Height + 10f, wide * 2f));

            // Each layer twice: its far side (front faces culled) and its near side. Far sides first, the haze's furthest out; then the near
            // sides from the core out to the haze. Drawn both at once, which side covered which changed ring by ring: level bands up the column.
            var far = new Material(m_Material) { name = "Twister far side" };
            far.SetFloat(k_Cull, (float)UnityEngine.Rendering.CullMode.Front);
            var near = new Material(m_Material) { name = "Twister near side" };
            near.SetFloat(k_Cull, (float)UnityEngine.Rendering.CullMode.Back);
            m_Layers = new Renderer[k_Layers.Length * 2];
            for (int i = 0; i < k_Layers.Length; i++)
                for (int side = 0; side < 2; side++)
                {
                    var go = new GameObject($"TwisterLayer{i}{(side == 0 ? "Far" : "Near")}") { hideFlags = HideFlags.DontSave };
                    go.transform.SetParent(transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = side == 0 ? far : near;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    renderer.sortingOrder = side == 0 ? k_Layers.Length - 1 - i : k_Layers.Length + i;
                    m_Layers[i * 2 + side] = renderer;
                }
            m_Block = new MaterialPropertyBlock();
        }

        /// <summary>Puts the numbers on its layers and its dust: call after changing Clock, Reach, Opacity or Girth.</summary>
        public void Pose()
        {
            Build();
            var shape = new Vector4(m_Height, m_GroundRadius * Girth, m_CloudRadius, m_Flare);
            var move = new Vector4(m_Lean.x, m_Lean.y, m_Sway, Reach);
            for (int i = 0; i < m_Layers.Length; i++)
            {
                var (layer, look) = k_Layers[i / 2];
                layer.y *= Opacity;
                // Round the house (the great shot) the wall between the camera and the house is a thin veil, the far wall behind it full:
                // the house is what the shot is about, and it stays inside a turning wall.
                if (Driven && i % 2 == 1)
                    layer.y *= k_NearVeil;
                m_Block.SetFloat(k_TwTime, Clock);
                m_Block.SetFloat(k_TwPinch, Pinch ? 1f : 0f);
                m_Block.SetVector(k_TwShape, shape);
                m_Block.SetVector(k_TwLayer, layer);
                m_Block.SetVector(k_TwMove, move);
                m_Block.SetVector(k_TwLook, look);
                m_Layers[i].SetPropertyBlock(m_Block);
            }

            // Round the house (the great shot, its clock driven) the haze would fill the whole screen for little: the core and the wall do it.
            m_Layers[4].enabled = m_Layers[5].enabled = !Driven;

            float grounded = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.9f, 1f, Reach)) * Opacity;
            SetRate(m_Skirt, k_SkirtRate * grounded, m_GroundRadius * Girth * 1.4f);
            SetRate(m_Debris, k_DebrisRate * grounded, m_GroundRadius * Girth * 1.1f);
        }

        static void SetRate(ParticleSystem particles, float rate, float radius)
        {
            if (particles == null)
                return;
            var emission = particles.emission;
            emission.rateOverTime = rate;
            var shape = particles.shape;
            shape.radius = radius;
            if (rate > 0f && !particles.isPlaying)
                particles.Play();
        }

        /// <summary>Gone at once, dust and all (a cut).</summary>
        public void Hide()
        {
            if (m_Skirt != null)
                m_Skirt.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (m_Debris != null)
                m_Debris.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            gameObject.SetActive(false);
        }
    }
}
