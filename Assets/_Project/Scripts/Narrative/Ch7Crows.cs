using System;
using System.Collections.Generic;
using UnityEngine;

namespace YBR.Narrative
{
    /// <summary>
    /// The crows (book chapter XII, and an echo of the cornfield in Chapter 2): they come down on the Scarecrow one after another, faster and faster; F shakes the nearest off, and those are gone.
    /// Covered with them he can't move and the stage starts again. Everything moves in <see cref="Tick"/>, so a script can step it at fixed times. Birds are not solid: they settle on his clothes.
    /// </summary>
    public class Ch7Crows : MonoBehaviour
    {
        public enum State { Waiting, Coming, Perched, Thrown, Gone }

        public sealed class Crow
        {
            public Transform Root, WingL, WingR;
            public State State;
            public float T, Seed;
            public Vector3 From, Away, Slot;
        }

        public const int Full = 8;
        const float k_FlyIn = 1.5f, k_FlyOff = 1.8f, k_Cooldown = 0.7f, k_CooldownEmpty = 1.2f;

        // Where they sit on him, in his own space: shoulders, head, arms, back, hips.
        static readonly Vector3[] k_Slots =
        {
            new(-0.2f, 1.42f, 0f), new(0.2f, 1.42f, 0f), new(0f, 1.8f, 0f), new(-0.42f, 1.18f, 0.05f),
            new(0.42f, 1.18f, 0.05f), new(0f, 1.25f, -0.22f), new(-0.2f, 0.92f, 0.16f), new(0.2f, 0.92f, 0.16f),
        };

        [SerializeField] Transform[] m_Crows;
        [SerializeField] Transform m_Scarecrow;
        [Tooltip("Seconds between crows at the start and at the end.")]
        [SerializeField] float m_FirstGap = 1.6f;
        [SerializeField] float m_LastGap = 0.6f;
        [SerializeField] int m_MostInAShake = 3;

        readonly List<Crow> m_All = new();
        readonly bool[] m_Taken = new bool[k_Slots.Length];
        System.Random m_Random = new(11);
        int m_Sent;
        float m_NextIn, m_Cool, m_Clock;

        public IReadOnlyList<Crow> All => m_All;
        public int Perched { get; private set; }
        public int GoneCount { get; private set; }
        public int Total => m_All.Count;
        public bool Running { get; private set; }
        public bool Won => GoneCount >= m_All.Count;
        public bool Failed { get; private set; }
        /// <summary>How far into a shake, 1 just begun: the director shakes him.</summary>
        public float Shake { get; private set; }

        public event Action<int> Shook;
        public event Action Landed;

        void Awake() => Prepare();

        public void Prepare()
        {
            m_All.Clear();
            foreach (var root in m_Crows)
                m_All.Add(new Crow { Root = root, WingL = root.Find("WingL"), WingR = root.Find("WingR"), Seed = m_All.Count * 2.3f });
        }

        public void Begin()
        {
            m_Random = new System.Random(11);
            foreach (var crow in m_All)
            {
                crow.State = State.Waiting;
                crow.Root.gameObject.SetActive(false);
            }
            Array.Clear(m_Taken, 0, m_Taken.Length);
            m_Sent = 0;
            m_NextIn = 1.2f;
            m_Cool = 0f;
            Perched = GoneCount = 0;
            Failed = false;
            Shake = 0f;
            Running = true;
        }

        public void Stop() => Running = false;

        /// <summary>F: off with as many as he can reach. With none on him, a shake wasted and a longer wait.</summary>
        public bool Press()
        {
            if (!Running || m_Cool > 0f)
                return false;
            int thrown = 0;
            foreach (var crow in m_All)
            {
                if (crow.State != State.Perched || thrown >= m_MostInAShake)
                    continue;
                m_Taken[Array.IndexOf(k_Slots, crow.Slot)] = false;
                crow.State = State.Thrown;
                crow.T = 0f;
                crow.From = crow.Root.position;
                float angle = (float)m_Random.NextDouble() * Mathf.PI * 2f;
                crow.Away = crow.From + new Vector3(Mathf.Cos(angle) * 22f, 12f, Mathf.Sin(angle) * 22f);
                Perched--;
                thrown++;
            }
            m_Cool = thrown > 0 ? k_Cooldown : k_CooldownEmpty;
            Shake = 1f;
            Shook?.Invoke(thrown);
            return true;
        }

