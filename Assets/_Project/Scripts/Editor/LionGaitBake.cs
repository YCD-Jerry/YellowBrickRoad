using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using YBR.Gameplay;

namespace YBR.EditorTools
{
    /// <summary>
    /// The Cowardly Lion's Walk and Idle, worked out on his own Tripo skeleton (N-34, the user: he limps; Tripo's preset lands his paws 9, 3, 9, 5 frames apart, fore stride half the hind,
    /// paw bones stiff, body still). Walk: left hind, left fore, right hind, right fore, a quarter of the cycle apart, each on the ground for 65% of it and all four the same stride, the
    /// shoulder blades, hips, spine, head and tail moving with it and the paws rolling heel to toe. Idle: square on all four, breathing. Rewritten in place each build, so their GUIDs stay.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        const float k_LionCycle = 0.8f;         // s
        const float k_LionStride = 1.25f;       // m a cycle
        const float k_LionOnGround = 0.65f;     // of the cycle
        const float k_LionDrop = 0.07f;         // m the body rides lower than the bind pose when he walks: the fore legs are straight in it
        const float k_LionIdleCycle = 4f;       // s
        /// <summary>Travel speed (m/s) his walk matches at 1x.</summary>
        const float k_LionWalkSpeed = k_LionStride / k_LionCycle;

        class LionLeg
        {
            public string Name;
            public Transform Upper, Lower, Foot, Toe, Tip, Blade;
            public float Lands;
            public bool Fore;
            public Vector3 TipRest, FootRest, ToeRest;
            public Quaternion FootTurn, ToeTurn;
            public float BladeSign;
        }

        static float LionLands(int leg, bool left) => leg == 1 ? (left ? 0f : 0.5f) : (left ? 0.25f : 0.75f);

        static LionLeg[] LionLegs(GameObject model)
        {
            var bones = model.GetComponentsInChildren<Transform>();
            Transform Bone(string suffix) => bones.First(t => t.name.EndsWith(suffix));
            var legs = new List<LionLeg>();
            foreach (int leg in new[] { 1, 0 })
                foreach (bool left in new[] { true, false })
                {
                    string side = left ? "Left" : "Right";
                    Transform Limb(int part) => Bone($"{leg}_{side}_Limb_{part}");
                    bool fore = leg == 0;
                    var each = new LionLeg
                    {
                        Name = $"{(fore ? "fore" : "hind")} {side}",
                        Upper = Limb(0),
                        Lower = Limb(1),
                        Foot = Limb(2),
                        Toe = fore ? null : Limb(3),
                        Tip = fore ? Limb(3) : Limb(4),
                        Blade = fore ? Limb(0).parent : null,
                        Lands = LionLands(leg, left),
                        Fore = fore,
                    };
                    each.TipRest = each.Tip.position;
                    each.FootRest = each.Foot.position;
                    each.FootTurn = each.Foot.rotation;
                    if (each.Toe != null)
                    {
                        each.ToeRest = each.Toe.position;
                        each.ToeTurn = each.Toe.rotation;
                    }
                    if (fore)
                    {
                        var arm = each.Upper.position - each.Blade.position;
                        each.BladeSign = Mathf.Sign((Quaternion.AngleAxis(10f, Vector3.right) * arm).z - arm.z);
                    }
                    legs.Add(each);
                }
            return legs.ToArray();
        }

