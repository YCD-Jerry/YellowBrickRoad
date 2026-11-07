using System;
using UnityEngine;

namespace YBR.Narrative
{
    /// <summary>
    /// The three jobs the Witch sets (book XII: the pots and kettles, the floor, the fire; N-168), redone to Among Us's standard (N-228, docs/briefs/ch7-chores-n228.md):
    /// one verb each, big forgiving targets, 5 to 15 s, a change you can see and hear at every step, nothing to fail. Rules only, in fixed steps, so a bot can play
    /// them in the editor; Ch7ChorePanel draws them. Pointer is 0-1 across the picture. A job left half done keeps what was done (the director keeps the object).
    /// </summary>
    public abstract class Ch7Chore
    {
        public float Progress { get; protected set; }
        public bool Done => Progress >= 1f;

        /// <summary>The beads under the job: how many, and how many are lit.</summary>
        public abstract int Steps { get; }
        public abstract int StepsDone { get; }

        /// <summary>A sound by its code, and how loud.</summary>
        public event Action<string, float> Sounded;
        protected void Sound(string key, float volume) => Sounded?.Invoke(key, volume);

        public abstract void Tick(float dt, Vector2 pointer, bool held, bool pressed);

        /// <summary>
        /// A critically damped spring toward <paramref name="target"/> (no overshoot, settles in about 4 τ): what is held follows the hand a beat behind. Solved
        /// exactly over the step, so it is steady at any frame time (the step-by-step version blew up to NaN whenever a frame was longer than τ).
        /// </summary>
        public static Vector2 Spring(Vector2 at, ref Vector2 velocity, Vector2 target, float tau, float dt)
        {
            float w = 1f / tau;
            var x = at - target;
            float e = Mathf.Exp(-w * dt);
            var tmp = (velocity + w * x) * dt;
            velocity = (velocity - w * tmp) * e;
            return target + (x + tmp) * e;
        }

        /// <summary>Whether both parts are ordinary numbers (not NaN, not infinite).</summary>
        public static bool Finite(Vector2 v) => float.IsFinite(v.x) && float.IsFinite(v.y);
    }

    /// <summary>
    /// Scrub the pot: six burnt patches on it; hold and rub, each comes off under the cloth as far as it moves. A patch nearly gone is gone at once, with a glint and a
    /// chime and a bead; nobody hunts for the last pixels. Mouse button or F. Where the metal is comes from the clean picture's alpha (N-194).
    /// </summary>
    public class Ch7Scrub : Ch7Chore
    {
        public const int W = 192, H = 120, Patches = 6;
        // The brush is soft (commander's review: hard-edged strokes left steps and stripes): most at its middle, nothing at its edge.
        const float k_Brush = 0.085f, k_Rub = 2.6f, k_GoneBelow = 0.14f;

        /// <summary>The patches' middles and sizes (0-1 over the picture; v squeezed by the picture's shape), on the pot's belly.</summary>
        public static readonly Vector3[] PatchAt =
        {
            new(0.36f, 0.45f, 0.07f), new(0.53f, 0.42f, 0.058f), new(0.66f, 0.4f, 0.062f),
            new(0.44f, 0.3f, 0.062f), new(0.6f, 0.25f, 0.058f), new(0.31f, 0.28f, 0.048f),
        };

        public readonly float[] Grime = new float[W * H];
        readonly int[] m_Owner = new int[W * H];
        readonly float[] m_Whole = new float[Patches];
        public readonly bool[] Clean = new bool[Patches];
        /// <summary>Seconds since each patch came clean (for its glint); negative while it is dirty.</summary>
        public readonly float[] Since = { -1f, -1f, -1f, -1f, -1f, -1f };
        readonly Func<float, float, bool> m_Metal;
        Vector2 m_Last;
        bool m_Known, m_Touched;
        float m_NextRub;
        int m_Cleaned;

        /// <summary>Not rubbed yet: its patches can still be reshaped to the decals (<see cref="Reshape"/>).</summary>
        public bool Fresh => !m_Touched;

        public override int Steps => Patches;
        public override int StepsDone => m_Cleaned;

        /// <summary>The grime at (u, v), 0-1, between the cells as the picture shows it.</summary>
        public float GrimeAt(float u, float v) => GrimeAt(u, v, Grime);

