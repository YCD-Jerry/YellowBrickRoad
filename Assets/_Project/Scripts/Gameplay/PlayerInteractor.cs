using System;
using UnityEngine;
using YBR.Core;

namespace YBR.Gameplay
{
    /// <summary>Picks the best nearby Interactable and handles press and hold input for it.</summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] Transform m_View;

        public Interactable Current { get; private set; }
        /// <summary>Whose reach counts, when the player steers someone else (Chapter 3's Tin Woodman); null is Dorothy.</summary>
        public Transform Origin { get; set; }
        public float HoldProgress { get; private set; }

        public event Action<Interactable> FocusChanged;
        /// <summary>A hold has just closed, before its interaction runs (the ring's closing flourish, HoldRing).</summary>
        public event Action HoldCompleted;

        void Awake()
        {
            GameInput.EnsureEnabled();
            if (m_View == null && Camera.main != null)
                m_View = Camera.main.transform;
        }

        void Update()
        {
            var best = FindBest();
            if (best != Current)
            {
                if (Current != null)
                    Current.SetFocused(false);
                Current = best;
                HoldProgress = 0f;
                if (Current != null)
                    Current.SetFocused(true);
                FocusChanged?.Invoke(Current);
            }

            if (Current == null || GamePause.IsPaused)
                return;

            if (Current.Kind == InteractionKind.Press)
            {
                if (GameInput.Interact.WasPressedThisFrame())
                    Current.Interact();
                return;
            }

            if (GameInput.Interact.IsPressed())
            {
                HoldProgress += Time.deltaTime / Mathf.Max(Current.HoldSeconds, 0.01f);
                if (HoldProgress >= 1f)
                {
                    HoldProgress = 0f;
                    HoldCompleted?.Invoke();
                    Current.Interact();
                }
            }
            else
            {
                HoldProgress = Mathf.MoveTowards(HoldProgress, 0f, Time.deltaTime * 2f);
            }
        }

        void OnDisable()
        {
            if (Current != null)
                Current.SetFocused(false);
            Current = null;
            HoldProgress = 0f;
            FocusChanged?.Invoke(null);
        }

        Interactable FindBest()
        {
            var origin = Origin != null ? Origin.position : transform.position;
            var look = m_View != null ? Vector3.ProjectOnPlane(m_View.forward, Vector3.up).normalized : transform.forward;
            Interactable best = null;
            float bestScore = float.MaxValue;

            foreach (var candidate in Interactable.Active)
            {
                var offset = Vector3.ProjectOnPlane(candidate.FocusPoint - origin, Vector3.up);
                float distance = offset.magnitude;
                if (distance > candidate.Radius)
                    continue;

                // Prefer what the camera is pointing at, then what is closest.
                float facing = distance > 0.01f ? Vector3.Dot(look, offset / distance) : 1f;
                float score = distance - facing * 1.5f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best;
        }
    }
}
