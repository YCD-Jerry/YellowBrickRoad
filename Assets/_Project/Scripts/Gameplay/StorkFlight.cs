using System.Collections;
using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// The stork in the air (the user, 2026-11-02: she must beat her wings, not stand upright and slide). SM_Stork
    /// is a Tripo model with no bones, standing, wings folded, so her flight is made of three things: two blend
    /// shapes on the body (Fly: level, neck out, legs trailing, the folded wings drawn in; Carry: the same with
    /// the legs down to hold what she carries), and two wings cut from GPT's flying sheet (ART-173b), meshes this
    /// script bends along their span each frame; closed against her side they are hidden and she is the model as
    /// delivered. Every pose is a function of the plan and the time (Sample), so a flight can be looked at at
    /// fixed times with nothing playing. Not solid, ignored layer.
    /// </summary>
    public class StorkFlight : MonoBehaviour
    {
        [SerializeField] SkinnedMeshRenderer m_Body;
        [SerializeField] MeshRenderer m_WingLeft;
        [SerializeField] MeshRenderer m_WingRight;
        [Tooltip("Where a wing's root sits on her back in the Fly shape (the right wing; the left mirrors it).")]
        [SerializeField] Vector3 m_Shoulder = new(0.08f, 0.72f, 0.1f);
        [SerializeField] float m_WingSpan = 1.15f;
        [SerializeField] float m_WingChord = 0.84f;

        const int k_Span = 22, k_Chord = 7;

        /// <summary>One leg of a flight: a curve from where she is to where she is going.</summary>
        public sealed class Plan
        {
            public Vector3 From, Control1, Control2, To;
            public Quaternion StartTurn;
            public float Seconds;
            public bool FromGround, ToGround, Carrying;
        }

        /// <summary>Her pose at a moment.</summary>
        public struct Pose
        {
            public Vector3 Position;
            public Quaternion Turn;
            public float Spread, Beat, Amplitude, Dihedral, Fly, Carry;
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

        /// <summary>The wing meshes, once: a grid over the card (the uv is the texture's whole cut).</summary>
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
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 8f);
            renderer.GetComponent<MeshFilter>().sharedMesh = mesh;
            return mesh;
        }

        // ---- Plans ----

        /// <summary>
        /// A curve to `to`: up by `arc` over the way (a heavy bird climbs first and comes in long and low), about
        /// `speed` m/s on the way, easing out of a standing start and into a landing.
        /// </summary>
        public Plan PlanTo(Vector3 to, float arc, float speed, bool fromGround, bool toGround, bool carrying = false)
        {
            var from = transform.position;
            var flat = Vector3.ProjectOnPlane(to - from, Vector3.up);
            float length = (to - from).magnitude;
            var along = flat.sqrMagnitude > 0.01f ? flat : transform.forward * 0.5f;
            return new Plan
            {
                From = from,
                To = to,
                Control1 = from + along * 0.3f + Vector3.up * (arc + (fromGround ? 0.5f : 0f)),
                Control2 = to - along * 0.32f + Vector3.up * (toGround ? Mathf.Max(arc * 0.35f, 0.9f) : arc * 0.6f),
                StartTurn = transform.rotation,
                Seconds = Mathf.Max(length / Mathf.Max(speed, 0.5f) + (fromGround ? 0.5f : 0f) + (toGround ? 0.9f : 0f), 1.4f),
                FromGround = fromGround,
                ToGround = toGround,
                Carrying = carrying,
            };
        }

        static Vector3 Bezier(Plan p, float u)
        {
            float v = 1f - u;
            return v * v * v * p.From + 3f * v * v * u * p.Control1 + 3f * v * u * u * p.Control2 + u * u * u * p.To;
        }

        /// <summary>How far along the curve at time t: slow out of a standing start, slow into a landing.</summary>
        static float Along(Plan p, float t)
        {
            float k = Mathf.Clamp01(t / p.Seconds);
            float a = Mathf.Pow(k, p.FromGround ? 2.4f : 1.2f), b = Mathf.Pow(1f - k, p.ToGround ? 2.2f : 1.2f);
            return a / (a + b);
        }

        /// <summary>Where she is and how she holds herself t seconds into a leg (no state: any time, any order).</summary>
        public static Pose Sample(Plan p, float t)
        {
            var at = Bezier(p, Along(p, t));
            var ahead = Bezier(p, Along(p, t + 0.08f));
            var behind = Bezier(p, Along(p, t - 0.08f));
            var velocity = (ahead - behind) / 0.16f;
            var flat = Vector3.ProjectOnPlane(velocity, Vector3.up);
            float speed = flat.magnitude;

            // Heading along the flat way; from a standing start she turns as she lifts; she banks into a turn.
            var straight = Vector3.ProjectOnPlane(p.To - p.From, Vector3.up);
            var wanted = speed > 0.3f ? Quaternion.LookRotation(flat) : straight.sqrMagnitude > 0.01f ? Quaternion.LookRotation(straight) : p.StartTurn;
            var heading = p.FromGround ? Quaternion.Slerp(p.StartTurn, wanted, Mathf.SmoothStep(0f, 1f, t / 0.5f)) : wanted;
            var nextFlat = Vector3.ProjectOnPlane(Bezier(p, Along(p, t + 0.3f)) - ahead, Vector3.up);
            float turning = speed > 0.3f && nextFlat.sqrMagnitude > 0.0001f ? Vector3.SignedAngle(flat, nextFlat, Vector3.up) : 0f;
            float bank = Mathf.Clamp(-turning * 1.4f, -24f, 24f);
            // Nose up as she climbs, down as she drops; in the flare at the end she rears right back.
            float flare = p.ToGround ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(p.Seconds - 1.1f, p.Seconds - 0.25f, t)) : 0f;
            float climb = Mathf.Clamp(-Mathf.Atan2(velocity.y, Mathf.Max(speed, 1f)) * Mathf.Rad2Deg * 0.6f, -24f, 16f);
            // Off the ground and down onto it the body goes from standing to level and back.
            float rise = p.FromGround ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.75f, t)) : 1f;
            float settle = p.ToGround ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(p.Seconds - 0.65f, p.Seconds - 0.1f, t)) : 1f;
            float pitch = Mathf.Lerp(climb, -34f, flare);
            float air = rise * settle;

            // Strokes: climbing, carrying or braking hard and deep; in level flight a few beats and a glide.
            float cycle = Mathf.Repeat(t, 3.2f);
            float glide = p.Carrying ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.9f, 2.25f, cycle)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.95f, 3.2f, cycle)));
            glide *= (1f - flare) * Mathf.Clamp01(1f - Mathf.Max(velocity.y, 0f) / 2f);
            float amplitude = Mathf.Lerp(p.Carrying ? 1.1f : 0.85f, 1.2f, Mathf.Max(flare, 1f - rise)) * Mathf.Lerp(1f, 0.1f, glide);
            float rate = p.Carrying ? 2.7f : 2.3f;

            return new Pose
            {
                Position = at,
                Turn = heading * Quaternion.Euler(pitch * air, 0f, bank * air),
                Spread = Mathf.SmoothStep(0f, 1f, Mathf.Min(p.FromGround ? t / 0.38f : 1f, p.ToGround ? (p.Seconds - t) / 0.42f : 1f)),
                Beat = t * rate * Mathf.PI * 2f,
                Amplitude = amplitude,
                Dihedral = Mathf.Lerp(6f, 13f, glide),
                Fly = air * (p.Carrying ? 0f : 1f - flare),
                Carry = air * (p.Carrying ? 1f : flare),
            };
        }

        // ---- Showing a pose ----

        public void Apply(Pose pose)
        {
            MakeWings();
            transform.SetPositionAndRotation(pose.Position, pose.Turn);
            m_Body.SetBlendShapeWeight(0, pose.Fly * 100f);
            m_Body.SetBlendShapeWeight(1, pose.Carry * 100f);
            bool open = pose.Spread > 0.02f;
            m_WingLeft.enabled = m_WingRight.enabled = open;
            if (!open)
                return;
            Bend(m_RightMesh, pose, 1f);
            Bend(m_LeftMesh, pose, -1f);
        }

        /// <summary>
        /// One wing: each column of the grid follows from the last along the span, elevation changing as it goes
        /// so the tip trails the arm through a stroke (the delay is the whole look of it), the feathers twisting
        /// on the stroke. Closing, the wing fans back along her side and narrows.
        /// </summary>
        void Bend(Mesh mesh, Pose pose, float side)
        {
            var at = new Vector3(m_Shoulder.x * side, m_Shoulder.y, m_Shoulder.z);
            float close = 1f - pose.Spread;
            float span = m_WingSpan * Mathf.Lerp(1f, 0.6f, close) / k_Span;
            float chord = m_WingChord * Mathf.Lerp(1f, 0.32f, close);
            for (int s = 0; s <= k_Span; s++)
            {
                float k = (float)s / k_Span;
                float elevation = pose.Dihedral + pose.Amplitude * 34f * (0.5f + 0.75f * k) * Mathf.Sin(pose.Beat - k * 1.25f);
                elevation = Mathf.Lerp(elevation, -8f, close);
                float sweep = Mathf.Lerp(-4f + 16f * k, 168f, close);
                float twist = pose.Amplitude * 14f * k * Mathf.Cos(pose.Beat - k * 1.25f);
                var turn = Quaternion.Euler(0f, sweep * side, elevation * side);
                var outward = turn * new Vector3(side, 0f, 0f);
                var back = turn * Quaternion.Euler(twist, 0f, 0f) * Vector3.back;
                var normal = Vector3.Cross(back, outward) * side;
                for (int c = 0; c <= k_Chord; c++)
                {
                    // The card's root edge runs fore and aft on her back: a little of it ahead of the shoulder, most behind.
                    int i = s * (k_Chord + 1) + c;
                    m_Vertices[i] = at + back * (chord * ((float)c / k_Chord - 0.36f));
                    m_Normals[i] = normal;
                }
                at += outward * span;
            }
            mesh.vertices = m_Vertices;
            mesh.normals = m_Normals;
        }

        // ---- In the story ----

        /// <summary>Flies a leg, frame by frame, and stands her at its end if it ends on the ground.</summary>
        public IEnumerator Fly(Vector3 to, float arc, float speed, bool fromGround, bool toGround, bool carrying = false)
        {
            var plan = PlanTo(to, arc, speed, fromGround, toGround, carrying);
            for (float t = 0f; t < plan.Seconds; t += Time.deltaTime)
            {
                Apply(Sample(plan, t));
                yield return null;
            }
            Apply(Sample(plan, plan.Seconds));
            if (toGround)
                Stand();
        }

        /// <summary>Hangs in the air beating hard, a little up and down with the strokes.</summary>
        public IEnumerator Hover(float seconds)
        {
            var at = transform.position;
            var flat = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            var turn = flat.sqrMagnitude > 0.001f ? Quaternion.LookRotation(flat) : Quaternion.identity;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float beat = t * 3f * Mathf.PI * 2f;
                Apply(new Pose
                {
                    Position = at + Vector3.up * (0.05f * Mathf.Sin(beat - 1.2f)),
                    Turn = turn * Quaternion.Euler(-20f, 0f, 0f),
                    Spread = 1f,
                    Beat = beat,
                    Amplitude = 1.15f,
                    Dihedral = 8f,
                    Carry = 1f,
                });
                yield return null;
            }
        }

        /// <summary>On the ground: the model as delivered, wings folded.</summary>
        public void Stand()
        {
            var flat = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            Apply(new Pose { Position = transform.position, Turn = flat.sqrMagnitude > 0.001f ? Quaternion.LookRotation(flat) : Quaternion.identity });
        }
    }
}
