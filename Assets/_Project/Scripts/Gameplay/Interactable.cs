using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization;

namespace YBR.Gameplay
{
    public enum InteractionKind
    {
        Press,
        Hold,
    }

    /// <summary>
    /// Something the player can use with the interact key (F). Availability is the component's enabled state,
    /// so a director just toggles <c>enabled</c> as the story moves on.
    /// </summary>
    public class Interactable : MonoBehaviour
    {
        static readonly List<Interactable> s_Active = new();
        static readonly int k_BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] LocalizedString m_Prompt = new();
        [SerializeField] InteractionKind m_Kind = InteractionKind.Press;
        [SerializeField] float m_HoldSeconds = 1.2f;
        [SerializeField] float m_Radius = 2f;
        [SerializeField] Transform m_FocusPoint;
        [SerializeField] Renderer m_Highlight;
        [SerializeField] UnityEvent m_OnInteract = new();
        [Tooltip("Played where it is when used (a pick-up: SFX-132 small, SFX-133 heavy). Empty plays nothing.")]
        [SerializeField] string m_Sound;
        [SerializeField] float m_SoundVolume = 0.6f;

        MaterialPropertyBlock m_Block;
        bool m_Focused;

        public static IReadOnlyList<Interactable> Active => s_Active;

        // Things taken up that no director gives a sound of its own (the others, the stick, the shoes on the Ch1 table, the bucket,
        // have theirs): small ones SFX-132, heavy ones SFX-133. Set in the Inspector or by Sound, this table only fills an empty field.
        static readonly Dictionary<string, string> k_PickupSounds = new()
        {
            { "CanSpot", "SFX-133" },      // the Tin Woodman's oil can (Ch3)
            { "TakeStraw", "SFX-132" },    // a handful of straw (Ch7)
            { "TakeBread", "SFX-132" },    // the bread (Ch7)
            { "PickShoe", "SFX-132" },     // the witch's silver shoe (Ch7)
        };

        public event Action<Interactable> Interacted;

        public LocalizedString Prompt => m_Prompt;
        public InteractionKind Kind => m_Kind;
        public float HoldSeconds => m_HoldSeconds;
        public float Radius => m_Radius;
        public Vector3 FocusPoint => m_FocusPoint != null ? m_FocusPoint.position : transform.position;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Active.Clear();

        public void Configure(LocalizedString prompt, InteractionKind kind, float radius, Renderer highlight, float holdSeconds = 1.2f, Transform focusPoint = null)
        {
            m_Prompt = prompt;
            m_Kind = kind;
            m_Radius = radius;
            m_Highlight = highlight;
            m_HoldSeconds = holdSeconds;
            m_FocusPoint = focusPoint;
        }

        void Awake()
        {
            if (string.IsNullOrEmpty(m_Sound) && k_PickupSounds.TryGetValue(name, out var sound))
                m_Sound = sound;
        }

        void OnEnable() => s_Active.Add(this);

        void OnDisable()
        {
            s_Active.Remove(this);
            SetFocused(false);
        }

        void Update()
        {
            if (m_Focused && m_Highlight != null)
                ApplyTint(0.25f + 0.15f * Mathf.Sin(Time.time * 5f));
        }

        public void SetFocused(bool focused)
        {
            if (m_Focused == focused)
                return;
            m_Focused = focused;
            if (m_Highlight == null)
                return;
            if (focused)
            {
                ApplyTint(0.3f);
            }
            else
            {
                for (int i = 0; i < m_Highlight.sharedMaterials.Length; i++)
                    m_Highlight.SetPropertyBlock(null, i);
            }
        }

        public string Sound
        {
            get => m_Sound;
            set => m_Sound = value;
        }

        public void Interact()
        {
            if (!string.IsNullOrEmpty(m_Sound))
                Audio.AudioDirector.PlayAt(m_Sound, FocusPoint, m_SoundVolume);
            Interacted?.Invoke(this);
            m_OnInteract.Invoke();
        }

        void ApplyTint(float amount)
        {
            // Per material slot, so a model with wood, linen and quilt keeps its colors while glowing.
            m_Block ??= new MaterialPropertyBlock();
            var materials = m_Highlight.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                var material = materials[i];
                var baseColor = material != null && material.HasProperty(k_BaseColor) ? material.GetColor(k_BaseColor) : Color.gray;
                m_Block.SetColor(k_BaseColor, Color.Lerp(baseColor, Color.white, amount));
                m_Highlight.SetPropertyBlock(m_Block, i);
            }
        }
    }
}