        public void Tick(float dt)
        {
            m_Clock += dt;
            m_Cool = Mathf.Max(0f, m_Cool - dt);
            Shake = Mathf.Max(0f, Shake - dt / 0.35f);
            if (Running)
            {
                m_NextIn -= dt;
                if (m_NextIn <= 0f && m_Sent < m_All.Count)
                {
                    SendOne();
                    m_NextIn = Mathf.Lerp(m_FirstGap, m_LastGap, m_Sent / (float)m_All.Count);
                }
            }
            foreach (var crow in m_All)
                TickCrow(crow, dt);
        }

        void SendOne()
        {
            var crow = m_All[m_Sent++];
            crow.Root.gameObject.SetActive(true);
            float angle = (float)m_Random.NextDouble() * Mathf.PI * 2f;
            crow.From = m_Scarecrow.position + new Vector3(Mathf.Cos(angle) * 24f, 10f + (float)m_Random.NextDouble() * 5f, Mathf.Sin(angle) * 24f);
            crow.Root.position = crow.From;
            crow.State = State.Coming;
            crow.T = 0f;
            crow.Slot = FreeSlot();
        }

        Vector3 FreeSlot()
        {
            int start = m_Random.Next(k_Slots.Length);
            for (int i = 0; i < k_Slots.Length; i++)
            {
                int at = (start + i) % k_Slots.Length;
                if (!m_Taken[at])
                {
                    m_Taken[at] = true;
                    return k_Slots[at];
                }
            }
            return k_Slots[start];
        }

        void TickCrow(Crow crow, float dt)
        {
            crow.T += dt;
            switch (crow.State)
            {
                case State.Coming:
                {
                    float k = Mathf.Clamp01(crow.T / k_FlyIn);
                    var to = m_Scarecrow.TransformPoint(crow.Slot);
                    Fly(crow, Vector3.Lerp(crow.From, to, Mathf.SmoothStep(0f, 1f, k)) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 2f), 1f - 0.3f * k);
                    if (k >= 1f)
                    {
                        crow.State = State.Perched;
                        crow.T = 0f;
                        Perched++;
                        Landed?.Invoke();
                        if (Perched >= Full && Running)
                        {
                            Running = false;
                            Failed = true;
                        }
                    }
                    break;
                }
                case State.Perched:
                    crow.Root.position = m_Scarecrow.TransformPoint(crow.Slot);
                    crow.Root.rotation = m_Scarecrow.rotation * Quaternion.Euler(0f, crow.Seed * 40f, 0f);
                    Flap(crow, 0.1f);
                    break;
                case State.Thrown:
                {
                    float k = Mathf.Clamp01(crow.T / k_FlyOff);
                    Fly(crow, Vector3.Lerp(crow.From, crow.Away, k * k * 0.6f + k * 0.4f), 1f);
                    if (k >= 1f)
                    {
                        crow.State = State.Gone;
                        crow.Root.gameObject.SetActive(false);
                        GoneCount++;
                    }
                    break;
                }
            }
        }

        void Fly(Crow crow, Vector3 to, float beat)
        {
            var way = to - crow.Root.position;
            crow.Root.position = to;
            if (way.sqrMagnitude > 1e-5f)
                crow.Root.rotation = Quaternion.LookRotation(way);
            Flap(crow, beat);
        }

        void Flap(Crow crow, float amount)
        {
            float wing = Mathf.Sin(m_Clock * 22f + crow.Seed) * 55f * amount;
            if (crow.WingL != null)
                crow.WingL.localRotation = Quaternion.Euler(0f, 0f, wing);
            if (crow.WingR != null)
                crow.WingR.localRotation = Quaternion.Euler(0f, 0f, -wing);
        }
    }
}
