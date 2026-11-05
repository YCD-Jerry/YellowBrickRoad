using System;
using System.Collections.Generic;
using UnityEngine;

namespace YBR.Narrative
{
    /// <summary>
    /// The forty wolves (book chapter XII; docs/chapters/ch7_outline.md): the pack waits on the horizon and comes on in four waves. A wolf runs in, crouches, leaps; the Tin Woodman's
    /// axe flings it off, and it runs away (the user, 2026-11-05: driven off, no blood). One that lands on him rings off the tin and goes round him for the others; three that get to them and the wave starts again.
    /// Everything moves in <see cref="Tick"/>, with no clock of its own, so that a script can step the whole fight at fixed times in edit mode (docs/reviews/ch7-wolves-20261105/). The director owns the keys and the sound.
    /// </summary>
    public class Ch7Wolves : MonoBehaviour
    {
        public enum State { Waiting, Run, Tell, Leap, Snap, Recoil, Flung, Flee, Gone }
        public enum Swing { Idle, WindUp, Recover, Stunned }

        public sealed class Wolf
        {
            public Transform Root, Visual, Head, Tail, Goal;
            public Transform[] Legs, Eyes;
            public Vector3 Home, From, To, Bend;
            public Quaternion HomeTurn;
            public State State;
            public float T, Phase, Speed, Freeze, Spin, TellSeconds, Seed, Stuck;
            public bool Flank, PastBend, Slip, Return, Perfect;
        }

        struct Call
        {
            public float At;
            public int Count;
            public bool Flank;
            public Call(float at, int count, bool flank = false)
            {
                At = at;
                Count = count;
                Flank = flank;
            }
        }

        sealed class Wave
        {
            public float Tell, Speed;
            public Call[] Calls;
            public int Count
            {
                get
                {
                    int sum = 0;
                    foreach (var call in Calls)
                        sum += call.Count;
                    return sum;
                }
            }
        }

        // 4 + 8 + 12 + 16: forty, as in the book. The first alone and slow, to learn; from the second some go wide, and from the third more than he can let through standing still (MaxBreaches).
        static readonly Wave[] k_Waves =
        {
            new() { Tell = 0.8f, Speed = 6f, Calls = new[] { new Call(0f, 1), new Call(3.6f, 1), new Call(7.2f, 1), new Call(10.8f, 1) } },
            new() { Tell = 0.65f, Speed = 6.5f, Calls = new[] { new Call(0f, 1), new Call(2.6f, 1), new Call(5.2f, 2), new Call(8f, 1), new Call(10f, 1, true), new Call(12.6f, 1), new Call(14.6f, 1, true) } },
            new() { Tell = 0.55f, Speed = 7f, Calls = new[] { new Call(0f, 2), new Call(2.8f, 2), new Call(5.6f, 1, true), new Call(6.4f, 1), new Call(8.4f, 1, true), new Call(9.2f, 2), new Call(11.6f, 1, true), new Call(12.4f, 2) } },
            new() { Tell = 0.5f, Speed = 7.5f, Calls = new[] { new Call(0f, 3), new Call(2.6f, 2), new Call(4f, 1, true), new Call(5.4f, 3), new Call(6.8f, 1, true), new Call(8.2f, 2), new Call(9.4f, 1, true), new Call(10.8f, 2), new Call(12f, 1, true) } },
        };

        public const int MaxBreaches = 3;
        public const float k_WolfRadius = 0.24f;
        const float k_BreathSeconds = 3.5f;
        const float k_BodyGap = 0.1f;       // nobody goes through anybody (the iron rule, QUALITY_BAR B)
        const float k_PackGap = 0.03f;
        const float k_Gone = 70f;
        static readonly float[] k_Turns = { 0f, 35f, -35f, 70f, -70f, 105f, -105f };

        [SerializeField] Transform[] m_Wolves;
        [SerializeField] Transform m_Tin;
        [Tooltip("Who stands behind him: Dorothy, Toto, the Scarecrow, the Lion.")]
        [SerializeField] Transform[] m_Party;

        [Header("The axe")]
        [SerializeField] float m_WindUp = 0.3f;
        [SerializeField] float m_RecoverHit = 0.35f;
        [Tooltip("Longer than a crouch and a leap, less the wind-up: pressing F all the time must not win.")]
        [SerializeField] float m_RecoverMiss = 0.95f;
        [SerializeField] float m_Stun = 0.45f;
        [Tooltip("From his feet to the nearest of the wolf's body, flat.")]
        [SerializeField] float m_Reach = 2f;
        [Tooltip("Either side of where he faces when the blow lands.")]
        [SerializeField] float m_Arc = 80f;
        [SerializeField] float m_AimRadius = 4.5f;
        [SerializeField] int m_MostInABlow = 3;

