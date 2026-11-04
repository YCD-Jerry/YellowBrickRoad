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
    /// catch up. Plain logic with no Unity objects, so the same code can be simulated in the editor
    /// (CompanionChecks); <see cref="CompanionFollower"/> turns it into NavMesh moves.
    /// Spots are checked as Naughty Dog's buddies check theirs (Uncharted 4, after The Last of Us; notes in
    /// SourceArt/reference/companion_follow.md): a straight walk from her to the spot must be clear, and so must the
    /// next couple of metres from it along her way, so a spot is never behind a house she has walked past; and
    /// his spot moves with her, so it is pulled back to the last clear point on that line all the time.
    /// While she walks a road he walks it with her instead (<see cref="TickRoad"/>; N-14, the user, 2026-11-03: "just go
    /// forward together with Dorothy, roughly on the road too", the odd stop or turn being fine): a place of his own in
    /// the party, at her pace, measured along the road.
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
            public float Body;                 // his body as a circle on the ground (m), for never overlapping her
        }

        // The user, 2026-10-30: "not too far from her, at most about 3.5 times Dorothy's height" (1.48 m): every
        // spot within 1.5-5 m of her. Toto "should run at a normal speed": 3.5 m/s, 4.5 for a short catch-up.
        static Profile For(Temper temper) => temper switch
        {
            Temper.Steady => new Profile { Back = -4f, Front = 2.5f, SideMin = 1.5f, SideMax = 3.5f, RetargetMin = 5f, RetargetMax = 8f,
                JogChance = 0.08f, PauseChance = 0.22f, PauseMin = 1.5f, PauseMax = 3.5f, Walk = 1.3f, Ahead = 0f, SideSwitch = 0.15f, MaxRun = 99f, CatchRun = 99f, Body = 0.32f },
            Temper.Roamer => new Profile { Back = -3f, Front = 4.5f, SideMin = 1.5f, SideMax = 4.5f, RetargetMin = 2.5f, RetargetMax = 5f,
                JogChance = 0.45f, PauseChance = 0.25f, PauseMin = 1f, PauseMax = 3f, Walk = 1.5f, Ahead = 0.25f, SideSwitch = 0.35f, MaxRun = 99f, CatchRun = 99f, Body = 0.33f },
            Temper.Laggard => new Profile { Back = -4.8f, Front = 1.5f, SideMin = 1.5f, SideMax = 4f, RetargetMin = 4f, RetargetMax = 8f,
                JogChance = 0.12f, PauseChance = 0.45f, PauseMin = 2f, PauseMax = 5f, Walk = 1.35f, Ahead = -0.1f, SideSwitch = 0.15f, MaxRun = 99f, CatchRun = 99f, Body = 0.9f },
            Temper.Lively => new Profile { Back = -2.5f, Front = 4.5f, SideMin = 1f, SideMax = 4.5f, RetargetMin = 1.5f, RetargetMax = 3.5f,
                JogChance = 0.6f, PauseChance = 0.25f, PauseMin = 0.8f, PauseMax = 2f, Walk = 1.5f, Ahead = 0.25f, SideSwitch = 0.35f, MaxRun = 3.5f, CatchRun = 4.5f, Body = 0.33f },
            _ => new Profile { Back = -3.5f, Front = 3f, SideMin = 1.5f, SideMax = 3.5f, RetargetMin = 4f, RetargetMax = 7f,
                JogChance = 0.2f, PauseChance = 0.25f, PauseMin = 1.5f, PauseMax = 3f, Walk = 1.4f, Ahead = 0.05f, SideSwitch = 0.2f, MaxRun = 99f, CatchRun = 99f, Body = 0.35f },
        };

        /// <summary>The temper a companion's name suggests (Toto, Scarecrow, TinWoodman/TinMan, Lion).</summary>
        /// <summary>Toto, the Scarecrow, the Tin Woodman or the Lion, by name.</summary>
        public static bool IsCompanionName(string name)
        {
            name = name.ToLowerInvariant();
            return name.Contains("toto") || name.Contains("scarecrow") || name.Contains("tin") || name.Contains("lion");
        }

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
        /// <summary>A straight walk that stops this short of a spot (m) still counts as reaching it.</summary>
        const float k_ClearSlack = 0.25f;
        /// <summary>A spot pulled in from a wall stops this far short of it (m).</summary>
        const float k_WallStep = 0.3f;
        /// <summary>Where he goes when there is no room beside her (m behind her).</summary>
        const float k_Trail = 2.6f;
        /// <summary>A spot needs this much clear ground beyond it, along her way (m).</summary>
        const float k_RoomAhead = 2.5f;
        /// <summary>How much he likes a spot the player can see (score).</summary>
        const float k_InViewBonus = 0.8f;

        readonly Profile m_Profile;
        readonly System.Random m_Random;
        Vector2 m_Offset;           // his spot: x to her right, y along her heading
        float m_NextPick;
        float m_PauseUntil;
        float m_SteppedOut = -10f;
        bool m_Catching;
        Gait m_Chosen = Gait.Walk;
        readonly RoadPlace m_RoadPlace;
        float m_RoadAhead, m_RoadGap, m_RoadSide = 1f, m_RoadNext, m_RoadPauseUntil, m_RoadHerSpeed, m_RoadHisAlong;
        int m_RoadTravel;
        bool m_RoadCatching;

        public PartyStroll(Temper temper, int seed)
        {
            m_Profile = For(temper);
            m_RoadPlace = RoadPlaceFor(temper);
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
        /// <summary>A fresh spot at the next tick (he has been out of her sight too long).</summary>
        public void PickSoon(float time)
        {
            m_NextPick = Mathf.Min(m_NextPick, time);
            m_RoadNext = Mathf.Min(m_RoadNext, time);
        }
        /// <summary>His body as a circle on the ground (m): Toto 0.33 (0.72 x 0.35 m), the Lion 0.9.</summary>
        public float Body => m_Profile.Body;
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
        /// points; <paramref name="clearLine"/> how far a straight walk gets from the first point to the second (null: all
        /// the way); <paramref name="inView"/> whether the player's camera sees a spot (null: don't care);
        /// <paramref name="spread"/> 0..1 shrinks the circle (1 = full; tight places want less).
        /// </summary>
        public void Tick(float time, Vector3 her, Vector3 heading, float herSpeed, Vector3 self,
            IReadOnlyList<Vector3> others, IReadOnlyList<Vector3> keepClear, Func<Vector3, Vector3, Vector3> clearLine, Func<Vector3, bool> inView, float spread)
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
                Pick(time, her, heading, self, moving, distance >= k_Personal && distance < drift, others, keepClear, clearLine, inView, spread);
            // Drifted too far: no more dawdling, back towards her at a jog.
            if (!m_Catching && distance > drift)
                m_PauseUntil = 0f;

            // Never standing about on a door or an interaction point, wherever her walking has carried his spot.
            if (time < m_PauseUntil && Within(self, keepClear, k_KeepClear - 0.3f))
                m_PauseUntil = 0f;
            Goal = OffPoints(Clear(her, heading, Place(her, heading, m_Offset), clearLine), keepClear);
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

        /// <summary>Where each keeps to on the road: how far ahead of her (m; less than 0 is behind), how far to her side (m).</summary>
        struct RoadPlace
        {
            public float AheadMin, AheadMax, GapMin, GapMax, RetargetMin, RetargetMax, PauseChance;
        }

        // Toto trots a little in front; the Scarecrow at her side; the Tin Woodman at her other shoulder, a step back; the
        // Lion, whose body is 1.8 m across, behind where he leaves her room.
        static RoadPlace RoadPlaceFor(Temper temper) => temper switch
        {
            Temper.Lively => new RoadPlace { AheadMin = 1.2f, AheadMax = 3f, GapMin = 0.6f, GapMax = 1.1f, RetargetMin = 4f, RetargetMax = 7f, PauseChance = 0.12f },
            Temper.Roamer => new RoadPlace { AheadMin = 0.2f, AheadMax = 1.8f, GapMin = 1.2f, GapMax = 1.5f, RetargetMin = 7f, RetargetMax = 12f, PauseChance = 0.1f },
            Temper.Laggard => new RoadPlace { AheadMin = -3.6f, AheadMax = -2.6f, GapMin = 0.5f, GapMax = 1f, RetargetMin = 8f, RetargetMax = 14f, PauseChance = 0.1f },
            _ => new RoadPlace { AheadMin = -1.8f, AheadMax = -0.5f, GapMin = 1.2f, GapMax = 1.5f, RetargetMin = 8f, RetargetMax = 14f, PauseChance = 0.08f },
        };

        const float k_RoadPauseMin = 0.8f, k_RoadPauseMax = 1.6f;
        /// <summary>He may walk this far off the bricks' edge (m).</summary>
        const float k_RoadOver = 0.25f;
        /// <summary>The fastest he makes up ground on his place at a walk (m/s over her speed), and the slowest he lets it go (as a part of her speed).</summary>
        const float k_RoadGain = 1.6f, k_RoadEase = 0.45f;

        /// <summary>His place on the road: metres along it from its start.</summary>
        public float RoadAlong { get; private set; }
        /// <summary>His place on the road: metres off its middle, to the road's right.</summary>
        public float RoadAcross { get; private set; }

        /// <summary>His spot now, in the world, when the follower worked it out from the road (the others keep clear of it).</summary>
        public void SetGoal(Vector3 goal) => Goal = goal;

        /// <summary>A spot moved straight out of any interaction point's room.</summary>
        public static Vector3 KeepOffPoints(Vector3 spot, IReadOnlyList<Vector3> points) => OffPoints(spot, points);

        /// <summary>
        /// One step of his thinking while she walks a road. All in the road's own metres: <paramref name="herAlong"/> and
        /// <paramref name="hisAlong"/> along it, <paramref name="herAcross"/> off its middle; <paramref name="travel"/> +1 or -1,
        /// the way she goes along it; <paramref name="distance"/> how far he is from her.
        /// </summary>
        public void TickRoad(float time, float herAlong, float herAcross, int travel, float herSpeed, float hisAlong, float distance, float halfWidth)
        {
            bool moving = herSpeed > 0.4f;
            if (m_RoadTravel == 0)
            {
                PickRoadPlace(time);
                m_RoadSide = Sign();
            }
            else if (m_RoadTravel != travel)
                m_RoadAhead = -m_RoadAhead;     // she turned round: whoever was behind her is in front now, nobody runs through her
            m_RoadTravel = travel;

            if (!m_RoadCatching && distance > k_Lag)
            {
                m_RoadCatching = true;
                m_RoadPauseUntil = 0f;
            }
            else if (m_RoadCatching && distance < k_Lag * 0.5f)
                m_RoadCatching = false;

            if (time >= m_RoadNext && !m_RoadCatching)
            {
                // The odd stop to look round, only while she is walking; a run is nobody's moment to dawdle.
                if (moving && herSpeed < 2f && distance < k_Drift && m_Random.NextDouble() < m_RoadPlace.PauseChance)
                    m_RoadPauseUntil = time + Range(k_RoadPauseMin, k_RoadPauseMax);
                PickRoadPlace(time);
            }

            // To her side, on the road: the side with room for it.
            float edge = halfWidth + k_RoadOver;
            float across = Mathf.Clamp(herAcross + m_RoadSide * m_RoadGap, -edge, edge);
            if (Mathf.Abs(across - herAcross) < m_RoadGap * 0.7f)
            {
                m_RoadSide = -m_RoadSide;
                across = Mathf.Clamp(herAcross + m_RoadSide * m_RoadGap, -edge, edge);
            }
            RoadAcross = across;
            RoadAlong = herAlong + travel * m_RoadAhead;
            m_RoadHerSpeed = herSpeed;
            m_RoadHisAlong = hisAlong;

            if (m_RoadCatching)
                Current = Gait.Run;
            else if (time < m_RoadPauseUntil || (!moving && distance < k_Drift))
                Current = Gait.Pause;
            else
                Current = Gait.Walk;
        }

        void PickRoadPlace(float time)
        {
            m_RoadNext = Mathf.Max(time, m_RoadPauseUntil) + Range(m_RoadPlace.RetargetMin, m_RoadPlace.RetargetMax);
            m_RoadAhead = Range(m_RoadPlace.AheadMin, m_RoadPlace.AheadMax);
            m_RoadGap = Range(m_RoadPlace.GapMin, m_RoadPlace.GapMax);
        }

        /// <summary>His speed on the road (m/s): hers, a little more to make up ground on his place, a little less if he is past it.</summary>
        public float RoadSpeedNow(float run)
        {
            float top = Mathf.Max(Mathf.Min(run, m_Profile.MaxRun), m_Profile.CatchRun < 99f ? m_Profile.CatchRun : run);
            if (Current == Gait.Pause)
                return 0f;
            if (Current == Gait.Run)
                return Mathf.Min(Mathf.Max(run, m_RoadHerSpeed * 1.15f), top);
            float behind = (RoadAlong - m_RoadHisAlong) * m_RoadTravel;
            return Mathf.Clamp(m_RoadHerSpeed + Mathf.Clamp(behind * 0.7f, -m_RoadHerSpeed * k_RoadEase, k_RoadGain), 0.6f, top);
        }

        static bool Within(Vector3 spot, IReadOnlyList<Vector3> points, float distance)
        {
            if (points != null)
                foreach (var point in points)
                    if (Flat(point - spot).magnitude < distance)
                        return true;
            return false;
        }

        /// <summary>The spot, moved straight out of any interaction point's room.</summary>
        static Vector3 OffPoints(Vector3 spot, IReadOnlyList<Vector3> points)
        {
            if (points != null)
                foreach (var point in points)
                {
                    var away = Flat(spot - point);
                    float distance = away.magnitude;
                    if (distance < k_KeepClear)
                        spot += (distance > 0.01f ? away / distance : Vector3.right) * (k_KeepClear - distance);
                }
            return spot;
        }

        /// <summary>
        /// A spot she can walk straight to: the spot, or the last clear point on the way to it, a step short of the
        /// wall; if that is at her elbow, a little behind her instead.
        /// </summary>
        static Vector3 Clear(Vector3 her, Vector3 heading, Vector3 spot, Func<Vector3, Vector3, Vector3> clearLine)
        {
            if (clearLine == null)
                return spot;
            var reached = clearLine(her, spot);
            if (Flat(reached - spot).magnitude < k_ClearSlack)
                return spot;
            var back = Flat(her - reached);
            float left = back.magnitude;
            if (left - k_WallStep >= k_Personal)
                return reached + back / left * k_WallStep;
            var behind = clearLine(her, her - heading * k_Trail);
            return Flat(behind - her).magnitude > left ? behind : reached;
        }

        void Pick(float time, Vector3 her, Vector3 heading, Vector3 self, bool moving, bool mayPause, IReadOnlyList<Vector3> others,
            IReadOnlyList<Vector3> keepClear, Func<Vector3, Vector3, Vector3> clearLine, Func<Vector3, bool> inView, float spread)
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
                if (clearLine != null)
                {
                    // From her to the spot, and on from it the way she is going: a spot with a wall just past it
                    // would be behind that wall a moment after she walks on.
                    if (Flat(clearLine(her, spot) - spot).magnitude > k_ClearSlack)
                        continue;
                    if (moving && Flat(clearLine(spot, spot + heading * k_RoomAhead) - spot).magnitude < k_RoomAhead * 0.7f)
                        continue;
                }
                float score = Range(0f, 0.6f);
                if (inView != null && inView(spot))
                    score += k_InViewBonus;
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

        /// <summary>Dorothy's body with her skirt, as a circle on the ground (m; the skirt is 0.61 x 0.79 m at rest, it flares walking).</summary>
        public const float k_HerBody = 0.38f;

        /// <summary>
        /// Where he has to be so that his circle and hers do not overlap: unchanged if they don't, else pushed
        /// straight out from her centre to touching (ahead of her: carried along her way; beside her: half a
        /// step aside). Right on her centre he goes the way she is walking, or to her right if she stands.
        /// </summary>
        public static Vector3 Separate(Vector3 her, Vector3 self, float need, Vector3 herVelocity)
        {
            var rel = Flat(self - her);
            float distance = rel.magnitude;
            if (distance >= need)
                return self;
            Vector3 away;
            if (distance > 0.01f)
                away = rel / distance;
            else
            {
                var v = Flat(herVelocity);
                away = v.sqrMagnitude > 0.01f ? v.normalized : Vector3.right;
            }
            var corrected = her + away * need;
            corrected.y = self.y;
            return corrected;
        }

        /// <summary>A destination moved out of her circle now and of where she will be in 0.3 s.</summary>
        public static Vector3 KeepOut(Vector3 point, Vector3 her, Vector3 herVelocity, float need)
        {
            point = Separate(her, point, need, herVelocity);
            var ahead = her + Flat(herVelocity) * 0.3f;
            return Separate(ahead, point, need, herVelocity);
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
