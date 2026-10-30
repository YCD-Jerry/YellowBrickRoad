using System;
using System.Collections.Generic;
using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// How one companion walks with Dorothy when nobody is directing him (the user, 2026-10-28: "a real
    /// journey has someone ahead and someone behind ... let them move inside a circle round Dorothy,
    /// sometimes running, sometimes walking, sometimes stopping"). Every few seconds he picks a spot of his
    /// own near her, biased to where she is heading (ahead, beside or behind, clear of the others' spots and
    /// of interaction points), and a gait: walk, jog, or a stop to look round. Too far behind, he runs to
    /// catch up. Plain logic with no Unity objects, so the same code can be simulated in the editor;
    /// <see cref="CompanionFollower"/> turns it into NavMesh moves.
    /// </summary>
    public sealed class PartyStroll
    {
        /// <summary>Each companion's way of walking.</summary>
        public enum Temper
        {
            /// <summary>Taken from the companion's name.</summary>
            Auto,
            /// <summary>The Tin Woodman: close by, at an even walk, the odd pause.</summary>
            Steady,
            /// <summary>The Scarecrow: light-footed, roams wide, often ahead, jogs about.</summary>
            Roamer,
            /// <summary>The Lion: drops behind, stops a lot, then trots up all at once.</summary>
            Laggard,
            /// <summary>Toto: everywhere at once, short dashes and short sniffs.</summary>
            Lively,
        }

        public enum Gait { Walk, Jog, Run, Pause }

        struct Profile
        {
            public float Back, Front;          // along her heading (m): how far behind / ahead his spot may be
            public float SideMin, SideMax;     // to her left or right (m)
            public float RetargetMin, RetargetMax;
            public float JogChance, PauseChance, PauseMin, PauseMax;
            public float Walk;                 // his own easy walk (m/s); never slower than hers when she walks
            public float Lag;                  // farther than this from her and he runs
            public float Ahead;                // how much he likes spots ahead of her (score per metre)
            public float SideSwitch;           // chance a new spot is on her other side (crossing her path)
            public float MaxRun, CatchRun;     // his top running speed, and the short burst when catching up (m/s)
        }

        // The user, 2026-10-30: "not too far from her, at most about 3.5 times Dorothy's height" (1.48 m): every
        // spot within 1.5-5 m of her. Toto "should run at a normal speed": 3.5 m/s, 4.5 for a short catch-up.
        static Profile For(Temper temper) => temper switch
        {
            Temper.Steady => new Profile { Back = -4f, Front = 2.5f, SideMin = 1.5f, SideMax = 3.5f, RetargetMin = 5f, RetargetMax = 8f,
                JogChance = 0.08f, PauseChance = 0.22f, PauseMin = 1.5f, PauseMax = 3.5f, Walk = 1.3f, Ahead = 0f, SideSwitch = 0.15f, MaxRun = 99f, CatchRun = 99f },
            Temper.Roamer => new Profile { Back = -3f, Front = 4.5f, SideMin = 1.5f, SideMax = 4.5f, RetargetMin = 2.5f, RetargetMax = 5f,
                JogChance = 0.45f, PauseChance = 0.25f, PauseMin = 1f, PauseMax = 3f, Walk = 1.5f, Ahead = 0.25f, SideSwitch = 0.35f, MaxRun = 99f, CatchRun = 99f },
            Temper.Laggard => new Profile { Back = -4.8f, Front = 1.5f, SideMin = 1.5f, SideMax = 4f, RetargetMin = 4f, RetargetMax = 8f,
                JogChance = 0.12f, PauseChance = 0.45f, PauseMin = 2f, PauseMax = 5f, Walk = 1.35f, Ahead = -0.1f, SideSwitch = 0.15f, MaxRun = 99f, CatchRun = 99f },
            Temper.Lively => new Profile { Back = -2.5f, Front = 4.5f, SideMin = 1f, SideMax = 4.5f, RetargetMin = 1.5f, RetargetMax = 3.5f,
                JogChance = 0.6f, PauseChance = 0.25f, PauseMin = 0.8f, PauseMax = 2f, Walk = 1.5f, Ahead = 0.25f, SideSwitch = 0.35f, MaxRun = 3.5f, CatchRun = 4.5f },
            _ => new Profile { Back = -3.5f, Front = 3f, SideMin = 1.5f, SideMax = 3.5f, RetargetMin = 4f, RetargetMax = 7f,
                JogChance = 0.2f, PauseChance = 0.25f, PauseMin = 1.5f, PauseMax = 3f, Walk = 1.4f, Ahead = 0.05f, SideSwitch = 0.2f, MaxRun = 99f, CatchRun = 99f },
        };

        /// <summary>The temper a companion's name suggests (Toto, Scarecrow, TinWoodman/TinMan, Lion).</summary>
        public static Temper FromName(string name)
        {
            name = name.ToLowerInvariant();
            if (name.Contains("toto"))
                return Temper.Lively;
            if (name.Contains("scarecrow"))
                return Temper.Roamer;
            if (name.Contains("tin"))
                return Temper.Steady;
            if (name.Contains("lion"))
                return Temper.Laggard;
            return Temper.Steady;
        }

        /// <summary>Never nearer to her than this (m): she keeps room to turn and the camera stays clear.</summary>
        public const float k_Personal = 1.5f;
        /// <summary>No spot farther from her than this (m).</summary>
        public const float k_Reach = 5f;
        /// <summary>Farther than this (m, full spread) he stops dawdling and jogs back towards her.</summary>
        public const float k_Drift = 5.5f;
        /// <summary>Farther than this (m, full spread) he runs.</summary>
        public const float k_Lag = 8f;
        /// <summary>Two companions' spots stay this far apart (m).</summary>
        const float k_Apart = 2f;
        /// <summary>Interaction points and doors keep this much room round them (m).</summary>
        public const float k_KeepClear = 1.8f;

        readonly Profile m_Profile;
        readonly System.Random m_Random;
        Vector2 m_Offset;           // his spot: x to her right, y along her heading
        float m_NextPick;
        float m_PauseUntil;
        float m_SteppedOut = -10f;
        bool m_Catching;
        Gait m_Chosen = Gait.Walk;

        public PartyStroll(Temper temper, int seed)
        {
            m_Profile = For(temper);
            m_Random = new System.Random(seed);
            m_Offset = new Vector2(Sign() * Range(m_Profile.SideMin, m_Profile.SideMax), Range(m_Profile.Back, 0f));
        }

        /// <summary>Where his spot is now (world, before it is put on the walkable ground).</summary>
        public Vector3 Goal { get; private set; }
        public Gait Current { get; private set; } = Gait.Walk;
        /// <summary>His spot as an offset from her: x to her right, y along her heading.</summary>
        public Vector2 Offset => m_Offset;
        /// <summary>His top running speed (m/s; 99 = whatever his own run is).</summary>
        public float MaxRun => m_Profile.MaxRun;
        /// <summary>His fastest, for a short catch-up (m/s; 99 = no limit of his own).</summary>
        public float CatchRun => m_Profile.CatchRun;
        /// <summary>How fast he should go now (m/s), from his gait; <paramref name="run"/> is his full run.</summary>
        public float Speed(float herSpeed, float run)
        {
            run = Mathf.Min(run, m_Profile.MaxRun);
            // A touch quicker than her while she walks, or nobody behind could ever pass her.
            float walk = herSpeed > 0.4f ? Mathf.Max(m_Profile.Walk, herSpeed + 0.35f) : m_Profile.Walk;
            float jog = Mathf.Max(Mathf.Lerp(walk, run, 0.45f), herSpeed * 1.3f);
            float speed = Current switch
            {
                Gait.Pause => 0f,
                Gait.Jog => Mathf.Max(Mathf.Min(jog, run), herSpeed * 1.12f),   // never stuck at her heels when she runs
                Gait.Run => Mathf.Min(Mathf.Max(run, herSpeed * 1.15f), Mathf.Max(run, m_Profile.CatchRun)),   // catching up: gaining on her
                _ => Mathf.Min(walk, run),
            };
            // Toto never past his burst, however fast she goes; the others have no limit of their own.
            return Mathf.Min(speed, Mathf.Max(run, m_Profile.CatchRun));
        }

        /// <summary>
        /// One step of his thinking. <paramref name="her"/>/<paramref name="heading"/>: where she is and which
        /// way she goes (flat, unit); <paramref name="herSpeed"/> m/s; <paramref name="self"/> where he is;
        /// <paramref name="others"/> the other companions' spots; <paramref name="keepClear"/> interaction
        /// points; <paramref name="walkable"/> whether a spot can be stood on (null: everywhere);
        /// <paramref name="spread"/> 0..1 shrinks the circle (1 = full; tight places want less).
        /// </summary>
        public void Tick(float time, Vector3 her, Vector3 heading, float herSpeed, Vector3 self,
            IReadOnlyList<Vector3> others, IReadOnlyList<Vector3> keepClear, Func<Vector3, bool> walkable, float spread)
        {
            float distance = Flat(self - her).magnitude;
            float lag = Mathf.Lerp(4.5f, k_Lag, spread);
            float drift = Mathf.Lerp(3.5f, k_Drift, spread);

            // Too far behind: drop everything and run to a spot near her (a step behind or beside).
            if (!m_Catching && distance > lag)
            {
                m_Catching = true;
                m_PauseUntil = 0f;
                m_Offset = new Vector2(Sign() * Range(1.6f, 3f), Range(-2.5f, 0.5f));
            }
            else if (m_Catching && distance < lag * 0.5f)
            {
                m_Catching = false;
                m_NextPick = time;              // a fresh spot and gait now he is back
            }

            bool moving = herSpeed > 0.4f;
            // Never left standing at her elbow (she walked up to him, or stopped beside him): step out now.
            // (Walking past her on the way to a spot farther off is fine.)
            // One fresh spot, then he goes to it (re-picking every tick would leave him jittering on the spot).
            if (!m_Catching && distance < k_Personal && (!moving || time < m_PauseUntil) && time - m_SteppedOut > 2f)
            {
                m_SteppedOut = time;
                m_PauseUntil = 0f;
                m_NextPick = time;
            }
            if (!m_Catching && time >= m_NextPick)
                Pick(time, her, heading, self, moving, distance >= k_Personal && distance < drift, others, keepClear, walkable, spread);
            // Drifted too far: no more dawdling, back towards her at a jog.
            if (!m_Catching && distance > drift)
                m_PauseUntil = 0f;

            Goal = Place(her, heading, m_Offset);
            if (m_Catching)
                Current = Gait.Run;
            else if (time < m_PauseUntil)
                Current = Gait.Pause;
            else
            {
                // A spot that ran away from him (she walks on) is jogged to, whatever he chose.
                float toGoal = Flat(Goal - self).magnitude;
                Current = toGoal > 5f || distance > drift ? Gait.Jog : m_Chosen;
                if (!moving && toGoal < 0.5f)
                    Current = Gait.Pause;
            }
        }

        void Pick(float time, Vector3 her, Vector3 heading, Vector3 self, bool moving, bool mayPause, IReadOnlyList<Vector3> others,
            IReadOnlyList<Vector3> keepClear, Func<Vector3, bool> walkable, float spread)
        {
            m_NextPick = time + Range(m_Profile.RetargetMin, m_Profile.RetargetMax);
            float roll = (float)m_Random.NextDouble();
            if (mayPause && roll < m_Profile.PauseChance)
            {
                m_Chosen = Gait.Walk;
                m_PauseUntil = time + Range(m_Profile.PauseMin, m_Profile.PauseMax);
                m_NextPick = Mathf.Max(m_NextPick, m_PauseUntil + 0.5f);
                return;                         // stays where he is, looking round; she may walk on
            }
            m_Chosen = roll < m_Profile.PauseChance + m_Profile.JogChance ? Gait.Jog : Gait.Walk;

            // A handful of candidate spots; the one clearest of the others and of interaction points wins.
            float bestScore = float.NegativeInfinity;
            var best = m_Offset;
            for (int i = 0; i < 8; i++)
            {
                Vector2 offset;
                if (moving)
                {
                    // Mostly on his own side of her: crossing her path is the exception.
                    float side = Mathf.Sign(m_Offset.x == 0f ? Sign() : m_Offset.x);
                    if (m_Random.NextDouble() < m_Profile.SideSwitch)
                        side = -side;
                    offset = new Vector2(side * Range(m_Profile.SideMin, m_Profile.SideMax), Range(m_Profile.Back, m_Profile.Front)) * Mathf.Lerp(0.45f, 1f, spread);
                }
                else
                {
                    // She has stopped: a loose ring round her, the restless ones farther out.
                    float angle = Range(0f, Mathf.PI * 2f);
                    float radius = Range(k_Personal + 0.6f, Mathf.Max(k_Personal + 1f, m_Profile.SideMax)) * Mathf.Lerp(0.6f, 1f, spread);
                    offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                }
                if (offset.magnitude < k_Personal)
                    offset = offset.normalized * k_Personal;
                if (offset.magnitude > k_Reach * Mathf.Lerp(0.6f, 1f, spread))
                    offset = offset.normalized * k_Reach * Mathf.Lerp(0.6f, 1f, spread);
                var spot = Place(her, heading, offset);
                if (walkable != null && !walkable(spot))
                    continue;
                float score = Range(0f, 0.6f);
                bool blocked = false;
                if (keepClear != null)
                    foreach (var point in keepClear)
                        if (Flat(point - spot).magnitude < k_KeepClear)
                            blocked = true;
                if (blocked)
                    continue;
                if (others != null)
                    foreach (var other in others)
                    {
                        float apart = Flat(other - spot).magnitude;
                        if (apart < k_Apart)
                            score -= (k_Apart - apart) * 3f;
                    }
                // Not a walk right through her to get there, nor a long trip round her.
                if (DistanceToSegment(her, self, spot) < k_Personal * 0.75f)
                    score -= 2.5f;
                score -= Flat(spot - self).magnitude * 0.12f;
                // A real change of place, not a shuffle on the spot; the restless ones like to be in front.
                score += Mathf.Min((offset - m_Offset).magnitude, 4f) * 0.25f;
                if (moving)
                    score += offset.y * m_Profile.Ahead;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = offset;
                }
            }
            m_Offset = best;
        }

        /// <summary>Half the angle of the wedge ahead of her in which a companion has to make way (degrees).</summary>
        public const float k_WayCone = 40f;
        /// <summary>How close (m) she may come, walking, before he makes way; she sees 0.35 s further ahead when she runs.</summary>
        public const float k_WayNear = 1.5f;
        /// <summary>How far (m) to the side of her line he steps.</summary>
        public const float k_WaySide = 1.8f;

        /// <summary>
        /// She walks into companions (they do not collide, so they never block a door), so a companion in her
        /// way steps aside instead (the user, 2026-10-30: "when Dorothy walks towards Toto he gets stuck in her
        /// legs"). True when he is in the wedge ahead of her and close enough for her to walk into soon;
        /// <paramref name="aside"/> is where he goes: level with where he is along her line, 1.8 m off it on
        /// the side he is already on; <paramref name="speed"/> a jog that beats her to it.
        /// </summary>
        public static bool MakeWay(Vector3 her, Vector3 herVelocity, Vector3 self, out Vector3 aside, out float speed)
        {
            aside = self;
            speed = 0f;
            var velocity = Flat(herVelocity);
            float herSpeed = velocity.magnitude;
            if (herSpeed < 0.3f)
                return false;
            var heading = velocity / herSpeed;
            var toHim = Flat(self - her);
            float distance = toHim.magnitude;
            if (distance > k_WayNear + herSpeed * 0.35f)
                return false;
            if (distance > 0.05f && Vector3.Angle(heading, toHim) > k_WayCone)
                return false;
            var right = Vector3.Cross(Vector3.up, heading);
            float across = Vector3.Dot(toHim, right);
            float side = Mathf.Abs(across) > 0.05f ? Mathf.Sign(across) : 1f;
            float along = Mathf.Max(Vector3.Dot(toHim, heading), 0f);
            aside = her + heading * along + right * side * k_WaySide;
            aside.y = self.y;
            speed = Mathf.Max(2.5f, herSpeed * 0.8f);
            return true;
        }

        static Vector3 Place(Vector3 her, Vector3 heading, Vector2 offset)
        {
            var right = Vector3.Cross(Vector3.up, heading);
            return her + right * offset.x + heading * offset.y;
        }

        static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = Flat(b - a);
            float t = ab.sqrMagnitude > 1e-4f ? Mathf.Clamp01(Vector3.Dot(Flat(p - a), ab) / ab.sqrMagnitude) : 0f;
            return Flat(p - (a + ab * t)).magnitude;
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        float Range(float min, float max) => min + (float)m_Random.NextDouble() * (max - min);
        float Sign() => m_Random.NextDouble() < 0.5 ? -1f : 1f;
    }
}
