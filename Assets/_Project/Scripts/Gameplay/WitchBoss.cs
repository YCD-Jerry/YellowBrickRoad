using System;
using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// The Wicked Witch in the fight (docs/chapters/ch7_outline.md, stage 5): three moves in turn, each warned of for a second or more and each got away from on foot. The invisible iron bar, a line of light on the ground
    /// that trips whoever is still on it; her good eye, a beam that sweeps slowly and that anything solid stops; her umbrella, close to, with a raised arm first. She is afraid of the kiss on Dorothy's forehead and never comes
    /// nearer than arm's length. Everything moves in <see cref="Tick"/>, so a script can step it at fixed times.
    /// N-195/196 (round 8): the bar was her trick for a shoe and is out of the turn; in the maze she stands on her dais (<see cref="Rooted"/>) and throws a slow green bolt that
    /// follows Dorothy and dies on any wall; the eye's beam stops at the walls too; the umbrella only if Dorothy comes within reach of the dais.
    /// </summary>
    public class WitchBoss : MonoBehaviour
    {
        public enum Move { Rest, Bar, Eye, Umbrella, Bolt }

        const float k_Rest = 1.8f, k_BarWarning = 1.4f, k_BarAfter = 0.35f, k_BarWide = 0.7f, k_BarLong = 7f;
        const float k_EyeWarning = 0.8f, k_EyeSweep = 3.2f, k_EyeArc = 55f, k_EyeWide = 6f, k_EyeReach = 21f;
        const float k_UmbrellaChase = 3.2f, k_UmbrellaWarning = 0.9f, k_UmbrellaSwing = 0.25f, k_UmbrellaReach = 2.4f;
        const float k_Walk = 1f, k_Chase = 2.3f, k_KeepOff = 1.5f;
        const float k_BoltWarning = 0.7f, k_BoltSpeed = 3.4f, k_BoltTurn = 45f, k_BoltLife = 7f, k_BoltRadius = 0.18f, k_BoltHits = 0.4f, k_BoltDrop = 1.6f;
        // N-207: Dorothy's body for what the beam and the bolt can touch (she is about 1.3 m); the beam's half width and her own make k_EyeHits.
        const float k_Chest = 0.9f, k_Head = 1.2f, k_EyeHits = 0.32f, k_EyePast = 1f;
        const int k_NotFigures = ~(1 << 2);

        [SerializeField] Transform m_Bar;
        [SerializeField] Transform m_Beam;
        [SerializeField] Transform m_Umbrella;
        [SerializeField] float m_EyeHeight = 1.05f;
        [Tooltip("N-234: her one good eye, on her head bone: the beam starts here and turns with her head. Empty: m_EyeHeight above her feet.")]
        [SerializeField] Transform m_Eye;
        [Tooltip("N-234: the bright pale spot where the beam lands.")]
        [SerializeField] Transform m_BeamSpot;
        [Tooltip("N-234: a small bright glow on her pupil while the beam shows, turned to the camera: the light's source.")]
        [SerializeField] Transform m_EyeFlare;
        [Tooltip("The bolt's glow (N-195): it flies from her hand.")]
        [SerializeField] Transform m_Bolt;

        Transform m_Target;
        Move m_Next = Move.Bar;
        float m_T, m_AimYaw;
        bool m_Struck;
        Vector3 m_UmbrellaRest;
        Quaternion m_UmbrellaTurn;
        bool m_Ready;

        public Move Current { get; private set; }

        /// <summary>Seconds into the current move.</summary>
        public float Since => m_T;
        public bool Running { get; private set; }

        /// <summary>On her dais in the maze: she turns but never walks; the umbrella only for whoever comes within reach.</summary>
        public bool Rooted { get; set; }

        Vector3 m_BoltAt, m_BoltWay;
        float m_EyeDistance = 6f;

        /// <summary>She was caught by this move.</summary>
        public event Action<Move> Caught;
        public event Action<Move> Began;

        public void Begin(Transform target)
        {
            if (!m_Ready)
            {
                m_Ready = true;
                m_UmbrellaRest = m_Umbrella.localPosition;
                m_UmbrellaTurn = m_Umbrella.localRotation;
            }
            m_Target = target;
            m_Next = Move.Eye;
            Enter(Move.Rest);
            Running = true;
        }

        public void Stop()
        {
            Running = false;
            Current = Move.Rest;
            if (m_Bar != null)
                m_Bar.gameObject.SetActive(false);
            if (m_Beam != null)
                m_Beam.gameObject.SetActive(false);
            if (m_BeamSpot != null)
                m_BeamSpot.gameObject.SetActive(false);
            if (m_EyeFlare != null)
                m_EyeFlare.gameObject.SetActive(false);
            if (m_Bolt != null)
                m_Bolt.gameObject.SetActive(false);
            if (m_Ready)
                m_Umbrella.SetLocalPositionAndRotation(m_UmbrellaRest, m_UmbrellaTurn);
        }

        void Enter(Move move)
        {
            Current = move;
            m_T = 0f;
            m_Struck = false;
            m_Bar.gameObject.SetActive(false);
            m_Beam.gameObject.SetActive(false);
            if (m_BeamSpot != null)
                m_BeamSpot.gameObject.SetActive(false);
            if (m_EyeFlare != null)
                m_EyeFlare.gameObject.SetActive(false);
            if (m_Bolt != null)
                m_Bolt.gameObject.SetActive(false);
            m_Umbrella.SetLocalPositionAndRotation(m_UmbrellaRest, m_UmbrellaTurn);
            if (move != Move.Rest)
                Began?.Invoke(move);
        }

        public void Tick(float dt)
        {
            if (!Running)
                return;
            m_T += dt;
            switch (Current)
            {
                case Move.Rest:
                    if (Rooted)
                        Walk(0f, float.MaxValue);
                    else
                        Walk(k_Walk * dt, 3.5f);
                    if (m_T >= k_Rest)
                    {
                        var move = m_Next;
                        // Eye, bolt, umbrella; the umbrella, from the dais, only when she is in reach of it.
                        m_Next = move == Move.Eye ? Move.Bolt : move == Move.Bolt ? Move.Umbrella : Move.Eye;
                        if (move == Move.Umbrella && Rooted && Flat(m_Target.position - transform.position).magnitude > k_UmbrellaReach)
                            move = Move.Eye;
                        Enter(move);
                        if (move == Move.Bar)
                            LayTheBar();
                        else if (move == Move.Eye)
                        {
                            m_AimYaw = YawTo(m_Target.position);
                            m_EyeDistance = Mathf.Clamp(Flat(m_Target.position - transform.position).magnitude, 2.5f, k_EyeReach - 2f);
                        }
                        else if (move == Move.Bolt)
                            m_BoltWay = Flat(m_Target.position - transform.position).normalized;
                    }
                    break;
                case Move.Bolt:
                    TickBolt(dt);
                    break;
                case Move.Bar:
                    TickBar();
                    break;
                case Move.Eye:
                    TickEye();
                    break;
                case Move.Umbrella:
                    TickUmbrella(dt);
                    break;
            }
        }

        // ---- The bar ----

        void LayTheBar()
        {
            var across = Vector3.Cross(Vector3.up, Flat(m_Target.position - transform.position).normalized);
            var at = m_Target.position;
            at.y = 0.03f;
            m_Bar.gameObject.SetActive(true);
            m_Bar.SetPositionAndRotation(at, Quaternion.LookRotation(across));
            m_Bar.localScale = new Vector3(0.05f, 0.02f, k_BarLong);
        }

        void TickBar()
        {
            float k = Mathf.Clamp01(m_T / k_BarWarning);
            m_Bar.localScale = new Vector3(Mathf.Lerp(0.05f, k_BarWide * 1.6f, k * k), 0.02f, k_BarLong);
            if (!m_Struck && m_T >= k_BarWarning)
            {
                m_Struck = true;
                var along = m_Bar.forward;
                var off = Flat(m_Target.position - m_Bar.position);
                float sideways = Vector3.Cross(along, off).magnitude, lengthways = Mathf.Abs(Vector3.Dot(along, off));
                if (sideways < k_BarWide && lengthways < k_BarLong * 0.5f)
                    Caught?.Invoke(Move.Bar);
            }
            if (m_T >= k_BarWarning + k_BarAfter)
                Enter(Move.Rest);
        }

        // ---- The eye ----

        // N-207: from her dais the beam went out level over Dorothy's head. It now slants down to the ground a step beyond where she stood when the sweep
        // began, so it sweeps a line of light along the floor through her: it hits only what it really passes through, a wall still stops it, and a step or two
        // out (or in, under it) during the warning gets her clear.
        void TickEye()
        {
            var eye = Eye;
            float yaw = m_T < k_EyeWarning
                ? m_AimYaw - k_EyeArc
                : Mathf.Lerp(m_AimYaw - k_EyeArc, m_AimYaw + k_EyeArc, Mathf.Clamp01((m_T - k_EyeWarning) / k_EyeSweep));
            var flat = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            transform.rotation = Quaternion.LookRotation(flat);
            // To the floor a step past the aimed distance.
            float floor = m_Target.position.y, drop = Mathf.Max(0.3f, eye.y - floor);
            var way = (flat * (m_EyeDistance + k_EyePast) + Vector3.down * drop).normalized;
            // A thin thread while it warns, the full beam once it moves.
            float length = ShowBeam(eye, way, m_T < k_EyeWarning ? 0.04f : 0.32f, Camera.main);
            if (m_T >= k_EyeWarning && !m_Struck && BodyNear(eye, eye + way * length, k_EyeHits))
            {
                m_Struck = true;
                Caught?.Invoke(Move.Eye);
            }
            if (m_T >= k_EyeWarning + k_EyeSweep)
                Enter(Move.Rest);
        }

        /// <summary>Where the beam starts: her good eye (N-234), or her eye height above her feet if the rig has none.</summary>
        public Vector3 Eye => m_Eye != null ? m_Eye.position + transform.forward * k_EyeSurface : transform.position + Vector3.up * m_EyeHeight;

        // The marker sits in the middle of the eyeball; the light leaves its front, on the pupil.
        const float k_EyeSurface = 0.016f;

        /// <summary>
        /// N-234: lays the beam from <paramref name="eye"/> along <paramref name="way"/> to the first thing it meets (walls stop it, glass and figures don't):
        /// the ribbon of light turned flat to <paramref name="view"/> so it reads as a shaft from every side, and the spot where it lands. Returns its length.
        /// </summary>
        public float ShowBeam(Vector3 eye, Vector3 way, float wide, Camera view)
        {
            float length = k_EyeReach;
            bool landed = Physics.Raycast(eye, way, out var hit, k_EyeReach, k_NotFigures, QueryTriggerInteraction.Ignore);
            if (landed)
                length = hit.distance;
            var toView = view != null ? view.transform.position - (eye + way * (length * 0.5f)) : Vector3.up;
            var facing = Vector3.ProjectOnPlane(toView, way);
            m_Beam.gameObject.SetActive(true);
            m_Beam.SetPositionAndRotation(eye, Quaternion.LookRotation(way, facing.sqrMagnitude > 1e-4f ? facing : Vector3.up));
            m_Beam.localScale = new Vector3(wide, 1f, length);
            if (m_EyeFlare != null)
            {
                // The source on her pupil: a little star turned to the camera, breathing.
                m_EyeFlare.gameObject.SetActive(true);
                var toEye = view != null ? eye - view.transform.position : way;
                m_EyeFlare.SetPositionAndRotation(eye - (toEye.sqrMagnitude > 1e-4f ? toEye.normalized : way) * 0.02f, Quaternion.LookRotation(toEye.sqrMagnitude > 1e-4f ? toEye : way));
                m_EyeFlare.localScale = Vector3.one * (0.09f + wide * 0.35f) * (1f + 0.12f * Mathf.Sin(Time.time * 9f));
            }
            if (m_BeamSpot != null)
            {
                m_BeamSpot.gameObject.SetActive(landed);
                if (landed)
                {
                    m_BeamSpot.SetPositionAndRotation(hit.point + hit.normal * 0.08f,     // above the tiles' relief (the floor collider is flat under them)
                         Quaternion.FromToRotation(Vector3.back, hit.normal));
                    m_BeamSpot.localScale = Vector3.one * Mathf.Max(0.45f, wide * 5.5f);
                }
            }
            return length;
        }

        /// <summary>Whether a segment comes within <paramref name="radius"/> of Dorothy's body (a line from her shins to her head).</summary>
        bool BodyNear(Vector3 a, Vector3 b, float radius)
        {
            var feet = m_Target.position + Vector3.up * 0.2f;
            var head = m_Target.position + Vector3.up * k_Head;
            return SegmentGap(a, b, feet, head) < radius;
        }

        /// <summary>The nearest two segments come (sampled: the beam and bolt are short and slow enough for 24 steps).</summary>
        static float SegmentGap(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            float best = float.MaxValue;
            for (int i = 0; i <= 24; i++)
            {
                var p = Vector3.Lerp(a, b, i / 24f);
                var cd = d - c;
                float t = Mathf.Clamp01(Vector3.Dot(p - c, cd) / cd.sqrMagnitude);
                best = Mathf.Min(best, Vector3.Distance(p, c + cd * t));
            }
            return best;
        }

        // ---- The umbrella ----

        void TickUmbrella(float dt)
        {
            float distance = Flat(m_Target.position - transform.position).magnitude;
            if (m_T < k_UmbrellaChase && !m_Struck)
            {
                Walk(Rooted ? 0f : k_Chase * dt, k_UmbrellaReach - 0.3f);
                if (Rooted && distance > k_UmbrellaReach)
                {
                    Enter(Move.Rest);
                    return;
                }
                if (distance > k_UmbrellaReach - 0.2f)
                    return;
                // Close enough: up it goes, the warning.
                m_Struck = true;
                m_T = k_UmbrellaChase;
            }
            float since = m_T - k_UmbrellaChase;
            if (since < k_UmbrellaWarning)
            {
                m_Umbrella.localRotation = Quaternion.Slerp(m_UmbrellaTurn, Quaternion.Euler(-110f, 0f, 0f), Mathf.Clamp01(since / 0.3f));
                return;
            }
            if (since < k_UmbrellaWarning + k_UmbrellaSwing)
            {
                float k = (since - k_UmbrellaWarning) / k_UmbrellaSwing;
                m_Umbrella.localRotation = Quaternion.Euler(Mathf.Lerp(-110f, 40f, k), 0f, 0f);
                if (m_Struck && k >= 0.5f)
                {
                    m_Struck = false;
                    m_T += 0f;
                    var to = Flat(m_Target.position - transform.position);
                    if (to.magnitude < k_UmbrellaReach && Vector3.Angle(transform.forward, to) < 70f)
                        Caught?.Invoke(Move.Umbrella);
                }
                return;
            }
            Enter(Move.Rest);
        }

        // ---- The bolt ----

        /// <summary>A green glow gathers in her raised hand, then flies after Dorothy, turning slowly; a wall puts it out, and so does time.</summary>
        void TickBolt(float dt)
        {
            if (m_Bolt == null)
            {
                Enter(Move.Rest);
                return;
            }
            var hand = transform.position + Vector3.up * (m_EyeHeight + 0.25f) + transform.forward * 0.3f;
            m_Bolt.gameObject.SetActive(true);
            if (m_T < k_BoltWarning)
            {
                Walk(0f, float.MaxValue);
                m_BoltAt = hand;
                m_Bolt.position = hand;
                m_Bolt.localScale = Vector3.one * Mathf.Lerp(0.05f, 0.36f, m_T / k_BoltWarning);
                return;
            }
            // N-207: it comes down off the dais to the height of her chest and then flies level, turning after her on the ground's plane only,
            // so a child can be hit and can also step out of its way.
            var chest = m_Target.position + Vector3.up * k_Chest;
            var want = Flat(chest - m_BoltAt).normalized;
            if (want.sqrMagnitude > 0.01f)
                m_BoltWay = Vector3.RotateTowards(m_BoltWay.sqrMagnitude > 0.01f ? m_BoltWay : want, want, k_BoltTurn * Mathf.Deg2Rad * dt, 0f);
            var was = m_BoltAt;
            m_BoltAt += m_BoltWay * (k_BoltSpeed * dt);
            m_BoltAt.y = Mathf.MoveTowards(m_BoltAt.y, chest.y, k_BoltDrop * dt);
            m_Bolt.position = m_BoltAt;
            m_Bolt.localScale = Vector3.one * (0.36f + 0.04f * Mathf.Sin(m_T * 20f));
            if (BodyNear(was, m_BoltAt, k_BoltHits))
            {
                Caught?.Invoke(Move.Bolt);
                Enter(Move.Rest);
                return;
            }
            if (m_T > k_BoltWarning + k_BoltLife || Physics.CheckSphere(m_BoltAt, k_BoltRadius, k_NotFigures, QueryTriggerInteraction.Ignore))
                Enter(Move.Rest);
        }

        // ---- Her feet ----

        /// <summary>Towards her, stopping that far off; round what is solid, and never nearer than arm's length.</summary>
        void Walk(float step, float stopAt)
        {
            var to = Flat(m_Target.position - transform.position);
            if (to.sqrMagnitude < 0.01f)
                return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 360f * Mathf.Max(step, 0.02f));
            if (to.magnitude <= Mathf.Max(stopAt, k_KeepOff))
                return;
            foreach (float turn in new[] { 0f, 40f, -40f, 80f, -80f })
            {
                var next = transform.position + Quaternion.Euler(0f, turn, 0f) * to.normalized * step;
                if (!Physics.CheckCapsule(next + Vector3.up * 0.3f, next + Vector3.up * 1f, 0.22f, k_NotFigures, QueryTriggerInteraction.Ignore))
                {
                    transform.position = next;
                    return;
                }
            }
        }

        float YawTo(Vector3 point)
        {
            var to = Flat(point - transform.position);
            return Quaternion.LookRotation(to.sqrMagnitude > 0.01f ? to : transform.forward).eulerAngles.y;
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }
    }
}