        [Header("The wolves")]
        [SerializeField] float m_TellAtTin = 2.1f;
        [SerializeField] float m_TellGapToParty = 1.5f;
        [SerializeField] float m_Leap = 0.42f;
        [Tooltip("A wolf this near him comes for him instead of the others; the ones going wide only when closer.")]
        [SerializeField] float m_DrawnToTin = 6.5f;
        [SerializeField] float m_FlankDrawnToTin = 3.2f;
        [SerializeField] float m_FlungHit = 3.6f;
        [SerializeField] float m_FlungPerfect = 5.5f;

        readonly List<Wolf> m_All = new();
        readonly List<Wolf> m_Called = new();
        System.Random m_Random = new(7);
        Transform[] m_Figures;
        Vector3 m_Centre;
        int m_Wave = -1, m_NextCall, m_WaveHits, m_Extra, m_Hits, m_FlankSide = 1;
        float m_WaveClock, m_NextExtra, m_Breath, m_Clock, m_SwingT, m_Recover, m_StunLeft, m_Dt;
        bool m_Running, m_Buffered;
        Wolf m_Aim;

        public IReadOnlyList<Wolf> All => m_All;
        public Swing SwingStage { get; private set; }
        public float WindUpSeconds => m_WindUp;
        public float RecoverLeft => m_Recover - m_SwingT;
        public int Remaining => 40 - m_Hits;
        public int Breaches { get; private set; }
        public int WaveIndex => m_Wave;
        public bool Running => m_Running;
        public bool Finished { get; private set; }
        /// <summary>He is in a blow or ringing from a bite: his legs wait.</summary>
        public bool TinBusy => SwingStage != Swing.Idle;

        public event Action<int> WaveBegan;
        public event Action SwingBegan;
        public event Action<Wolf> Struck;
        public event Action Whiffed;
        public event Action<Wolf> Told;
        public event Action<Wolf> Clanged;
        public event Action<Wolf> Breached;
        public event Action<Wolf> FlankCalled;
        public event Action<Wolf> Left;
        public event Action CountChanged;
        public event Action WaveFailed;

        void Awake() => Prepare();

        /// <summary>Reads the wolves from the scene (Awake; a script stepping in edit mode calls it itself).</summary>
        public void Prepare()
        {
            m_All.Clear();
            foreach (var root in m_Wolves)
            {
                var visual = root.Find("Visual");
                var head = visual.Find("Head");
                m_All.Add(new Wolf
                {
                    Root = root,
                    Visual = visual,
                    Head = head,
                    Tail = visual.Find("Tail"),
                    Legs = new[] { visual.Find("LegFL"), visual.Find("LegFR"), visual.Find("LegBL"), visual.Find("LegBR") },
                    Eyes = new[] { head.Find("EyeL"), head.Find("EyeR") },
                    Home = root.position,
                    HomeTurn = root.rotation,
                    Seed = m_All.Count * 1.7f,
                });
            }
            m_Figures = new List<Transform>(m_Party) { m_Tin }.ToArray();
            m_Centre = m_Party[0].position;
        }

        /// <summary>The fight from the first wave, every wolf on the horizon.</summary>
        public void Begin()
        {
            m_Random = new System.Random(7);
            foreach (var wolf in m_All)
                SendHome(wolf);
            m_Hits = 0;
            m_Wave = -1;
            Finished = false;
            NextWave();
            CountChanged?.Invoke();
        }

        /// <summary>This wave again, after three got through: the ones it has driven off are back on the horizon.</summary>
        public void RestartWave()
        {
            foreach (var wolf in m_Called)
                SendHome(wolf);
            m_Hits -= m_WaveHits;
            m_Wave--;
            NextWave();
            CountChanged?.Invoke();
        }

        void NextWave()
        {
            m_Wave++;
            m_Called.Clear();
            m_WaveClock = 0f;
            m_NextExtra = 0f;
            m_NextCall = 0;
            m_WaveHits = 0;
            m_Extra = 0;
            m_Breath = 0f;
            Breaches = 0;
            SwingStage = Swing.Idle;
            m_Buffered = false;
            m_StunLeft = 0f;
            m_Running = true;
            WaveBegan?.Invoke(m_Wave);
            CountChanged?.Invoke();
        }

        void SendHome(Wolf wolf)
        {
            wolf.Root.gameObject.SetActive(true);
            wolf.Root.SetPositionAndRotation(wolf.Home, wolf.HomeTurn);
            wolf.State = State.Waiting;
            wolf.Flank = wolf.PastBend = wolf.Slip = wolf.Return = false;
            wolf.Goal = null;
            wolf.Speed = wolf.Freeze = wolf.T = wolf.Spin = wolf.Stuck = 0f;
            Pose(wolf, 0f, 0f, 0f);
        }