        /// <summary>The same, read from another field of the same size (a copy of the grime as it was, say).</summary>
        public static float GrimeAt(float u, float v, float[] field)
        {
            float fx = Mathf.Clamp(u * W - 0.5f, 0f, W - 1.001f), fy = Mathf.Clamp(v * H - 0.5f, 0f, H - 1.001f);
            int x = (int)fx, y = (int)fy;
            float tx = fx - x, ty = fy - y;
            float a = Mathf.Lerp(field[x + y * W], field[x + 1 + y * W], tx);
            float b = Mathf.Lerp(field[x + (y + 1) * W], field[x + 1 + (y + 1) * W], tx);
            return Mathf.Lerp(a, b, ty);
        }

        /// <summary>Goes up whenever the grime changes, so a drawing of it is redone only then.</summary>
        public int Version { get; private set; }

        // Where the grime has changed since the drawing last asked (0-1 over the picture); everywhere once a patch goes at once.
        Rect m_Changed;
        bool m_AnyChange, m_AllChanged = true;

        /// <summary>Where the grime changed since the last call (the whole picture the first time and when a patch goes), or false if nowhere.</summary>
        public bool TakeChanged(out Rect where)
        {
            where = m_AllChanged ? new Rect(0f, 0f, 1f, 1f) : m_Changed;
            bool any = m_AllChanged || m_AnyChange;
            m_AllChanged = m_AnyChange = false;
            return any;
        }

        void Changed(Vector2 at)
        {
            // The brush's reach about the hand (v wider, as the picture squeezes it), a cell's width more each way for the drawing's blending.
            var reach = new Vector2(k_Brush + 2f / W, k_Brush / 0.625f + 2f / H);
            var rect = Rect.MinMaxRect(at.x - reach.x, at.y - reach.y, at.x + reach.x, at.y + reach.y);
            m_Changed = m_AnyChange ? Rect.MinMaxRect(Mathf.Min(m_Changed.xMin, rect.xMin), Mathf.Min(m_Changed.yMin, rect.yMin), Mathf.Max(m_Changed.xMax, rect.xMax), Mathf.Max(m_Changed.yMax, rect.yMax)) : rect;
            m_AnyChange = true;
        }

