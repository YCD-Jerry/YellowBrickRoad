using System.Collections;
using UnityEngine;
using UnityEngine.Localization;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;
using YBR.UI;

namespace YBR.Narrative
{
    /// <summary>
    /// Drawing a pail of water at the blue well (the user, 2026-11-02: "Dorothy can draw water here... it goes in the bag...
    /// it unlocks a hidden achievement"). F: the pail goes down on its rope into the water, a moment under, comes up slow and
    /// heavy, swaying, full; then it is hers and in the bag. With the pail in the bag the well has none to offer; once it has
    /// been used there is one on the rope again. The pose is a pure function of the time (PoseAt).
    /// </summary>
    public class WellDraw : MonoBehaviour
    {
        public const float k_Down = 1.3f, k_Under = 0.7f, k_Up = 2.4f, k_Hold = 0.4f;
        public const float k_Whole = k_Down + k_Under + k_Up + k_Hold;
        const float k_Depth = 0.42f;            // how far the pail goes down
        const float k_RaisedAtEnd = 0.1f;       // above where it hung, for the player to see it full
        const float k_RopeWidth = 0.022f;

        [SerializeField] Interactable m_Spot;
        [SerializeField] Transform m_Pail;
        [SerializeField] Transform m_Rope;
        [SerializeField] GameObject m_PailWater;
        [Tooltip("Where the rope leaves the drum, in the pail's parent's space.")]
        [SerializeField] Vector3 m_Drum;
        [SerializeField] LocalizedString m_BagFull = new();
        [SerializeField] LocalizedString m_Achievement = new();
        [Tooltip("The well keeps its own pail (the Witch's yard, N-195): it can be drawn again with one already in the bag, which stays one pail.")]
        [SerializeField] bool m_KeepsItsPail;

        Vector3 m_PailRest;
        Quaternion m_PailTurn;
        bool m_Ready, m_Busy;

        public void Configure(Interactable spot, Transform pail, Transform rope, GameObject pailWater, Vector3 drum, LocalizedString bagFull, LocalizedString achievement)
        {
            m_Spot = spot;
            m_Pail = pail;
            m_Rope = rope;
            m_PailWater = pailWater;
            m_Drum = drum;
            m_BagFull = bagFull;
            m_Achievement = achievement;
            PoseAt(0f);
        }

        /// <summary>See m_KeepsItsPail.</summary>
        public bool KeepsItsPail { get => m_KeepsItsPail; set => m_KeepsItsPail = value; }

        /// <summary>Whether a drawn pail goes into the bag (it does, except where a scene takes the water itself: the Witch fight, N-209).</summary>
        public bool IntoTheBag { get; set; } = true;

        /// <summary>A pail has come up full.</summary>
        public event System.Action Drawn;

        bool Taken => !m_KeepsItsPail && Bag.Has(Bag.WaterBucket);

        void Ready()
        {
            if (m_Ready)
                return;
            m_Ready = true;
            m_PailRest = m_Pail.localPosition;
            m_PailTurn = m_Pail.localRotation;
        }

        void OnEnable()
        {
            Ready();
            m_Spot.Interacted += OnInteracted;
            Bag.Changed += Refresh;
            Refresh();
            PoseAt(0f);
        }

        void OnDisable()
        {
            m_Spot.Interacted -= OnInteracted;
            Bag.Changed -= Refresh;
        }

        void Refresh()
        {
            bool taken = Taken;
            m_Pail.gameObject.SetActive(!taken);
            m_Spot.enabled = !taken && !m_Busy;
            if (m_Rope != null)
                SetRope(taken ? m_Drum + Vector3.down * 0.12f : m_Pail.localPosition);
        }

        void OnInteracted(Interactable _)
        {
            if (m_Busy || Taken)
                return;
            if (Bag.IsFull && !Bag.Has(Bag.WaterBucket))
            {
                StartCoroutine(SayFull());
                return;
            }
            StartCoroutine(Draw());
        }

        IEnumerator SayFull()
        {
            var hud = FindFirstObjectByType<Hud>();
            if (hud == null)
                yield break;
            hud.ShowTutorial(m_BagFull);
            yield return new WaitForSeconds(2.5f);
            hud.HideTutorial();
        }

        IEnumerator Draw()
        {
            m_Busy = true;
            m_Spot.enabled = false;
            AudioDirector.PlayAt("SFX-19_bucket_sway_a", m_Pail.position, 0.8f);
            bool splashed = false, creaked = false;
            for (float t = 0f; t < k_Whole; t += Time.deltaTime)
            {
                PoseAt(t);
                if (!splashed && t >= k_Down)
                {
                    splashed = true;
                    AudioDirector.PlayAt("SFX-09", m_Pail.position, 0.8f);
                }
                if (!creaked && t >= k_Down + k_Under)
                {
                    creaked = true;
                    AudioDirector.PlayAt("SFX-19_bucket_sway_b", m_Pail.position, 0.8f);
                }
                yield return null;
            }
            PoseAt(0f);
            m_Busy = false;
            if (IntoTheBag && !Bag.Has(Bag.WaterBucket))
                Bag.Add(Bag.WaterBucket);   // Refresh takes the pail off the rope, unless the well keeps its own
            Drawn?.Invoke();
            if (GameSettings.UnlockAchievement("draw_water"))
            {
                var hud = FindFirstObjectByType<Hud>();
                if (hud != null)
                    StartCoroutine(hud.ShowAchievement(m_Achievement));
            }
        }

        /// <summary>The pail at t seconds into the drawing.</summary>
        public void PoseAt(float t)
        {
            Ready();
            float down;
            float sway = 0f;
            bool full = t >= k_Down + k_Under * 0.5f && t < k_Whole;
            if (t <= 0f)
                down = 0f;
            else if (t < k_Down)
                down = Mathf.SmoothStep(0f, 1f, t / k_Down);
            else if (t < k_Down + k_Under)
                down = 1f;
            else
            {
                // Coming up heavy: slow to start, and a slow swing.
                float u = Mathf.Clamp01((t - k_Down - k_Under) / k_Up);
                down = 1f - (1f + k_RaisedAtEnd / k_Depth) * (u * u * (3f - 2f * u));
                sway = Mathf.Sin(u * Mathf.PI * 3.2f) * (1f - 0.5f * u) * 5f;
            }
            var at = m_PailRest + Vector3.down * (down * k_Depth);
            m_Pail.localPosition = at;
            m_Pail.localRotation = Quaternion.Euler(sway, 0f, sway * 0.5f) * m_PailTurn;
            if (m_PailWater != null)
                m_PailWater.SetActive(full);
            SetRope(at);
        }

        void SetRope(Vector3 end)
        {
            if (m_Rope == null)
                return;
            var line = m_Drum - end;
            m_Rope.localPosition = (m_Drum + end) * 0.5f;
            m_Rope.localRotation = Quaternion.FromToRotation(Vector3.up, line.normalized);
            m_Rope.localScale = new Vector3(k_RopeWidth, line.magnitude * 0.5f, k_RopeWidth);
        }
    }
}