        // ---------------------------------------------------------------- The axe

        /// <summary>F. False if he can't swing yet; just before he can, the press waits for him.</summary>
        public bool Press()
        {
            if (!m_Running)
                return false;
            if (SwingStage == Swing.Recover && RecoverLeft < 0.15f)
            {
                m_Buffered = true;
                return false;
            }
            if (SwingStage != Swing.Idle)
                return false;
            SwingStage = Swing.WindUp;
            m_SwingT = 0f;
            m_Aim = BestTarget();
            SwingBegan?.Invoke();
            return true;
        }

        Wolf BestTarget()
        {
            Wolf best = null;
            float bestScore = float.MaxValue;
            foreach (var wolf in m_All)
            {
                if (!CanBeHit(wolf))
                    continue;
                float distance = Flat(wolf.Root.position - m_Tin.position).magnitude;
                if (distance > m_AimRadius)
                    continue;
                // The one about to land first, then the nearest.
                float score = distance - (wolf.State == State.Leap ? 3f : wolf.State == State.Tell ? 1.5f : 0f);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = wolf;
                }
            }
            return best;
        }

        static bool CanBeHit(Wolf wolf) => wolf.State is State.Run or State.Tell or State.Leap or State.Snap or State.Recoil;

        void TickSwing(float dt)
        {
            if (SwingStage == Swing.Stunned)
            {
                if ((m_StunLeft -= dt) <= 0f)
                    SwingStage = Swing.Idle;
                return;
            }
            if (SwingStage == Swing.Idle)
                return;
            m_SwingT += dt;
            if (SwingStage == Swing.WindUp)
            {
                m_Aim ??= BestTarget();
                if (m_Aim != null && CanBeHit(m_Aim))
                {
                    var to = Flat(m_Aim.Root.position - m_Tin.position);
                    if (to.sqrMagnitude > 0.01f)
                        m_Tin.rotation = Quaternion.RotateTowards(m_Tin.rotation, Quaternion.LookRotation(to), 900f * dt);
                }
                if (m_SwingT >= m_WindUp)
                {
                    bool struck = Strike();
                    m_Recover = struck ? m_RecoverHit : m_RecoverMiss;
                    m_SwingT = 0f;
                    SwingStage = Swing.Recover;
                    if (!struck)
                        Whiffed?.Invoke();
                }
                return;
            }
            if (m_SwingT < m_Recover)
                return;
            SwingStage = Swing.Idle;
            if (m_StunLeft > 0f)
            {
                SwingStage = Swing.Stunned;
                m_Buffered = false;
            }
            else if (m_Buffered)
            {
                m_Buffered = false;
                Press();
            }
        }

        bool Strike()
        {
            var hits = new List<(Wolf wolf, float distance)>();
            var feet = Flat(m_Tin.position);
            foreach (var wolf in m_All)
            {
                if (!CanBeHit(wolf))
                    continue;
                var (a, b) = BodyAt(wolf.Root.position, wolf.Root.rotation);
                var to = Flat(NearestOnSegment(a, b, m_Tin.position)) - feet;
                float distance = to.magnitude;
                if (distance > m_Reach || (distance > 0.01f && Vector3.Angle(m_Tin.forward, to) > m_Arc))
                    continue;
                hits.Add((wolf, distance));
            }
            hits.Sort((x, y) => x.distance.CompareTo(y.distance));
            for (int i = 0; i < hits.Count && i < m_MostInABlow; i++)
                Fling(hits[i].wolf);
            return hits.Count > 0;
        }

        /// <summary>Off the axe, away from him and not over the others, tumbling; then it runs.</summary>
        void Fling(Wolf wolf)
        {
            wolf.Perfect = wolf.State == State.Leap;
            var away = Flat(wolf.Root.position - m_Tin.position);
            away = away.sqrMagnitude > 0.01f ? away.normalized : m_Tin.forward;
            var fromParty = Flat(m_Tin.position - m_Centre);
            if (fromParty.sqrMagnitude > 0.01f && Vector3.Dot(away, fromParty.normalized) < -0.2f)
            {
                var side = Vector3.Cross(Vector3.up, fromParty.normalized);
                away = side * (Vector3.Dot(away, side) >= 0f ? 1f : -1f);
            }
            wolf.From = wolf.Root.position;
            wolf.To = ClearLanding(wolf, away, wolf.Perfect ? m_FlungPerfect : m_FlungHit);
            wolf.State = State.Flung;
            wolf.T = 0f;
            wolf.Freeze = 0.06f;
            wolf.Return = false;
            m_WaveHits++;
            m_Hits++;
            Struck?.Invoke(wolf);
            Left?.Invoke(wolf);
            CountChanged?.Invoke();
        }

