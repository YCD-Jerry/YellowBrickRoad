using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// A crow in the air (N-80, the user: "they need to open their wings and beat them, like a real bird"). SM_Crow is a
    /// Tripo model with no bones, perched, wings folded, so its flight is made as the stork's is (StorkFlight): one blend
    /// shape on the body (Fly: level, head up, legs tucked, the folded wings drawn in) and two wings cut from GPT's sheet
    /// (ART-133), meshes bent along their span each frame; closed they are hidden and it is the model as delivered.
    /// A crow is not a stork: small and quick, it springs off its perch beating hard and gathers way, then a run of beats
    /// and a short glide. Every pose is a function of the plan and the time (Sample), so a flight can be looked at at
    /// fixed times with nothing playing. Not solid, ignored layer.
    /// </summary>
    public class CrowFlight : MonoBehaviour
    {
        [SerializeField] SkinnedMeshRenderer m_Body;
        [SerializeField] MeshRenderer m_WingLeft;
        [SerializeField] MeshRenderer m_WingRight;
        [Tooltip("Where a wing's root sits on its back in the Fly shape (the right wing; the left mirrors it).")]
        [SerializeField] Vector3 m_Shoulder = new(0.045f, 0.15f, 0.03f);
        [SerializeField] float m_WingSpan = 0.36f;
        [SerializeField] float m_WingChord = 0.18f;

        const int k_Span = 16, k_Chord = 5;

        /// <summary>How far along the card's chord, from the leading edge, the shoulder is (crow_wing.py).</summary>
        const float k_ShoulderOnChord = 0.404f;

        /// <summary>Slow for a crow, so the player can see it really fly away (N-4), m/s once it has gathered way.</summary>
        const float k_Speed = 6.5f;
        /// <summary>It gathers way over about this long, s.</summary>
        const float k_Gather = 1.3f;
        /// <summary>How fast it leaves the perch: it springs off, it doesn't hang there, m/s.</summary>
        const float k_Spring = 2.2f;
        /// <summary>The crouch before the spring, s.</summary>
        const float k_Crouch = 0.16f;
        /// <summary>Beats a second once under way, and how many more at the very start.</summary>
        const float k_Beats = 3.4f, k_ExtraBeats = 1.6f;
        /// <summary>A run of beats and then a glide: the length of the whole cycle and when in it the glide starts, s.</summary>
        const float k_Cycle = 3.3f, k_GlideFrom = 2.3f;
        /// <summary>No gliding before this: leaving the perch is all work, s.</summary>
        const float k_FirstGlide = 2.6f;
        /// <summary>The body rises as the wings push down, this far at full stroke (m on the model, before its scale).</summary>
        const float k_Bob = 0.022f;

        /// <summary>One flight: a curve from its perch to far away.</summary>
        public sealed class Plan
        {
            public Vector3 From, Control1, Control2, To;
            public Quaternion StartTurn;
            public float Seconds, Offset, Scale;
            float m_Whole;

            public float Whole => m_Whole > 0f ? m_Whole : m_Whole = Distance(Seconds);
        }

        /// <summary>Its pose at a moment.</summary>
        public struct Pose
        {
            public Vector3 Position;
            public Quaternion Turn;
            public float Spread, Beat, Amplitude, Dihedral, Fly;
        }

        Mesh m_LeftMesh, m_RightMesh;
        Vector3[] m_Vertices, m_Normals;

        void Awake() => MakeWings();

        void OnDestroy()
        {
            if (m_LeftMesh != null)
                DestroyImmediate(m_LeftMesh);
            if (m_RightMesh != null)
                DestroyImmediate(m_RightMesh);
        }

        /// <summary>The wing meshes, once: a grid over the card.</summary>
        public void MakeWings()
        {
            if (m_LeftMesh != null)
                return;
            m_LeftMesh = Grid("WingLeft", m_WingLeft);
            m_RightMesh = Grid("WingRight", m_WingRight);
            m_Vertices = new Vector3[(k_Span + 1) * (k_Chord + 1)];
            m_Normals = new Vector3[m_Vertices.Length];
        }

        static Mesh Grid(string name, MeshRenderer renderer)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            mesh.MarkDynamic();
            int count = (k_Span + 1) * (k_Chord + 1);
            var uvs = new Vector2[count];
            for (int s = 0; s <= k_Span; s++)
                for (int c = 0; c <= k_Chord; c++)
                    uvs[s * (k_Chord + 1) + c] = new Vector2((float)s / k_Span, 1f - (float)c / k_Chord);
            var triangles = new int[k_Span * k_Chord * 6];
            int t = 0;
            for (int s = 0; s < k_Span; s++)
                for (int c = 0; c < k_Chord; c++)
                {
                    int a = s * (k_Chord + 1) + c, b = a + 1, d = a + k_Chord + 1, e = d + 1;
                    triangles[t++] = a;
                    triangles[t++] = d;
                    triangles[t++] = b;
                    triangles[t++] = b;
                    triangles[t++] = d;
                    triangles[t++] = e;
                }
            mesh.vertices = new Vector3[count];
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2f);
            renderer.GetComponent<MeshFilter>().sharedMesh = mesh;
            return mesh;
        }

        // ---- Plans ----

        /// <summary>
        /// A flight from where it stands to `to`, steeply up off its perch and then climbing away, bowed a little to one
        /// side by `lean` (-1..1), so three crows don't fly one line. `offset` puts its beats out of step with the others'.
        /// </summary>
        public Plan PlanTo(Vector3 to, float lean, float offset)
        {
            var from = transform.position;
            var flat = Vector3.ProjectOnPlane(to - from, Vector3.up);
            var side = Vector3.Cross(Vector3.up, flat.normalized);
            float climb = to.y - from.y;
            return new Plan
            {
                From = from,
                To = to,
                Control1 = from + flat * 0.1f + Vector3.up * (climb * 0.4f + 1.5f) + side * (lean * flat.magnitude * 0.12f),
                Control2 = from + flat * 0.62f + Vector3.up * (climb * 0.82f) - side * (lean * flat.magnitude * 0.06f),
                StartTurn = transform.rotation,
                Seconds = (to - from).magnitude / k_Speed + k_Gather + k_Crouch,
                Offset = offset,
                Scale = transform.lossyScale.y,
            };
        }

        static Vector3 Bezier(Plan p, float u)
        {
            float v = 1f - u;
            return v * v * v * p.From + 3f * v * v * u * p.Control1 + 3f * v * u * u * p.Control2 + u * u * u * p.To;
        }

        /// <summary>Metres flown by time t: off the perch with a spring, the speed then gathering smoothly to its steady rate.</summary>
        static float Distance(float t)
        {
            float flying = Mathf.Max(t - k_Crouch, 0f);
            return k_Speed * flying - (k_Speed - k_Spring) * k_Gather * (1f - Mathf.Exp(-flying / k_Gather));
        }

        static float Along(Plan p, float t) => Mathf.Clamp01(Distance(t) / p.Whole);

        /// <summary>The beat's phase at time t: quicker off the perch, easing to its steady rate; wings high at the start.</summary>
        static float Phase(Plan p, float t)
        {
            const float settle = 0.9f;
            return Mathf.PI * 0.5f + Mathf.PI * 2f * (k_Beats * t + k_ExtraBeats * settle * (1f - Mathf.Exp(-t / settle)));
        }

        /// <summary>1 while it glides, 0 while it beats.</summary>
        static float Glide(Plan p, float t)
        {
            if (t < k_FirstGlide)
                return 0f;
            float cycle = Mathf.Repeat(t - k_FirstGlide + k_GlideFrom + p.Offset, k_Cycle);
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_GlideFrom, k_GlideFrom + 0.25f, cycle))
                * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_Cycle - 0.2f, k_Cycle, cycle)));
        }

        /// <summary>Where it is and how it holds itself t seconds into the flight (no state: any time, any order).</summary>
        public static Pose Sample(Plan p, float t)
        {
            var at = Bezier(p, Along(p, t));
            var ahead = Bezier(p, Along(p, t + 0.08f));
            var behind = Bezier(p, Along(p, t - 0.08f));
            var velocity = (ahead - behind) / (t < 0.08f ? Mathf.Max(t + 0.08f, 0.01f) : 0.16f);
            var flat = Vector3.ProjectOnPlane(velocity, Vector3.up);
            float speed = flat.magnitude;

            // It turns to its way as it lifts, and banks a little into the bow of its path.
            var straight = Vector3.ProjectOnPlane(p.To - p.From, Vector3.up);
            var wanted = Quaternion.LookRotation(speed > 0.4f ? flat : straight);
            var heading = Quaternion.Slerp(p.StartTurn, wanted, Mathf.SmoothStep(0f, 1f, t / 0.55f));
            var nextFlat = Vector3.ProjectOnPlane(Bezier(p, Along(p, t + 0.5f)) - ahead, Vector3.up);
            float turning = speed > 0.4f && nextFlat.sqrMagnitude > 0.0001f ? Vector3.SignedAngle(flat, nextFlat, Vector3.up) : 0f;
            float bank = Mathf.Clamp(-turning * 2f, -22f, 22f);
            float climb = Mathf.Clamp(-Mathf.Atan2(velocity.y, Mathf.Max(speed, 1f)) * Mathf.Rad2Deg * 0.55f, -26f, 10f);

            float glide = Glide(p, t);
            float work = Mathf.Lerp(1.25f, 1f, Mathf.Clamp01(t / 1.6f));
            float amplitude = Mathf.Lerp(work, 0.05f, glide);
            float beat = Phase(p, t);

            // Crouched for the spring; then the body rises on each down stroke and sinks on each up stroke.
            float crouch = t < k_Crouch ? Mathf.Sin(Mathf.PI * t / k_Crouch) : 0f;
            at += Vector3.up * (p.Scale * (-0.02f * crouch - k_Bob * amplitude * Mathf.Sin(beat) * Mathf.Clamp01(t / 0.3f)));

            return new Pose
            {
                Position = at,
                Turn = heading * Quaternion.Euler(climb * Mathf.Clamp01(t / 0.4f), 0f, bank),
                Spread = Mathf.SmoothStep(0f, 1f, t / 0.24f),
                Beat = beat,
                Amplitude = amplitude,
                Dihedral = Mathf.Lerp(8f, 15f, glide),
                Fly = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.6f, t)),
            };
        }

        // ---- Showing a pose ----

        public void Apply(Pose pose)
        {
            MakeWings();
            transform.SetPositionAndRotation(pose.Position, pose.Turn);
            m_Body.SetBlendShapeWeight(0, pose.Fly * 100f);
            bool open = pose.Spread > 0.02f;
            m_WingLeft.enabled = m_WingRight.enabled = open;
            if (!open)
                return;
            Bend(m_RightMesh, pose, 1f);
            Bend(m_LeftMesh, pose, -1f);
        }

        /// <summary>
        /// One wing: each column of the grid follows from the last along the span, elevation changing as it goes so the
        /// tip trails the arm through a stroke (the delay is the whole look of it). Going up the hand folds in and back and
        /// the feathers spill the air; going down the wing is at full stretch. Closing, it lies back along its side.
        /// </summary>
        void Bend(Mesh mesh, Pose pose, float side)
        {
            var at = new Vector3(m_Shoulder.x * side, m_Shoulder.y, m_Shoulder.z);
            float close = 1f - pose.Spread;
            float chord = m_WingChord * Mathf.Lerp(1f, 0.4f, close);
            for (int s = 0; s <= k_Span; s++)
            {
                float k = (float)s / k_Span;
                float stroke = pose.Beat - k * 1.25f;
                float rising = pose.Amplitude * Mathf.Cos(stroke);
                float folding = Mathf.Max(rising, 0f) * k;
                float elevation = pose.Dihedral + pose.Amplitude * 40f * (0.45f + 0.8f * k) * Mathf.Sin(stroke);
                elevation = Mathf.Lerp(elevation, -14f, close);
                float sweep = Mathf.Lerp(-6f + 14f * k + 30f * folding, 78f, close);
                float twist = -16f * k * rising;
                var turn = Quaternion.Euler(0f, sweep * side, elevation * side);
                var outward = turn * new Vector3(side, 0f, 0f);
                var back = turn * Quaternion.Euler(twist, 0f, 0f) * Vector3.back;
                var normal = Vector3.Cross(back, outward) * side;
                for (int c = 0; c <= k_Chord; c++)
                {
                    int i = s * (k_Chord + 1) + c;
                    m_Vertices[i] = at + back * (chord * ((float)c / k_Chord - k_ShoulderOnChord));
                    m_Normals[i] = normal;
                }
                at += outward * (m_WingSpan * Mathf.Lerp(1f, 0.55f, close) * (1f - 0.2f * folding) / k_Span);
            }
            mesh.vertices = m_Vertices;
            mesh.normals = m_Normals;
        }
    }
}
