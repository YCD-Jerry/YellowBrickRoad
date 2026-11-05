using System;
using System.Collections.Generic;
using UnityEngine;

namespace YBR.Narrative
{
    /// <summary>
    /// The twelve Winkies with their spears (book chapter XII): driven to it, they close on the Lion in an arc. Hold F and he fills his chest; let go full and he roars. Roared too soon, while they are still far off,
    /// they only flinch back and come on again, and he fills his chest again: this one can't be lost. Roared with them close they drop their spears and run. Everything moves in <see cref="Tick"/>.
    /// </summary>
    public class Ch7Winkies : MonoBehaviour
    {
        public enum State { Waiting, Coming, Flinch, Flee, Gone }

        public sealed class Winkie
        {
            public Transform Root, Spear;
            public State State;
            public float Radius, Bearing, T, Pace;
        }

        const float k_StartRadius = 15f, k_StopRadius = 4.6f, k_RoarReach = 8f, k_ChargeSeconds = 1.8f, k_Arc = 80f;

        [SerializeField] Transform[] m_Winkies;
        [SerializeField] Transform m_Lion;

        readonly List<Winkie> m_All = new();
        Vector3 m_Centre;

        public IReadOnlyList<Winkie> All => m_All;
        public float Charge { get; private set; }
        public bool Running { get; private set; }
        public bool Roared { get; private set; }
        public bool AllGone => m_All.TrueForAll(w => w.State == State.Gone);
        /// <summary>The nearest of them, from the Lion.</summary>
        public float Nearest { get; private set; }

        /// <summary>He let go full: true if they were close enough to run.</summary>
        public event Action<bool> Roar;

        void Awake() => Prepare();

        public void Prepare()
        {
            m_All.Clear();
            for (int i = 0; i < m_Winkies.Length; i++)
                m_All.Add(new Winkie { Root = m_Winkies[i], Spear = m_Winkies[i].Find("Spear"), Bearing = Mathf.Lerp(-k_Arc, k_Arc, i / Mathf.Max(1f, m_Winkies.Length - 1f)), Pace = 0.85f + (i % 3) * 0.1f });
        }

        public void Begin()
        {
            m_Centre = m_Lion.position;
            foreach (var winkie in m_All)
            {
                winkie.Root.gameObject.SetActive(true);
                winkie.State = State.Coming;
                winkie.Radius = k_StartRadius + (winkie.Bearing % 7f);
                winkie.T = 0f;
                if (winkie.Spear != null)
                {
                    winkie.Spear.SetParent(winkie.Root, false);
                    winkie.Spear.GetComponent<Ch7HeldSpear>().enabled = true;
                }
                Place(winkie, false);
            }
            Charge = 0f;
            Roared = false;
            Running = true;
        }

        public void Hide()
        {
            Running = false;
            foreach (var winkie in m_All)
            {
                winkie.State = State.Gone;
                if (winkie.Spear != null)
                    winkie.Spear.SetParent(winkie.Root, false);
                winkie.Root.gameObject.SetActive(false);
            }
        }

        public void Tick(float dt, bool held)
        {
            if (Running)
            {
                if (held)
                    Charge = Mathf.Min(1f, Charge + dt / k_ChargeSeconds);
                else if (Charge >= 1f)
                    LetGo();
                else
                    Charge = Mathf.Max(0f, Charge - dt * 2f);
            }
            Nearest = float.MaxValue;
            foreach (var winkie in m_All)
                TickOne(winkie, dt);
        }

        void LetGo()
        {
            Charge = 0f;
            bool close = Nearest <= k_RoarReach;
            Roar?.Invoke(close);
            foreach (var winkie in m_All)
            {
                if (winkie.State == State.Gone)
                    continue;
                winkie.State = close ? State.Flee : State.Flinch;
                winkie.T = 0f;
                if (close && winkie.Spear != null)
                {
                    // Down where he stood, flat on the ground. Not solid.
                    var at = winkie.Root.position + winkie.Root.right * 0.5f;
                    winkie.Spear.GetComponent<Ch7HeldSpear>().enabled = false;
                    winkie.Spear.SetParent(transform, true);
                    winkie.Spear.SetPositionAndRotation(new Vector3(at.x, 0.04f, at.z), winkie.Root.rotation * Quaternion.Euler(0f, 20f, 0f));
                }
            }
            if (close)
            {
                Roared = true;
                Running = false;
            }
        }

        void TickOne(Winkie winkie, float dt)
        {
            winkie.T += dt;
            switch (winkie.State)
            {
                case State.Coming:
                    winkie.Radius = Mathf.Max(k_StopRadius, winkie.Radius - winkie.Pace * dt);
                    Place(winkie, false);
                    break;
                case State.Flinch:
                    winkie.Radius += 3f * dt;
                    Place(winkie, false);
                    if (winkie.T > 0.9f)
                        winkie.State = State.Coming;
                    break;
                case State.Flee:
                    winkie.Radius += 5.5f * dt;
                    Place(winkie, true);
                    if (winkie.Radius > 34f)
                    {
                        winkie.State = State.Gone;
                        winkie.Root.gameObject.SetActive(false);
                    }
                    break;
            }
            if (winkie.State != State.Gone)
                Nearest = Mathf.Min(Nearest, winkie.Radius);
        }

        void Place(Winkie winkie, bool running)
        {
            float bearing = winkie.Bearing * Mathf.Deg2Rad;
            var out_ = new Vector3(-Mathf.Cos(bearing), 0f, Mathf.Sin(bearing));
            winkie.Root.position = m_Centre + out_ * winkie.Radius;
            winkie.Root.rotation = Quaternion.LookRotation(running ? out_ : -out_);
        }
    }
}