        /// <summary>Where it comes down: that far off the axe, or turned a little, so that it doesn't land on another wolf or anyone.</summary>
        Vector3 ClearLanding(Wolf wolf, Vector3 away, float distance)
        {
            var from = wolf.Root.position;
            from.y = wolf.Home.y;
            foreach (float turn in k_Turns)
            {
                var at = from + Quaternion.Euler(0f, turn, 0f) * away * distance;
                if (SpotIsClear(wolf, at, wolf.Root.rotation))
                    return at;
            }
            return from + away * distance;
        }

        /// <summary>Where a wolf is on the ground, or for one in the air where it will come down: the others keep off that.</summary>
        static Vector3 Standing(Wolf wolf)
        {
            var at = wolf.State is State.Flung or State.Leap ? wolf.To : wolf.Root.position;
            at.y = wolf.Home.y;
            return at;
        }

        /// <summary>Nobody within a hand's breadth of a wolf standing here.</summary>
        bool SpotIsClear(Wolf wolf, Vector3 at, Quaternion facing)
        {
            foreach (var figure in m_Figures)
                if (GapTo(at, facing, figure) < k_BodyGap)
                    return false;
            var (a, b) = BodyAt(at, facing);
            foreach (var other in m_All)
            {
                if (other == wolf || other.State == State.Gone)
                    continue;
                var ground = Standing(other);
                if ((ground - at).sqrMagnitude > 9f)
                    continue;
                var (c, d) = BodyAt(ground, other.Root.rotation);
                if (SegmentsApart(a, b, c, d) - 2f * k_WolfRadius < k_PackGap)
                    return false;
            }
            return true;
        }

        // ---------------------------------------------------------------- The waves

        void TickWave(float dt)
        {
            if (m_Breath > 0f)
            {
                if ((m_Breath -= dt) <= 0f)
                    NextWave();
                return;
            }
            m_WaveClock += dt;
            var wave = k_Waves[m_Wave];
            while (m_NextCall < wave.Calls.Length && m_WaveClock >= wave.Calls[m_NextCall].At)
            {
                var call = wave.Calls[m_NextCall++];
                for (int i = 0; i < call.Count; i++)
                    if (!CallOne(call.Flank))
                        m_Extra++;
            }
            // Those that got through and went back come again, after what was already on its way.
            if (m_Extra > 0 && m_WaveClock >= m_NextExtra && m_NextCall >= wave.Calls.Length)
            {
                if (CallOne(false))
                    m_Extra--;
                m_NextExtra = m_WaveClock + 2f;
            }
            if (m_WaveHits < wave.Count)
                return;
            if (m_Wave + 1 < k_Waves.Length)
                m_Breath = k_BreathSeconds;
            else
            {
                m_Running = false;
                Finished = true;
            }
        }