        public Ch7Scrub(Func<float, float, bool> metal = null)
        {
            metal ??= (u, v) => true;
            m_Metal = metal;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = x + y * W;
                    m_Owner[i] = -1;
                    float u = (x + 0.5f) / W, v = (y + 0.5f) / H;
                    if (!metal(u, v))
                        continue;
                    for (int p = 0; p < Patches; p++)
                    {
                        // Each patch an uneven blot: its edge wanders with the angle, its middle solid, its rim soft.
                        var c = PatchAt[p];
                        float du = u - c.x, dv = (v - c.y) * 0.625f;
                        float angle = Mathf.Atan2(dv, du);
                        // Char, not cow spots: a ragged edge from noise, a soft rim, a mottled middle.
                        float reach = c.z * (0.9f + 0.35f * Mathf.PerlinNoise(u * 26f + p * 7.3f, v * 26f + p * 3.1f));
                        float k = 1f - Mathf.Sqrt(du * du + dv * dv) / reach;
                        if (k <= 0f)
                            continue;
                        float mottle = Mathf.Lerp(0.5f, 1f, Mathf.PerlinNoise(u * 55f + p * 11f, v * 55f));
                        float g = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k * 1.5f)) * mottle;
                        if (g > Grime[i])
                        {
                            Grime[i] = g;
                            m_Owner[i] = p;
                        }
                    }
                    if (m_Owner[i] >= 0)
                        m_Whole[m_Owner[i]] += Grime[i];
                }
        }

        /// <summary>
        /// N-228 (ART-346): the patches as the stain decals are, so what is rubbed is what is seen: <paramref name="alpha"/> gives patch p's cover at (u, v), 0-1.
        /// Only before the first rub.
        /// </summary>
        public void Reshape(Func<int, float, float, float> alpha)
        {
            if (m_Touched)
                return;
            Array.Clear(m_Whole, 0, Patches);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = x + y * W;
                    m_Owner[i] = -1;
                    Grime[i] = 0f;
                    float u = (x + 0.5f) / W, v = (y + 0.5f) / H;
                    if (!m_Metal(u, v))
                        continue;
                    for (int p = 0; p < Patches; p++)
                    {
                        float g = alpha(p, u, v);
                        if (g > Grime[i])
                        {
                            Grime[i] = g;
                            m_Owner[i] = p;
                        }
                    }
                    if (m_Owner[i] >= 0)
                        m_Whole[m_Owner[i]] += Grime[i];
                }
        }

        public override void Tick(float dt, Vector2 pointer, bool held, bool pressed)
        {
            for (int p = 0; p < Patches; p++)
                if (Clean[p])
                    Since[p] += dt;
            float moved = m_Known ? (pointer - m_Last).magnitude : 0f;
            m_Last = pointer;
            m_Known = true;
            m_NextRub -= dt;
            if (!held || moved <= 0f || Done)
                return;
            float take = Mathf.Min(0.5f, moved * k_Rub);     // at most half a frame: a fast stroke still leaves a soft edge
            var left = new float[Patches];
            bool rubbing = false;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = x + y * W, p = m_Owner[i];
                    if (p < 0 || Grime[i] <= 0f)
                        continue;
                    float du = (x + 0.5f) / W - pointer.x, dv = ((y + 0.5f) / H - pointer.y) * 0.625f;
                    float near = 1f - (du * du + dv * dv) / (k_Brush * k_Brush);
                    if (near > 0f)
                    {
                        Grime[i] = Mathf.Max(0f, Grime[i] - take * near * near);
                        rubbing = true;
                        m_Touched = true;
                    }
                    left[p] += Grime[i];
                }
            for (int p = 0; p < Patches; p++)
            {
                if (Clean[p] || m_Whole[p] <= 0f || left[p] > m_Whole[p] * k_GoneBelow)
                    continue;
                Clean[p] = true;
                Since[p] = 0f;
                m_Cleaned++;
                for (int i = 0; i < Grime.Length; i++)
                    if (m_Owner[i] == p)
                        Grime[i] = 0f;
                Version++;
                m_AllChanged = true;
                Sound("SFX-174_stain_gleam", 0.6f);
            }
            Progress = m_Cleaned / (float)Patches;
            if (rubbing)
            {
                Version++;
                Changed(pointer);
            }
            if (rubbing && m_NextRub <= 0f)
            {
                m_NextRub = 0.34f;
                Sound("SFX-136_cloth_wipe", 0.4f);       // a light wet rub on copper (音效, 2026-11-07)
            }
        }
    }

    /// <summary>
    /// Sweep the floor: four heaps of rubbish (dead leaves, paper, rags, shavings: N-230), pushed with the broom into the dustpan. Hold to put the broom down; a heap
    /// in front of the bristles slides the way the broom goes and keeps sliding a little after; at the pan's mouth it goes in. Mouse button or F.
    /// </summary>
    public class Ch7Sweep : Ch7Chore
    {
        public const int Count = 4;
        const float k_Reach = 0.14f, k_Carry = 0.95f, k_Slide = 0.16f, k_InSeconds = 0.22f;
        /// <summary>Where a heap has to come to go in: in front of the pan's open edge, generous.</summary>
        public static readonly Rect Mouth = new(0.6f, 0.24f, 0.14f, 0.42f);
        /// <summary>The pan, and where the heaps lie in it one after another.</summary>
        public static readonly Vector2 PanAt = new(0.8f, 0.44f);
        static readonly Vector2[] k_InPan = { new(0.78f, 0.38f), new(0.81f, 0.48f), new(0.76f, 0.5f), new(0.8f, 0.4f) };

        public readonly Vector2[] Heap = new Vector2[Count];
        public readonly bool[] Gathered = new bool[Count];
        /// <summary>Seconds since each heap went in (it slides in and shrinks); negative while it is on the floor.</summary>
        public readonly float[] Since = { -1f, -1f, -1f, -1f };
        readonly Vector2[] m_Speed = new Vector2[Count];
        readonly Vector2[] m_From = new Vector2[Count];
        public Vector2 Broom { get; private set; } = new(0.42f, 0.3f);
        public bool Down { get; private set; }
        public float Lean { get; private set; }
        Vector2 m_BroomSpeed;
        float m_NextSwish;
        int m_Gathered;

        public override int Steps => Count;
        public override int StepsDone => m_Gathered;

        public static Vector2 InPan(int order) => k_InPan[order % k_InPan.Length];

        public Ch7Sweep(int seed = 7)
        {
            // Across the left of the floor, never in a corner the broom can't get behind; a little different each day.
            var random = new System.Random(seed);
            var places = new[] { new Vector2(0.15f, 0.75f), new Vector2(0.13f, 0.42f), new Vector2(0.34f, 0.17f), new Vector2(0.39f, 0.6f) };
            for (int i = 0; i < Count; i++)
                Heap[i] = places[i] + new Vector2((float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f) * 0.06f;
        }

        public override void Tick(float dt, Vector2 pointer, bool held, bool pressed)
        {
            var was = Broom;
            Broom = Spring(Broom, ref m_BroomSpeed, pointer, 0.05f, dt);
            if (!Finite(Broom) || !Finite(m_BroomSpeed))
            {
                // Never left lost: back on the hand, at rest.
                Broom = pointer;
                m_BroomSpeed = Vector2.zero;
            }
            Down = held;
            var moved = Broom - was;
            if (!Finite(moved))
                moved = Vector2.zero;
            Lean = Mathf.Lerp(Lean, Mathf.Clamp(moved.x / Mathf.Max(dt, 1e-4f) * 0.6f, -1f, 1f), 1f - Mathf.Exp(-dt / 0.08f));
            if (!float.IsFinite(Lean))
                Lean = 0f;
            m_NextSwish -= dt;
            bool swept = false;
            for (int i = 0; i < Count; i++)
            {
                if (Gathered[i])
                {
                    Since[i] += dt;
                    continue;
                }
                // The bristles carry what is in front of them (only while down); it then slides on and stops.
                // Along the whole way the bristles went this step, not only where they ended (a quick flick, or a long frame, would jump over a heap).
                if (Down && moved.sqrMagnitude > 0f && Near(Heap[i], was, Broom) < k_Reach)
                {
                    m_Speed[i] = Vector2.Lerp(m_Speed[i], moved / Mathf.Max(dt, 1e-4f) * k_Carry, 0.6f);
                    swept = true;
                }
                if (!Finite(m_Speed[i]))
                    m_Speed[i] = Vector2.zero;
                Heap[i] += m_Speed[i] * dt;
                m_Speed[i] *= Mathf.Exp(-dt / k_Slide);
                Heap[i].x = Mathf.Clamp(Heap[i].x, 0.06f, 0.94f);
                Heap[i].y = Mathf.Clamp(Heap[i].y, 0.08f, 0.9f);
                if (Mouth.Contains(Heap[i]))
                {
                    Gathered[i] = true;
                    Since[i] = 0f;
                    m_From[i] = Heap[i];
                    m_Gathered++;
                    Progress = m_Gathered / (float)Count;
                    Sound("SFX-176_ash_into_pan", 0.7f);
                }
            }
            if (Down && moved.magnitude / Mathf.Max(dt, 1e-4f) > 0.35f && m_NextSwish <= 0f)
            {
                m_NextSwish = 0.3f;
                Sound("SFX-175_broom_sweep", swept ? 0.6f : 0.35f);
            }
        }

        /// <summary>How far <paramref name="p"/> is from the segment a-b.</summary>
        static float Near(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float k = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return (p - (a + ab * k)).magnitude;
        }

        /// <summary>Where heap <paramref name="i"/> is drawn: on the floor, or sliding into the pan (its order there <paramref name="order"/>).</summary>
        public Vector2 Shown(int i, int order) => !Gathered[i] ? Heap[i] : Vector2.Lerp(m_From[i], InPan(order), 1f - Mathf.Pow(1f - Mathf.Clamp01(Since[i] / k_InSeconds), 3f));
    }

    /// <summary>
    /// Feed the fire: three logs by the hearth; drag each onto the grate (anywhere over it will do: it settles into its place) and the fire takes, one size bigger
    /// each time; the third makes it roar. Let go elsewhere and the log goes back to the pile. Mouse button or F.
    /// </summary>
    public class Ch7Stoke : Ch7Chore
    {
        public const int Logs = 3;
        public enum State { Pile, Held, Going, Back, Laid }
        const float k_Grab = 0.12f, k_Settle = 0.14f, k_Return = 0.28f;
        /// <summary>The grate, as a place to drop onto: generous, the whole of the hearth's floor.</summary>
        public static readonly Rect Grate = new(0.27f, 0.07f, 0.46f, 0.3f);
        /// <summary>Where each log lies on the grate, and how it is turned (degrees).</summary>
        public static readonly Vector3[] Slot = { new(0.445f, 0.25f, 28f), new(0.565f, 0.25f, -28f), new(0.505f, 0.29f, 2f) };       // crossed, the third on top
        /// <summary>The logs ready in a small pile on the floor, bottom left: two side by side, one on them.</summary>
        public static readonly Vector3[] Ready = { new(0.075f, 0.07f, 3f), new(0.175f, 0.065f, -4f), new(0.125f, 0.15f, 1f) };

        public readonly State[] Is = new State[Logs];
        public readonly Vector2[] At = new Vector2[Logs];
        public readonly float[] Turn = new float[Logs];
        readonly Vector2[] m_Speed = new Vector2[Logs];
        readonly Vector2[] m_From = new Vector2[Logs];
        readonly float[] m_FromTurn = new float[Logs];
        readonly float[] m_T = new float[Logs];
        readonly int[] m_SlotOf = { -1, -1, -1 };
        int m_Held = -1, m_Laid;

        /// <summary>The fire's size, 0 (embers) to 3, easing up after each log; and the roar after the last, 1 falling to 0.</summary>
        public float Fire { get; private set; }
        public float Flare { get; private set; }
        /// <summary>Seconds since the last log took (for its burst of sparks); negative before the first.</summary>
        public float SinceCaught { get; private set; } = -1f;

        public override int Steps => Logs;
        public override int StepsDone => m_Laid;
        public int HeldLog => m_Held;

        public Ch7Stoke(int seed = 11)
        {
            for (int i = 0; i < Logs; i++)
            {
                At[i] = Ready[i];
                Turn[i] = Ready[i].z;
            }
        }

        public override void Tick(float dt, Vector2 pointer, bool held, bool pressed)
        {
            Fire = Mathf.MoveTowards(Fire, m_Laid, dt / 0.6f);
            Flare = Mathf.Max(0f, Flare - dt / 1.2f);
            if (SinceCaught >= 0f)
                SinceCaught += dt;
            // Take the nearest log on the pile under the hand.
            if (pressed && m_Held < 0 && !Done)
            {
                float best = k_Grab * k_Grab;
                for (int i = 0; i < Logs; i++)
                    if (Is[i] == State.Pile && (At[i] - pointer).sqrMagnitude < best)
                    {
                        best = (At[i] - pointer).sqrMagnitude;
                        m_Held = i;
                    }
                if (m_Held >= 0)
                {
                    Is[m_Held] = State.Held;
                    Sound("SFX-03_stick", 0.35f);
                }
            }
            for (int i = 0; i < Logs; i++)
            {
                switch (Is[i])
                {
                    case State.Held:
                        At[i] = Spring(At[i], ref m_Speed[i], pointer, 0.06f, dt);
                        if (!Finite(At[i]) || !Finite(m_Speed[i]))
                        {
                            At[i] = pointer;
                            m_Speed[i] = Vector2.zero;
                        }
                        // It swings a little with the hand, as a log held at one end would.
                        Turn[i] = Mathf.Lerp(Turn[i], Mathf.Clamp(-m_Speed[i].x * 30f, -22f, 22f), 1f - Mathf.Exp(-dt / 0.1f));
                        if (!held)
                        {
                            m_Held = -1;
                            m_From[i] = At[i];
                            m_FromTurn[i] = Turn[i];
                            m_T[i] = 0f;
                            if (Grate.Contains(At[i]))
                            {
                                m_SlotOf[i] = m_Laid + CountGoing();
                                Is[i] = State.Going;
                            }
                            else
                                Is[i] = State.Back;
                        }
                        break;
                    case State.Going:
                    {
                        // Snaps into its place on the grate, quick and soft (ease-out cubic).
                        m_T[i] += dt;
                        float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(m_T[i] / k_Settle), 3f);
                        var slot = Slot[Mathf.Min(m_SlotOf[i], Logs - 1)];
                        At[i] = Vector2.Lerp(m_From[i], slot, k);
                        Turn[i] = Mathf.Lerp(m_FromTurn[i], slot.z, k);
                        if (m_T[i] >= k_Settle)
                        {
                            Is[i] = State.Laid;
                            m_Laid++;
                            SinceCaught = 0f;
                            Sound("SFX-171_log_on_grate", 0.8f);
                            Sound("SFX-172_ignite", 0.6f);
                            if (m_Laid == Logs)
                            {
                                Flare = 1f;
                                Sound("SFX-173_fire_flare", 0.8f);
                                Progress = 1f;
                            }
                        }
                        break;
                    }
                    case State.Back:
                    {
                        // Back to the pile with a small overshoot (ease-out back): it wasn't wanted there.
                        m_T[i] += dt;
                        float k = Mathf.Clamp01(m_T[i] / k_Return), back = 1f + 2.2f * Mathf.Pow(k - 1f, 3f) + 1.2f * Mathf.Pow(k - 1f, 2f);
                        At[i] = Vector2.LerpUnclamped(m_From[i], Ready[i], back);
                        Turn[i] = Mathf.LerpUnclamped(m_FromTurn[i], Ready[i].z, back);
                        if (k >= 1f)
                        {
                            Is[i] = State.Pile;
                            m_Speed[i] = Vector2.zero;
                        }
                        break;
                    }
                }
            }
            if (!Done)
                Progress = m_Laid / (float)Logs * 0.999f;
        }

        int CountGoing()
        {
            int n = 0;
            for (int i = 0; i < Logs; i++)
                if (Is[i] == State.Going)
                    n++;
            return n;
        }
    }

    /// <summary>
    /// Take the rubbish out (N-194, after sweeping): hold the sack by its knot and draw it straight up out of the bin. Pulled to one side it rubs on the rim and won't
    /// come (it leans that way and the rim scrapes: seen and heard, no words needed); straight, it follows the hand. Done when its bottom clears the rim.
    /// </summary>
    /// <summary>
    /// Take the rubbish out: the sack stands in the bin; take it anywhere on its upper half and lift. Straight up it comes, heavy (a beat behind the hand, swaying a
    /// little); pulled aside it catches on the rim: it pinches there, the bin rocks, it gives a little and no more, until the hand comes back over the middle. Clear
    /// of the rim it comes loose with a pop. N-253: grip, tolerance, weight and the catch made plainer.
    /// </summary>
    public class Ch7Trash : Ch7Chore
    {
        public const float BinX = 0.5f, BinHalf = 0.13f, Rim = 0.62f, BagHalf = 0.1f, BagHeight = 0.52f, Start = Rim - BagHeight * 2f / 3f;
        const float k_Straight = 0.09f, k_Clear = 0.03f, k_Weight = 0.09f, k_Give = 0.025f;

        /// <summary>The bag's bottom, 0-1 up the picture.</summary>
        public float Bottom { get; private set; } = Start;
        /// <summary>Where across it hangs, and how far it leans toward the hand (-1 to 1) while caught.</summary>
        public float X { get; private set; } = BinX;
        public float Lean { get; private set; }
        public bool Caught { get; private set; }
        /// <summary>How hard the rim is pinching the sack (0-1): it narrows there and creases.</summary>
        public float Pinch { get; private set; }
        /// <summary>The bin rocking from the last catch, 1 just hit, dying away.</summary>
        public float Rock { get; private set; }
        /// <summary>How the sack swings as it is carried (-1 to 1), from the hand's sideways speed.</summary>
        public float Swing { get; private set; }
        /// <summary>Whether a hand has it.</summary>
        public bool Holding => m_Holding;
        /// <summary>Whether the hand is over where it can be taken (and not holding it yet).</summary>
        public bool Hover { get; private set; }
        bool m_Holding, m_WasCaught;
        float m_Grip, m_Want, m_CaughtAt, m_NextRustle, m_NextBump, m_LastX;

        public override int Steps => 2;
        /// <summary>Half out is one bead, all out the other.</summary>
        public override int StepsDone => Done ? 2 : Progress >= 0.5f ? 1 : 0;

        public override void Tick(float dt, Vector2 pointer, bool held, bool pressed)
        {
            m_NextRustle -= dt;
            m_NextBump -= dt;
            float top = Bottom + BagHeight;
            // Anywhere on its upper half (and a little above its neck), and a generous width.
            bool over = Mathf.Abs(pointer.x - X) < BagHalf * 2f && pointer.y > Bottom + BagHeight * 0.5f && pointer.y < top + 0.14f;
            Hover = over && !m_Holding && !Done;
            if (pressed && over)
            {
                m_Holding = true;
                m_Grip = pointer.y - Bottom;
                m_Want = Bottom;
                m_LastX = pointer.x;
            }
            if (!held)
                m_Holding = false;
            float off = pointer.x - BinX;
            bool inside = Bottom < Rim + k_Clear;
            Caught = m_Holding && inside && Mathf.Abs(off) > k_Straight;
            if (Caught && !m_WasCaught)
            {
                m_CaughtAt = Bottom;
                Rock = 1f;     // it bites on the rim: the bin rocks
                Sound("SFX-177_sack_rim_rub", 0.7f);
                m_NextBump = 0.5f;
            }
            m_WasCaught = Caught;
            Rock = Mathf.MoveTowards(Rock, 0f, dt / 0.6f);
            float leanTo = Caught ? Mathf.Clamp(off / 0.15f, -1f, 1f) : 0f;
            Lean = Mathf.Lerp(Lean, leanTo, 1f - Mathf.Exp(-dt / 0.06f));
            Pinch = Mathf.Lerp(Pinch, Caught ? Mathf.Clamp01((Mathf.Abs(off) - k_Straight) / 0.1f + 0.4f) : 0f, 1f - Mathf.Exp(-dt / 0.05f));
            // Its swing: the hand's sideways speed, carried and dying away like a weight on a string.
            float sideways = m_Holding && !Caught && dt > 0f ? (pointer.x - m_LastX) / dt : 0f;
            m_LastX = pointer.x;
            Swing = Mathf.Lerp(Swing, Mathf.Clamp(-sideways * 0.8f, -1f, 1f), 1f - Mathf.Exp(-dt / 0.12f));
            if (!float.IsFinite(Swing))
                Swing = 0f;
            if (!m_Holding || Done)
                return;
            float want = Mathf.Clamp(pointer.y - m_Grip, Start, 1f);
            if (Caught)
            {
                // Caught on the rim: it leans to the hand and gives a little upward, no more, and the rim scrapes as she pulls.
                X = BinX + Mathf.Clamp(off, -0.012f, 0.012f);
                m_Want = Mathf.Min(Mathf.Max(m_Want, want), m_CaughtAt + k_Give);
                Bottom = Mathf.Max(Bottom, Mathf.Lerp(Bottom, m_Want, 1f - Mathf.Exp(-dt / 0.2f)));
                if (m_NextBump <= 0f && want > Bottom + 0.01f)
                {
                    m_NextBump = 0.5f;
                    Rock = Mathf.Max(Rock, 0.5f);
                    Sound("SFX-177_sack_rim_rub", 0.6f);
                }
                return;
            }
            // Straight up: it follows the hand a beat behind (it is heavy), never back down into the bin.
            m_Want = Mathf.Max(m_Want, want);
            if (m_Want > Bottom + 0.004f && m_NextRustle <= 0f)
            {
                m_NextRustle = 0.3f;
                Sound("SFX-23_quilt_rustle", 0.5f);
            }
            Bottom = Mathf.Lerp(Bottom, m_Want, 1f - Mathf.Exp(-dt / k_Weight));
            if (m_Want - Bottom < 0.002f)
                Bottom = m_Want;
            X = inside ? BinX + Mathf.Clamp(off, -k_Straight, k_Straight) : pointer.x;
            Progress = Mathf.Clamp01((Bottom - Start) / (Rim + k_Clear - Start));
            if (Done)
                Sound("SFX-178_sack_out_bucket", 0.8f);     // it comes loose with a pop
        }
    }
}