        /// <summary>Where a paw is at a point of its own cycle, from its landing: forward of its rest, up, and how far the foot has rolled (up toward forward, degrees).</summary>
        static void LionPaw(float since, float lift, out float forward, out float up, out float roll)
        {
            float half = k_LionStride * k_LionOnGround * 0.5f;     // on the ground it moves back as fast as he goes forward, or it slides
            if (since < k_LionOnGround)
            {
                float u = since / k_LionOnGround;
                forward = half - 2f * half * u;
                up = 0f;
                roll = Mathf.Lerp(-8f, 30f, u * u);
                return;
            }
            float v = (since - k_LionOnGround) / (1f - k_LionOnGround);
            forward = -half + 2f * half * Mathf.SmoothStep(0f, 1f, v);
            up = lift * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(v, 0.8f)), 1.2f);
            roll = v < 0.35f ? Mathf.Lerp(30f, 55f, Mathf.SmoothStep(0f, 1f, v / 0.35f)) : Mathf.Lerp(55f, -8f, Mathf.SmoothStep(0f, 1f, (v - 0.35f) / 0.65f));
        }

        static void LionLegPose(LionLeg leg, float forward, float up, float roll)
        {
            var right = Vector3.right;
            var footRoll = Quaternion.AngleAxis(roll, right);
            var tip = leg.TipRest + new Vector3(0f, up, forward);
            Vector3 foot;
            Quaternion toeRoll = Quaternion.identity;
            if (leg.Toe != null)
            {
                // The toes stay flat as the heel comes up, then follow it off the ground.
                toeRoll = Quaternion.AngleAxis(Mathf.Max(0f, roll - 10f) * 0.8f, right);
                var ankle = tip - toeRoll * (leg.TipRest - leg.ToeRest);
                foot = ankle - footRoll * (leg.ToeRest - leg.FootRest);
            }
            else
                foot = tip - footRoll * (leg.TipRest - leg.FootRest);
            BeastFootPlant.Solve(leg.Upper, leg.Lower, leg.Foot, foot, leg.Fore ? Vector3.back : Vector3.forward);
            leg.Foot.rotation = footRoll * leg.FootTurn;
            if (leg.Toe != null)
                leg.Toe.rotation = toeRoll * leg.ToeTurn;
        }

        static Transform LionBone(GameObject model, string name) => model.GetComponentsInChildren<Transform>().First(t => t.name.EndsWith(name));

        static void LionTurn(Transform bone, float pitch, float yaw, float roll) => bone.rotation = Quaternion.Euler(pitch, yaw, roll) * bone.rotation;

        static void LionTail(GameObject model, float angle, float lag)
        {
            for (int i = 0; i < 3; i++)
                LionTurn(LionBone(model, $"Tail_{i}"), 0f, Mathf.Sin(angle - lag * i) * (4f + 2.5f * i), 0f);
        }

        static void LionWalkPose(GameObject model, LionLeg[] legs, float phase)
        {
            float w = phase * Mathf.PI * 2f;
            // Hips: two dips a cycle, across to the side bearing weight, turning with the hind legs.
            var root = LionBone(model, "::Root");
            root.position += new Vector3(0.012f * Mathf.Sin(w), -k_LionDrop + 0.012f * Mathf.Cos(2f * w + 0.6f), 0f);
            LionTurn(root, 0.8f * Mathf.Cos(2f * w), 1.5f * Mathf.Sin(w), 1.6f * Mathf.Sin(w + 0.5f));
            // The spine turns back against them, a quarter behind, and the shoulders dip in their own time; the head rides level.
            LionTurn(LionBone(model, "Spine_1"), 0f, -1.2f * Mathf.Sin(w), 0f);
            LionTurn(LionBone(model, "Head_0"), 1.2f * Mathf.Cos(2f * w + 1.6f), -1.5f * Mathf.Sin(w - 0.8f), -0.8f * Mathf.Sin(w));
            LionTurn(LionBone(model, "Head_2"), -2.2f * Mathf.Cos(2f * w + 1f), 1.5f * Mathf.Sin(w - 0.8f), 0f);
            LionTail(model, w, 0.7f);
            foreach (var leg in legs)
            {
                LionPaw(Mathf.Repeat(phase - leg.Lands, 1f), leg.Fore ? 0.15f : 0.13f, out float forward, out float up, out float roll);
                // The shoulder blade swings with its arm, the reach a straight fore leg has not got.
                if (leg.Blade != null)
                    leg.Blade.rotation = Quaternion.AngleAxis(leg.BladeSign * 18f * forward / (k_LionStride * k_LionOnGround * 0.5f), Vector3.right) * leg.Blade.rotation;
                // A straight fore leg reaches less far ahead than behind: its paws work a little further back.
                LionLegPose(leg, leg.Fore ? forward - 0.14f : forward, up, roll);
            }
        }

        static void LionIdlePose(GameObject model, LionLeg[] legs, float phase)
        {
            float w = phase * Mathf.PI * 2f;
            var root = LionBone(model, "::Root");
            root.position += Vector3.up * (-0.04f + 0.006f * Mathf.Sin(2f * w));
            LionTurn(LionBone(model, "Head_0"), 0.7f * Mathf.Sin(2f * w), 0f, 0f);
            LionTurn(LionBone(model, "Head_2"), -0.7f * Mathf.Sin(2f * w) + 1.2f * Mathf.Sin(w + 1f), 2.5f * Mathf.Sin(w), 0f);
            LionTail(model, w, 0.9f);
            foreach (var leg in legs)
                LionLegPose(leg, 0f, 0f, 0f);
        }

        static AnimationClip LionClip(GameObject model, string path, float length, System.Action<float> pose)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.ClearCurves();
            clip.frameRate = 30f;
            var bones = LionBone(model, "::Root").GetComponentsInChildren<Transform>();
            var root = bones[0];
            var restRotation = bones.Select(b => b.localRotation).ToArray();
            var restPosition = bones.Select(b => b.localPosition).ToArray();
            int frames = Mathf.RoundToInt(length * 30f);
            var turns = bones.Select(_ => new Quaternion[frames]).ToArray();
            var rootAt = new Vector3[frames];
            for (int f = 0; f < frames; f++)
            {
                for (int b = 0; b < bones.Length; b++)
                    bones[b].SetLocalPositionAndRotation(restPosition[b], restRotation[b]);
                pose((float)f / frames);
                rootAt[f] = root.localPosition;
                for (int b = 0; b < bones.Length; b++)
                {
                    var q = bones[b].localRotation;
                    if (f > 0 && Quaternion.Dot(q, turns[b][f - 1]) < 0f)
                        q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                    turns[b][f] = q;
                }
            }
            for (int b = 0; b < bones.Length; b++)
                bones[b].SetLocalPositionAndRotation(restPosition[b], restRotation[b]);
            void Curve(string bonePath, string property, System.Func<int, float> value)
            {
                var keys = new Keyframe[frames + 1];
                float dt = length / frames;
                for (int f = 0; f <= frames; f++)
                {
                    float slope = (value((f + 1) % frames) - value((f - 1 + frames) % frames)) / (2f * dt);
                    keys[f] = new Keyframe(f * dt, value(f % frames), slope, slope);
                }
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(bonePath, typeof(Transform), property), new AnimationCurve(keys));
            }
            for (int b = 0; b < bones.Length; b++)
            {
                string bonePath = AnimationUtility.CalculateTransformPath(bones[b], model.transform);
                var track = turns[b];
                // The end of the loop on the same side as its start.
                if (Quaternion.Dot(track[0], track[frames - 1]) < 0f)
                    Debug.LogWarning($"[YBR] Lion clip: {bones[b].name} turns right round in a loop");
                Curve(bonePath, "m_LocalRotation.x", f => track[f].x);
                Curve(bonePath, "m_LocalRotation.y", f => track[f].y);
                Curve(bonePath, "m_LocalRotation.z", f => track[f].z);
                Curve(bonePath, "m_LocalRotation.w", f => track[f].w);
            }
            string rootPath = AnimationUtility.CalculateTransformPath(root, model.transform);
            Curve(rootPath, "m_LocalPosition.x", f => rootAt[f].x);
            Curve(rootPath, "m_LocalPosition.y", f => rootAt[f].y);
            Curve(rootPath, "m_LocalPosition.z", f => rootAt[f].z);
            clip.EnsureQuaternionContinuity();
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        /// <summary>Bakes the Lion's two clips from his rigged model, unturned at the origin.</summary>
        static void BakeLionGait(GameObject asset, out AnimationClip walk, out AnimationClip idle)
        {
            var model = Object.Instantiate(asset);
            model.hideFlags = HideFlags.HideAndDontSave;
            model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (model.TryGetComponent<Animator>(out var animator))
                animator.enabled = false;
            var legs = LionLegs(model);
            walk = LionClip(model, "Assets/_Project/Art/Graybox/Ch4_CowardlyLion_Walk.anim", k_LionCycle, phase => LionWalkPose(model, legs, phase));
            idle = LionClip(model, "Assets/_Project/Art/Graybox/Ch4_CowardlyLion_Idle.anim", k_LionIdleCycle, phase => LionIdlePose(model, legs, phase));
            Object.DestroyImmediate(model);
        }
    }
}