        bool CallOne(bool flank)
        {
            Wolf best = null;
            float bestScore = float.MaxValue;
            if (flank)
                m_FlankSide = -m_FlankSide;
            foreach (var wolf in m_All)
            {
                if (wolf.State != State.Waiting)
                    continue;
                var at = Flat(wolf.Root.position - m_Centre);
                float side = Vector3.Dot(at, Vector3.forward);
                // Nearest and most to the front first; going wide, the one furthest out on that side.
                float score = flank ? -side * m_FlankSide : at.magnitude + Mathf.Abs(side) * 0.35f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = wolf;
                }
            }
            if (best == null)
                return false;
            best.State = State.Run;
            best.T = 0f;
            best.Flank = flank;
            best.PastBend = !flank;
            best.Slip = false;
            best.Speed = 0f;
            best.TellSeconds = k_Waves[m_Wave].Tell;
            if (flank)
            {
                float side = Vector3.Dot(Flat(best.Root.position - m_Centre), Vector3.forward) >= 0f ? 1f : -1f;
                best.Bend = m_Centre + new Vector3(1.9f, 0f, side * 10.8f);     // 100 degrees round from the front, 11 m out
                FlankCalled?.Invoke(best);
            }
            m_Called.Add(best);
            return true;
        }

        // ---------------------------------------------------------------- A wolf

        /// <summary>One step of the whole fight. <paramref name="dt"/> is the only clock.</summary>
        public void Tick(float dt)
        {
            m_Dt = dt;
            m_Clock += dt;
            TickSwing(dt);
            if (m_Running)
                TickWave(dt);
            foreach (var wolf in m_All)
                TickWolf(wolf, dt);
        }

        void TickWolf(Wolf wolf, float dt)
        {
            if (wolf.State == State.Gone)
                return;
            if (wolf.Freeze > 0f)
            {
                wolf.Freeze -= dt;
                return;
            }
            wolf.T += dt;
            switch (wolf.State)
            {
                case State.Waiting:
                    Pose(wolf, 0f, 0f, 0f);
                    break;
                case State.Run:
                    TickRun(wolf, dt);
                    break;
                case State.Tell:
                    TickTell(wolf, dt);
                    break;
                case State.Leap:
                    TickLeap(wolf);
                    break;
                case State.Snap:
                    Pose(wolf, 0f, 0.4f, 8f * Mathf.Sin(wolf.T * 40f));
                    if (wolf.T >= 0.45f)
                        StartFlee(wolf, true);
                    break;
                case State.Recoil:
                    TickRecoil(wolf);
                    break;
                case State.Flung:
                    TickFlung(wolf);
                    break;
                case State.Flee:
                    TickFlee(wolf, dt);
                    break;
            }
        }

        Transform ChooseGoal(Wolf wolf)
        {
            var at = wolf.Root.position;
            float tin = Flat(at - m_Tin.position).magnitude;
            if (!wolf.Slip && tin < (wolf.Flank ? m_FlankDrawnToTin : m_DrawnToTin))
                return m_Tin;
            Transform best = null;
            float bestGap = float.MaxValue;
            foreach (var one in m_Party)
            {
                float gap = Flat(at - one.position).magnitude;
                if (gap < bestGap)
                {
                    bestGap = gap;
                    best = one;
                }
            }
            return best;
        }

        void TickRun(Wolf wolf, float dt)
        {
            wolf.Goal = ChooseGoal(wolf);
            var at = wolf.Root.position;
            if (wolf.Goal == m_Tin)
                wolf.PastBend = true;
            var aim = wolf.PastBend ? wolf.Goal.position : wolf.Bend;
            if (!wolf.PastBend && Flat(aim - at).magnitude < 2f)
                wolf.PastBend = true;
            bool there = wolf.Goal == m_Tin
                ? Flat(wolf.Goal.position - at).magnitude <= m_TellAtTin
                : wolf.PastBend && GapTo(at, wolf.Root.rotation, wolf.Goal) <= m_TellGapToParty;
            if (there)
            {
                wolf.State = State.Tell;
                wolf.T = 0f;
                wolf.Speed = 0f;
                Told?.Invoke(wolf);
                Pose(wolf, 0f, 0f, 0f);
                return;
            }
            var wave = k_Waves[Mathf.Clamp(m_Wave, 0, k_Waves.Length - 1)];
            wolf.Speed = Mathf.MoveTowards(wolf.Speed, wave.Speed * (wolf.Slip ? 0.85f : 1f), 14f * dt);
            Step(wolf, Flat(aim - at).normalized * (wolf.Speed * dt));
            Pose(wolf, wolf.Speed, 0f, 0f);
        }

        void TickTell(Wolf wolf, float dt)
        {
            // He walked off before it sprang: after him.
            if (wolf.Goal == m_Tin && Flat(wolf.Goal.position - wolf.Root.position).magnitude > m_TellAtTin + 1.2f)
            {
                wolf.State = State.Run;
                return;
            }
            var to = Flat(wolf.Goal.position - wolf.Root.position);
            if (to.sqrMagnitude > 0.01f)
                wolf.Root.rotation = Quaternion.RotateTowards(wolf.Root.rotation, Quaternion.LookRotation(to), 360f * dt);
            Pose(wolf, 0f, Mathf.SmoothStep(0f, 1f, wolf.T / 0.18f), 0f);
            if (wolf.T < wolf.TellSeconds)
                return;
            wolf.From = wolf.Root.position;
            wolf.To = Landing(wolf);
            wolf.State = State.Leap;
            wolf.T = 0f;
        }

        void TickLeap(Wolf wolf)
        {
            float k = Mathf.Clamp01(wolf.T / m_Leap);
            var at = Vector3.Lerp(wolf.From, wolf.To, k);
            at.y = wolf.Home.y + Mathf.Sin(k * Mathf.PI) * 0.55f;
            wolf.Root.position = at;
            // Nose up going up, down coming down; legs reaching.
            Pose(wolf, 0f, 0f, Mathf.Lerp(-24f, 22f, k), 1f);
            if (k < 1f)
                return;
            wolf.T = 0f;
            if (wolf.Goal == m_Tin)
            {
                // It rings off the tin and he is staggered a moment; it goes round him for the others.
                m_StunLeft = m_Stun;
                if (SwingStage == Swing.Idle)
                {
                    SwingStage = Swing.Stunned;
                    m_Buffered = false;
                }
                wolf.From = wolf.Root.position;
                var back = Flat(wolf.From - m_Tin.position);
                wolf.To = wolf.From + (back.sqrMagnitude > 0.01f ? back.normalized : -wolf.Root.forward) * 1.3f;
                wolf.State = State.Recoil;
                Clanged?.Invoke(wolf);
                return;
            }
            wolf.State = State.Snap;
            Breaches++;
            m_Extra++;
            Breached?.Invoke(wolf);
            CountChanged?.Invoke();
            if (Breaches >= MaxBreaches && m_Running)
            {
                m_Running = false;
                WaveFailed?.Invoke();
            }
        }

        void TickRecoil(Wolf wolf)
        {
            float k = Mathf.Clamp01(wolf.T / 0.35f);
            Step(wolf, Vector3.Lerp(wolf.From, wolf.To, k) - wolf.Root.position, keepFacing: true);
            Pose(wolf, 2f, 0.3f * (1f - k), 0f);
            if (k < 1f)
                return;
            wolf.Slip = true;
            wolf.State = State.Run;
            wolf.T = 0f;
            wolf.Speed = 2f;
        }

        void TickFlung(Wolf wolf)
        {
            float seconds = wolf.Perfect ? 0.7f : 0.55f;
            float k = Mathf.Clamp01(wolf.T / seconds);
            var flat = Flat(Vector3.Lerp(wolf.From, wolf.To, Mathf.Sqrt(k)) - wolf.Root.position);
            // It goes over other wolves in the air (ClearLanding keeps where it comes down clear), never through the people.
            if (flat.sqrMagnitude > 0f && ClearOfPeople(wolf, wolf.Root.position + flat))
                wolf.Root.position += flat;
            var at = wolf.Root.position;
            at.y = wolf.Home.y + Mathf.Sin(k * Mathf.PI) * (wolf.Perfect ? 1.5f : 0.85f);
            wolf.Root.position = at;
            wolf.Spin = k * (wolf.Perfect ? 720f : 360f);
            Pose(wolf, 0f, 0f, 0f, 1f);
            if (k < 1f)
                return;
            wolf.Spin = 0f;
            StartFlee(wolf, false);
        }

        void StartFlee(Wolf wolf, bool comesBack)
        {
            wolf.State = State.Flee;
            wolf.T = 0f;
            wolf.Speed = 2f;
            wolf.Return = comesBack;
            wolf.Slip = false;
            float side = Vector3.Dot(Flat(wolf.Root.position - m_Centre), Vector3.forward) >= 0f ? 1f : -1f;
            float bearing = (55f + (float)m_Random.NextDouble() * 23f) * Mathf.Deg2Rad;
            wolf.To = m_Centre + new Vector3(-Mathf.Cos(bearing), 0f, side * Mathf.Sin(bearing)) * (k_Gone + 4f);
            if (comesBack)
                Left?.Invoke(wolf);
        }

        void TickFlee(Wolf wolf, float dt)
        {
            var aim = wolf.Return ? wolf.Home : wolf.To;
            var to = Flat(aim - wolf.Root.position);
            wolf.Speed = Mathf.MoveTowards(wolf.Speed, 8f, 12f * dt);
            if (wolf.Return && to.magnitude < 0.3f)
            {
                SendHome(wolf);
                return;
            }
            if (!wolf.Return && Flat(wolf.Root.position - m_Centre).magnitude > k_Gone)
            {
                wolf.State = State.Gone;
                wolf.Root.gameObject.SetActive(false);
                return;
            }
            if (to.sqrMagnitude > 0.0001f)
                Step(wolf, to.normalized * (wolf.Speed * dt));
            Pose(wolf, wolf.Speed, 0f, 0f, 0f, true);
        }

        // ---------------------------------------------------------------- Nobody through anybody

        /// <summary>Its step, or the nearest turn of it that leaves it clear of everyone; none at all this frame if there is none.</summary>
        void Step(Wolf wolf, Vector3 step, bool keepFacing = false)
        {
            step.y = 0f;
            if (step.sqrMagnitude < 1e-8f)
                return;
            foreach (float turn in k_Turns)
            {
                var tried = Quaternion.Euler(0f, turn, 0f) * step;
                var facing = keepFacing ? wolf.Root.rotation : Quaternion.LookRotation(tried);
                var at = wolf.Root.position + tried;
                if (!HasRoom(wolf, at, facing))
                    continue;
                at.y = wolf.Home.y;
                wolf.Root.position = at;
                if (!keepFacing)
                    wolf.Root.rotation = Quaternion.RotateTowards(wolf.Root.rotation, facing, 540f * m_Dt);
                wolf.Stuck = 0f;
                return;
            }
            wolf.Stuck += m_Dt;
        }

        /// <summary>May it stand there? Never into anyone; one already too close may still step away.</summary>
        bool HasRoom(Wolf wolf, Vector3 next, Quaternion facing)
        {
            foreach (var figure in m_Figures)
            {
                float gap = GapTo(next, facing, figure);
                if (gap < k_BodyGap && gap < GapTo(wolf.Root.position, wolf.Root.rotation, figure))
                    return false;
            }
            // Hemmed in by its own pack it squeezes through: a wave that can't end is worse (one stood 175 s among the others, docs/reviews/ch7-wolves-20261105/).
            if (wolf.Stuck > 0.4f)
                return true;
            var (a, b) = BodyAt(next, facing);
            var (e, f) = BodyAt(wolf.Root.position, wolf.Root.rotation);
            foreach (var other in m_All)
            {
                if (other == wolf || other.State == State.Gone)
                    continue;
                var ground = Standing(other);
                if ((ground - next).sqrMagnitude > 9f)
                    continue;
                var (c, d) = BodyAt(ground, other.Root.rotation);
                float gap = SegmentsApart(a, b, c, d) - 2f * k_WolfRadius;
                if (gap < k_PackGap && gap < SegmentsApart(e, f, c, d) - 2f * k_WolfRadius)
                    return false;
            }
            return true;
        }

        bool ClearOfPeople(Wolf wolf, Vector3 next)
        {
            foreach (var figure in m_Figures)
            {
                float gap = GapTo(next, wolf.Root.rotation, figure);
                if (gap < k_BodyGap && gap < GapTo(wolf.Root.position, wolf.Root.rotation, figure))
                    return false;
            }
            return true;
        }

        /// <summary>The Tin Woodman's own step: clear of every wolf and everyone he guards.</summary>
        public bool TinHasRoom(Vector3 next)
        {
            var (ta, tb, tr) = FigureBody(m_Tin, next);
            var (ua, ub, _) = FigureBody(m_Tin, m_Tin.position);
            foreach (var one in m_Party)
            {
                var (a, b, r) = FigureBody(one, one.position);
                float gap = SegmentsApart(ta, tb, a, b) - tr - r;
                if (gap < k_BodyGap && gap < SegmentsApart(ua, ub, a, b) - tr - r)
                    return false;
            }
            foreach (var wolf in m_All)
            {
                if (wolf.State is State.Gone or State.Waiting)
                    continue;
                var (a, b) = BodyAt(wolf.Root.position, wolf.Root.rotation);
                float gap = SegmentsApart(ta, tb, a, b) - tr - k_WolfRadius;
                if (gap < k_BodyGap && gap < SegmentsApart(ua, ub, a, b) - tr - k_WolfRadius)
                    return false;
            }
            return true;
        }

        /// <summary>The nearest it can land, on the line to whom it sprang at, with a hand's breadth to spare from everyone.</summary>
        Vector3 Landing(Wolf wolf)
        {
            var from = wolf.Root.position;
            var way = Flat(wolf.Goal.position - from);
            way = way.sqrMagnitude > 0.01f ? way.normalized : wolf.Root.forward;
            var facing = Quaternion.LookRotation(way);
            float best = 0f;
            for (float d = 0.05f; d < 5f; d += 0.05f)
            {
                bool clear = true;
                foreach (var figure in m_Figures)
                    clear &= GapTo(from + way * d, facing, figure) >= k_BodyGap;
                if (!clear)
                    break;
                // Short of another wolf if one is there; it can still land further on, past it.
                if (SpotIsClear(wolf, from + way * d, facing))
                    best = d;
            }
            return from + way * best;
        }

        /// <summary>From the wolf's shoulders to its rump, at the height of its body: the same capsule as its collider.</summary>
        public static (Vector3 a, Vector3 b) BodyAt(Vector3 at, Quaternion facing)
        {
            var centre = at + Vector3.up * 0.62f;
            var along = facing * Vector3.forward;
            return (centre + along * 0.62f, centre - along * 0.5f);
        }

        /// <summary>A wolf at this spot to this figure, skin to skin.</summary>
        public float GapTo(Vector3 at, Quaternion facing, Transform figure)
        {
            var (a, b) = BodyAt(at, facing);
            var (c, d, r) = FigureBody(figure, figure.position);
            return SegmentsApart(a, b, c, d) - k_WolfRadius - r;
        }

        static (Vector3 a, Vector3 b, float radius) FigureBody(Transform who, Vector3 at)
        {
            if (who.TryGetComponent<CapsuleCollider>(out var capsule))
            {
                var axis = capsule.direction == 2 ? Vector3.forward : capsule.direction == 0 ? Vector3.right : Vector3.up;
                float half = Mathf.Max(0f, capsule.height / 2f - capsule.radius);
                return (at + who.rotation * (capsule.center + axis * half), at + who.rotation * (capsule.center - axis * half), capsule.radius);
            }
            if (who.TryGetComponent<CharacterController>(out var controller))
            {
                float half = Mathf.Max(0f, controller.height / 2f - controller.radius);
                return (at + Vector3.up * (controller.center.y + half), at + Vector3.up * (controller.center.y - half), controller.radius);
            }
            return (at + Vector3.up * 0.3f, at + Vector3.up * 0.3f, 0.3f);
        }

        static Vector3 NearestOnSegment(Vector3 a, Vector3 b, Vector3 p)
        {
            var d = b - a;
            float t = d.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude);
            return a + d * t;
        }

        /// <summary>The nearest two line segments come.</summary>
        public static float SegmentsApart(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2)
        {
            Vector3 d1 = q1 - p1, d2 = q2 - p2, r = p1 - p2;
            float a = d1.sqrMagnitude, e = d2.sqrMagnitude, f = Vector3.Dot(d2, r), s, t;
            if (a < 1e-6f)
            {
                s = 0f;
                t = e < 1e-6f ? 0f : Mathf.Clamp01(f / e);
            }
            else
            {
                float c = Vector3.Dot(d1, r);
                if (e < 1e-6f)
                {
                    t = 0f;
                    s = Mathf.Clamp01(-c / a);
                }
                else
                {
                    float b = Vector3.Dot(d1, d2), denominator = a * e - b * b;
                    s = denominator > 1e-6f ? Mathf.Clamp01((b * f - c * e) / denominator) : 0f;
                    t = (b * s + f) / e;
                    if (t < 0f)
                    {
                        t = 0f;
                        s = Mathf.Clamp01(-c / a);
                    }
                    else if (t > 1f)
                    {
                        t = 1f;
                        s = Mathf.Clamp01((b - c) / a);
                    }
                }
            }
            return Vector3.Distance(p1 + d1 * s, p2 + d2 * t);
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        // ---------------------------------------------------------------- Its boxes

        /// <summary>
        /// Legs and head and tail by pivots, in place of the Tripo wolf's clips. <paramref name="speed"/> m/s drives the gallop (a stride about 1.7 m); crouch 0..1 is the tell;
        /// nose down in degrees; reaching 1 is legs out in the air; tuck is tail and head down, running away.
        /// </summary>
        void Pose(Wolf wolf, float speed, float crouch, float pitch, float reaching = 0f, bool tuck = false)
        {
            wolf.Phase += speed * m_Dt / 1.7f * Mathf.PI * 2f;
            float amount = Mathf.Clamp01(speed / 5f);
            float Swing(float offset) => Mathf.Sin(wolf.Phase + offset) * 38f * amount;
            // Straight box legs: down 0.14 m on legs of 0.54 m takes them 42 degrees out, front and back, to keep the feet on the ground.
            wolf.Legs[0].localRotation = Quaternion.Euler(Swing(0f) - reaching * 50f - crouch * 42f, 0f, 0f);
            wolf.Legs[1].localRotation = Quaternion.Euler(Swing(0.7f) - reaching * 50f - crouch * 42f, 0f, 0f);
            wolf.Legs[2].localRotation = Quaternion.Euler(Swing(Mathf.PI) + reaching * 50f + crouch * 42f, 0f, 0f);
            wolf.Legs[3].localRotation = Quaternion.Euler(Swing(Mathf.PI + 0.7f) + reaching * 50f + crouch * 42f, 0f, 0f);

            // The tumble turns about the middle of the body, not its feet.
            var middle = Vector3.up * 0.62f;
            var turn = Quaternion.Euler(pitch, 0f, wolf.Spin);
            wolf.Visual.localRotation = turn;
            wolf.Visual.localPosition = middle - turn * middle + Vector3.up * (Mathf.Abs(Mathf.Sin(wolf.Phase)) * 0.07f * amount - crouch * 0.14f);

            float idle = Mathf.Sin(m_Clock * 0.5f + wolf.Seed);
            bool still = wolf.State == State.Waiting;
            wolf.Head.localRotation = Quaternion.Euler(tuck ? 22f : crouch * 20f, still ? idle * 18f : 0f, 0f);
            float tail = tuck ? 48f : crouch > 0f ? Mathf.Lerp(18f, -32f, crouch) : 18f - amount * 22f;
            wolf.Tail.localRotation = Quaternion.Euler(tail, still ? idle * 9f : 0f, 0f);
            // The eyes catch the sun as it crouches: the moment to swing.
            float eye = 1f + crouch * 1.6f;
            foreach (var one in wolf.Eyes)
                one.localScale = new Vector3(0.035f, 0.035f, 0.03f) * eye;
        }
    }
}
