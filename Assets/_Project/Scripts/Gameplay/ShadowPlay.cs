using System.Collections.Generic;
using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// The Tin Woodman's story as a shadow play on his cottage wall (the user, 2026-10-27: "铁皮人的故事用小木屋墙上的
    /// 皮影演出来，只配极短的字幕"). Brief: docs/chapters/ch3_shadow_play_brief.md. Four acts in 52 s: the woodman
    /// and the Munchkin girl; the witch's axe cutting him limb by limb; the tinsmith making him new in tin
    /// (the funnel hat); the rain, and he rusts with his axe raised. Every piece is a flat box (no modelled
    /// figures), dark against a warm lit patch of wall. <see cref="Evaluate"/> is a pure function of t, so
    /// the play can be checked frame by frame in the editor. The director runs the clock and the captions.
    /// Stage space: x to the viewer's right, y up on the wall, +z out into the room; origin at the screen's middle.
    /// </summary>
    public class ShadowPlay : MonoBehaviour
    {
        public const float Duration = 52f;
        /// <summary>When each act's caption goes up.</summary>
        public static readonly float[] ActStarts = { 1f, 13f, 25f, 37f };

        [SerializeField] Renderer m_Screen;
        [SerializeField] Material m_Ink;
        [SerializeField] Light m_Lamp;
        [SerializeField] Vector2 m_Size = new(2.2f, 1.3f);
        [SerializeField] Color m_Paper = new(0.95f, 0.76f, 0.48f);
        [SerializeField] float m_LampIntensity = 1.6f;

        const float k_Floor = -0.45f;               // the puppets' ground line

        class Figure
        {
            public Transform Root, Body, Head, ArmL, ArmR, LegL, LegR;
        }

        Figure m_Woodman, m_Girl, m_Witch, m_Smith;
        Transform m_Axe, m_Funnel, m_Hammer, m_Anvil, m_TreeA, m_TreeB, m_Rain;
        readonly List<Transform> m_Drops = new();
        MaterialPropertyBlock m_Block;
        bool m_Built;

        public void Configure(Renderer screen, Material ink, Light lamp, Vector2 size)
        {
            m_Screen = screen;
            m_Ink = ink;
            m_Lamp = lamp;
            m_Size = size;
        }

        void Awake() => Build();

        /// <summary>Makes the puppets (once). Public so editor checks can build and pose them without playing.</summary>
        public void Build()
        {
            if (m_Built)
                return;
            m_Built = true;
            var stage = new GameObject("Puppets").transform;
            stage.SetParent(transform, false);
            stage.localPosition = new Vector3(0f, 0f, 0.012f);

            m_TreeA = Tree(stage, -0.95f, 0.62f);
            m_TreeB = Tree(stage, -0.7f, 0.5f);

            m_Woodman = Person(stage, "Woodman", 1f);
            m_Axe = Joint("Axe", m_Woodman.ArmR, new Vector2(0f, -0.17f));
            Piece("Haft", m_Axe, Vector2.zero, new Vector2(0.025f, 0.32f), 0f);
            Piece("Blade", m_Axe, new Vector2(0.045f, -0.13f), new Vector2(0.07f, 0.07f), 0f);
            m_Funnel = new GameObject("Funnel").transform;
            m_Funnel.SetParent(m_Woodman.Head, false);
            Piece("Spout", m_Funnel, new Vector2(0f, 0.11f), new Vector2(0.025f, 0.1f), 0f);
            Piece("Cone", m_Funnel, new Vector2(0f, 0.065f), new Vector2(0.1f, 0.05f), 0f);

            m_Girl = Person(stage, "Girl", 0.9f);
            Piece("Skirt", m_Girl.Body, new Vector2(0f, -0.06f), new Vector2(0.2f, 0.1f), 0f);
            Piece("Bun", m_Girl.Head, new Vector2(-0.05f, 0.04f), new Vector2(0.05f, 0.05f), 45f);

            m_Witch = Person(stage, "Witch", 1.1f);
            Piece("Cloak", m_Witch.Body, new Vector2(0f, -0.1f), new Vector2(0.22f, 0.3f), 0f);
            Piece("Brim", m_Witch.Head, new Vector2(0f, 0.06f), new Vector2(0.18f, 0.02f), 0f);
            Piece("Hat", m_Witch.Head, new Vector2(0.01f, 0.14f), new Vector2(0.05f, 0.16f), -8f);

            m_Smith = Person(stage, "Tinsmith", 1f);
            Piece("Apron", m_Smith.Body, new Vector2(0f, -0.04f), new Vector2(0.16f, 0.16f), 0f);
            m_Hammer = Joint("Hammer", m_Smith.ArmR, new Vector2(0f, -0.15f));
            Piece("Handle", m_Hammer, Vector2.zero, new Vector2(0.02f, 0.16f), 0f);
            Piece("Head", m_Hammer, new Vector2(0f, -0.08f), new Vector2(0.08f, 0.04f), 0f);
            m_Anvil = new GameObject("Anvil").transform;
            m_Anvil.SetParent(stage, false);
            Piece("Top", m_Anvil, new Vector2(0f, 0.16f), new Vector2(0.2f, 0.05f), 0f);
            Piece("Foot", m_Anvil, new Vector2(0f, 0.07f), new Vector2(0.08f, 0.14f), 0f);

            m_Rain = new GameObject("Rain").transform;
            m_Rain.SetParent(stage, false);
            var random = new System.Random(7);
            for (int i = 0; i < 36; i++)
            {
                var drop = Piece("Drop", m_Rain, new Vector2((float)random.NextDouble() * m_Size.x - m_Size.x / 2f, (float)random.NextDouble()),
                    new Vector2(0.006f, 0.07f), 14f);
                m_Drops.Add(drop);
            }
            m_Block = new MaterialPropertyBlock();
        }

        // ---------------------------------------------------------------- pieces

        Transform Piece(string name, Transform parent, Vector2 at, Vector2 size, float degrees)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (Application.isPlaying)
                Destroy(go.GetComponent<Collider>());
            else
                DestroyImmediate(go.GetComponent<Collider>());
            go.layer = 2;
            var piece = go.transform;
            piece.SetParent(parent, false);
            piece.SetLocalPositionAndRotation(new Vector3(at.x, at.y, 0f), Quaternion.Euler(0f, 0f, degrees));
            // Size is taken in the parent's units; joints are unscaled empties, so this is metres.
            piece.localScale = new Vector3(size.x, size.y, 0.004f);
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = m_Ink;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return piece;
        }

        Transform Joint(string name, Transform parent, Vector2 at)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = new Vector3(at.x, at.y, 0f);
            return joint;
        }

        /// <summary>A person of boxes, its root at the feet: legs and arms hang from joints so they swing.</summary>
        Figure Person(Transform stage, string name, float height)
        {
            var f = new Figure { Root = Joint(name, stage, Vector2.zero) };
            float h = 0.5f * height;
            f.LegL = Joint("LegL", f.Root, new Vector2(-0.025f, h * 0.42f));
            Piece("Leg", f.LegL, new Vector2(0f, -h * 0.21f), new Vector2(0.04f, h * 0.42f), 0f);
            f.LegR = Joint("LegR", f.Root, new Vector2(0.025f, h * 0.42f));
            Piece("Leg", f.LegR, new Vector2(0f, -h * 0.21f), new Vector2(0.04f, h * 0.42f), 0f);
            f.Body = Joint("Body", f.Root, new Vector2(0f, h * 0.42f));
            Piece("Torso", f.Body, new Vector2(0f, h * 0.2f), new Vector2(0.11f, h * 0.42f), 0f);
            f.Head = Joint("Head", f.Body, new Vector2(0f, h * 0.44f));
            Piece("Face", f.Head, new Vector2(0f, h * 0.1f), new Vector2(0.085f, h * 0.19f), 0f);
            Piece("Nose", f.Head, new Vector2(0.05f, h * 0.1f), new Vector2(0.025f, 0.018f), 0f);
            f.ArmL = Joint("ArmL", f.Body, new Vector2(-0.02f, h * 0.38f));
            Piece("Arm", f.ArmL, new Vector2(0f, -h * 0.17f), new Vector2(0.032f, h * 0.36f), 0f);
            f.ArmR = Joint("ArmR", f.Body, new Vector2(0.02f, h * 0.38f));
            Piece("Arm", f.ArmR, new Vector2(0f, -h * 0.17f), new Vector2(0.032f, h * 0.36f), 0f);
            return f;
        }

        Transform Tree(Transform stage, float x, float height)
        {
            var tree = Joint("Tree", stage, new Vector2(x, k_Floor));
            Piece("Trunk", tree, new Vector2(0f, height * 0.4f), new Vector2(0.06f, height * 0.8f), 0f);
            Piece("Crown", tree, new Vector2(0f, height * 0.85f), new Vector2(0.24f, 0.24f), 45f);
            Piece("Crown", tree, new Vector2(-0.1f, height * 0.72f), new Vector2(0.16f, 0.16f), 45f);
            Piece("Crown", tree, new Vector2(0.1f, height * 0.75f), new Vector2(0.17f, 0.17f), 45f);
            return tree;
        }

        // ---------------------------------------------------------------- time

        static float Ease(float t) => 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 5f);          // ease-out-quint
        static float EaseIn(float t) { t = Mathf.Clamp01(t); return t * t * t; }
        static float Span(float t, float from, float to) => Mathf.Clamp01((t - from) / (to - from));

        /// <summary>Stand f at x on the floor, facing right (1) or left (-1); visible only on the lit patch.</summary>
        void Place(Figure f, float x, float y, float facing, bool shown)
        {
            f.Root.localPosition = new Vector3(x, k_Floor + y, 0f);
            f.Root.localScale = shown && Mathf.Abs(x) < m_Size.x / 2f - 0.08f ? new Vector3(facing, 1f, 1f) : Vector3.zero;
        }

        /// <summary>Legs and a little body bob for walking (phase in cycles); 0 amplitude stands still.</summary>
        static void Walk(Figure f, float phase, float amount)
        {
            float swing = 18f * amount * Mathf.Sin(phase * Mathf.PI * 2f);
            f.LegL.localRotation = Quaternion.Euler(0f, 0f, swing);
            f.LegR.localRotation = Quaternion.Euler(0f, 0f, -swing);
            f.Root.localPosition += Vector3.up * (0.02f * amount * Mathf.Abs(Mathf.Sin(phase * Mathf.PI * 2f)));
        }

        static void Arm(Transform arm, float degrees) => arm.localRotation = Quaternion.Euler(0f, 0f, degrees);

        /// <summary>A chop: the arm up slowly (0.6 s, ease-out), down fast (0.18 s, ease-in), back. 1 is up, about -0.7 at the hit.</summary>
        static float Chop(float t, float hit)
        {
            if (t < hit - 0.78f || t > hit + 0.5f)
                return 0f;
            if (t < hit - 0.18f)
                return Ease(Span(t, hit - 0.78f, hit - 0.18f));
            if (t < hit)
                return 1f - 1.7f * EaseIn(Span(t, hit - 0.18f, hit));
            return -0.7f * (1f - Ease(Span(t, hit, hit + 0.5f)));
        }

        /// <summary>
        /// A limb the axe takes at `cut`: its piece drops and turns (0.7 s, ease-in) and is gone; at `restore`
        /// the tinsmith's tin one grows back from the joint (0.35 s, ease-out).
        /// </summary>
        static void Limb(Transform joint, float rest, float t, float cut, float restore)
        {
            var piece = joint.GetChild(0);
            bool off = t >= cut && t < restore;
            float k = off ? EaseIn(Span(t, cut, cut + 0.7f)) : 0f;
            piece.localPosition = new Vector3(0f, rest - 0.5f * k, 0f);
            piece.localRotation = Quaternion.Euler(0f, 0f, 40f * k);
            piece.GetComponent<Renderer>().enabled = !(off && k >= 1f);
            joint.localScale = Vector3.one * (t >= restore ? Ease(Span(t, restore, restore + 0.35f)) : 1f);
        }

        /// <summary>Poses everything at time t (seconds since the lamp was lit). Pure: same t, same picture.</summary>
        public void Evaluate(float t)
        {
            Build();
            // ---- The lamp: up, a blink between acts, a slow breath, and out at the end.
            float light = Ease(Span(t, 0f, 1f)) * (1f - Ease(Span(t, 49f, 52f)));
            foreach (float cut in new[] { 13f, 25f, 37f })
                light *= 1f - 0.45f * Mathf.Sin(Mathf.PI * Span(t, cut - 0.3f, cut + 0.3f));
            light *= 1f + 0.03f * Mathf.Sin(t * Mathf.PI * 2f * 0.6f);
            if (m_Screen != null)
            {
                m_Screen.GetPropertyBlock(m_Block);
                m_Block.SetColor("_BaseColor", Color.Lerp(new Color(0.24f, 0.17f, 0.1f), m_Paper, light));
                m_Screen.SetPropertyBlock(m_Block);
            }
            if (m_Lamp != null)
                m_Lamp.intensity = m_LampIntensity * light;
            // Seen from the room the screen's +x is the viewer's left; the stage is mirrored so the play reads left to right.
            transform.Find("Puppets").localScale = light > 0.02f ? new Vector3(-1f, 1f, 1f) : Vector3.zero;

            var w = m_Woodman;
            // The limbs the axe takes and the tinsmith gives back (act 2 and 3).
            float[] cuts = { 17.5f, 19.5f, 21.5f, 23.5f };
            float[] fixes = { 28.2f, 30.2f, 32.2f, 34.2f };

            // ---- Act 1 (1-13): the woodman chops, the girl comes; they meet.
            // ---- Act 2 (13-25): the witch; each blow of the axe takes a limb.
            // ---- Act 3 (25-37): the tinsmith hammers him whole again, in tin: the funnel hat.
            // ---- Act 4 (37-49): rain; he slows and rusts with the axe up. The girl walks away.
            float wx, facing = 1f, walking = 0f, walkPhase = 0f;
            if (t < 4f)
            {
                wx = Mathf.Lerp(-1.3f, -0.55f, Ease(Span(t, 1f, 4f)));
                walking = t > 1f && t < 4f ? 1f - Span(t, 3.4f, 4f) : 0f;
                walkPhase = t * 1.4f;
                facing = -1f;
            }
            else if (t < 8f)
            {
                wx = -0.55f;
                facing = -1f;
            }
            else if (t < 13f)
            {
                wx = Mathf.Lerp(-0.55f, -0.12f, Ease(Span(t, 8f, 10.5f)));
                walking = t < 10.5f ? 1f - Span(t, 10f, 10.5f) : 0f;
                walkPhase = t * 1.4f;
            }
            else if (t < 25f)
            {
                wx = Mathf.Lerp(-0.12f, -0.5f, Ease(Span(t, 13.5f, 15.5f)));
                walking = t > 13.5f && t < 15.5f ? 1f : 0f;
                walkPhase = t * 1.4f;
                facing = t > 14f ? -1f : 1f;
            }
            else
            {
                wx = Mathf.Lerp(-0.5f, -0.15f, Ease(Span(t, 25f, 27f)));
                facing = t < 37f ? 1f : -1f;
            }
            Place(w, wx, 0f, facing, t > 0.9f);
            Walk(w, walkPhase, walking);
            w.Head.localRotation = Quaternion.Euler(0f, 0f, t > 10.5f && t < 13f ? -12f * Mathf.Sin(Mathf.PI * Span(t, 10.5f, 13f)) : 0f);

            // His right arm: chops at the tree (act 1, 2), still while mended (3), raised and slowing (4).
            float arm = -20f;
            foreach (float hit in new[] { 5.5f, 7f })
                arm += 150f * Chop(t, hit);
            foreach (float hit in cuts)
                arm += 150f * Chop(t, hit);
            if (t >= 37f)
            {
                // Raised, chopping ever slower until he stops with the axe up (as Dorothy found him).
                float slow = 1f - Ease(Span(t, 40f, 46f));
                float up = Ease(Span(t, 37.5f, 39f));
                arm = Mathf.Lerp(-20f, 140f, up) - 60f * slow * Mathf.Max(0f, Mathf.Sin((t - 39f) * 2.6f)) * Span(t, 39f, 39.2f);
            }
            Arm(w.ArmR, arm);
            Arm(w.ArmL, t >= 37f ? Mathf.Lerp(-10f, 120f, Ease(Span(t, 37.5f, 39f))) : -10f);

            // Limbs: legs at the hips, arms at the shoulders (the joints carry the pieces).
            Limb(w.LegL, -0.105f, t, cuts[0], fixes[0]);
            Limb(w.LegR, -0.105f, t, cuts[1], fixes[1]);
            Limb(w.ArmL, -0.085f, t, cuts[2], fixes[2]);
            // The right arm goes last, the axe with it; the tin arm brings it back.
            Limb(w.ArmR, -0.085f, t, cuts[3] + 0.05f, fixes[3]);
            m_Axe.localScale = t > cuts[3] + 0.4f && t < fixes[3] ? Vector3.zero : Vector3.one * (t >= fixes[3] ? Ease(Span(t, fixes[3], fixes[3] + 0.35f)) : 1f);
            m_Funnel.localScale = Vector3.one * Ease(Span(t, 35f, 35.6f));

            // ---- The girl: in from the right (act 1), out (act 2), away in the rain (act 4).
            var g = m_Girl;
            float gx;
            bool gShown = true;
            float gWalk = 0f;
            if (t < 13f)
            {
                gx = Mathf.Lerp(1.3f, 0.12f, Ease(Span(t, 5f, 9.5f)));
                gWalk = t > 5f && t < 9.5f ? 1f - Span(t, 9f, 9.5f) : 0f;
                gShown = t > 5f;
            }
            else if (t < 25f)
            {
                gx = Mathf.Lerp(0.12f, 1.3f, Ease(Span(t, 13.5f, 16f)));
                gWalk = t < 16f ? 1f : 0f;
                gShown = t < 16f;
            }
            else
            {
                gx = Mathf.Lerp(0.85f, 1.3f, Span(t, 42f, 48f));
                gWalk = t > 42f && t < 48f ? 0.6f : 0f;
                gShown = t > 41.5f && t < 48f;
            }
            Place(g, gx, 0f, t < 13f ? -1f : 1f, gShown);
            Walk(g, t * 1.5f, gWalk);
            g.Head.localRotation = Quaternion.Euler(0f, 0f, t > 10.5f && t < 13f ? -12f * Mathf.Sin(Mathf.PI * Span(t, 10.5f, 13f)) : 0f);
            Arm(g.ArmL, -8f);
            Arm(g.ArmR, 8f);

            // ---- The witch rises at the right, lifts her arm at each blow, sinks away.
            var witch = m_Witch;
            float rise = Ease(Span(t, 14f, 16f)) * (1f - EaseIn(Span(t, 24f, 25f)));
            Place(witch, 0.72f, Mathf.Lerp(-0.6f, 0f, rise), -1f, t > 13.9f && t < 25f);
            float spell = 0f;
            foreach (float hit in cuts)
                spell = Mathf.Max(spell, Mathf.Sin(Mathf.PI * Span(t, hit - 1f, hit + 0.2f)));
            Arm(witch.ArmR, -10f - 120f * spell);
            Arm(witch.ArmL, -6f);
            Walk(witch, 0f, 0f);

            // ---- The tinsmith and his anvil.
            var smith = m_Smith;
            float sx = t < 36f ? Mathf.Lerp(1.3f, 0.5f, Ease(Span(t, 25f, 27.5f))) : Mathf.Lerp(0.5f, 1.3f, Ease(Span(t, 36f, 37.5f)));
            Place(smith, sx, 0f, -1f, t > 25f && t < 37.5f);
            Walk(smith, t * 1.4f, (t > 25f && t < 27.5f) || t > 36f ? 1f : 0f);
            float hammer = 0f;
            foreach (float fix in fixes)
                hammer += Chop(t, fix - 0.2f);
            Arm(smith.ArmR, -15f - 130f * hammer);
            Arm(smith.ArmL, 20f);
            m_Anvil.localPosition = new Vector3(0.28f, k_Floor, 0f);
            m_Anvil.localScale = t > 26.5f && t < 37f ? Vector3.one * Ease(Span(t, 26.5f, 27f)) : Vector3.zero;

            // ---- Trees: there in acts 1 and 2.
            m_TreeA.localScale = t < 25f ? Vector3.one : Vector3.zero;
            m_TreeB.localScale = t < 25f ? Vector3.one : Vector3.zero;

            // ---- Rain: slanted streaks falling, thickening, act 4 only.
            float rain = Span(t, 37f, 39f) * (1f - Span(t, 49f, 50f));
            for (int i = 0; i < m_Drops.Count; i++)
            {
                var drop = m_Drops[i];
                bool on = rain > 0f && i < Mathf.CeilToInt(m_Drops.Count * rain);
                float seed = (i * 0.618f) % 1f;
                float fall = (t * 1.3f + seed) % 1f;
                float x = -m_Size.x / 2f + 0.1f + ((i * 0.37f) % 1f) * (m_Size.x - 0.2f) - fall * 0.18f;
                drop.localPosition = new Vector3(x, m_Size.y / 2f - 0.05f - fall * (m_Size.y - 0.1f), 0f);
                drop.localScale = on ? new Vector3(0.006f, 0.07f, 0.004f) : Vector3.zero;
            }
        }
    }
}
