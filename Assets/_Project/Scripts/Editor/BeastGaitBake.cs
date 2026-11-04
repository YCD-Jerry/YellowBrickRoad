using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using YBR.Gameplay;

namespace YBR.EditorTools
{
    /// <summary>
    /// The four-legged beasts' clips, worked out on their own Tripo skeletons (N-34, the user: the Lion limps; Tripo's preset lands his paws 9, 3, 9, 5 frames apart, fore stride half the
    /// hind, paw bones stiff, body still; the Kalidah's is no better). Each paw follows a path from a table (when it lands, how long it stays down, how far it travels), the legs reach it by
    /// two-bone IK, the paws roll heel to toe, and shoulder blades, hips, spine, head and tail move with the step. Rewritten in place each build, so their GUIDs stay.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        /// <summary>One clip of a beast. On the ground a paw moves back as fast as the beast goes forward: the distance it travels is Stride x OnGround.</summary>
        class BeastClipSpec
        {
            public string State;
            public float Cycle, Stride, OnGround;
            public float LandsLeftHind, LandsRightHind, LandsLeftFore, LandsRightFore;
            public float LiftFore, LiftHind;
            public float Drop;              // m the body rides below its rest
            public float ForeBack, HindBack;    // m the paws work behind their rest
            public float Blade;             // degrees the shoulder blades swing at the end of the stride
            public float Bob, Rock, Sway;   // m up and down twice a cycle, degrees of nose-down and back twice a cycle, a scale for the sideways roll and turn
            public float NeckPitch, HeadPitch;  // degrees held throughout (positive: down)
            public float BodyPitch;
            public float SpeedAtOne => Stride / Cycle;
        }

        class BeastRigSpec
        {
            public string Name;
            public string SpineBack, Chest, Neck, Head;
            public int[] Hind = { 0, 1, 2, 3, 4 };      // upper, lower, foot, toe, tip: which Limb_n each is
            public int[] Fore = { 0, 1, 2, -1, 3 };     // no toe
            public bool MirrorLeftLegs;     // the bind pose has one side caught mid-stride: stand the right legs as the left
            public float Scale = 1f;        // of the figure in its chapter, for its speeds
            public string RootBone = "::Root";
            public string[] Tails = { "Tail_0", "Tail_1", "Tail_2" };
            public string[] Ears = { };
            // A rig named by hand, not Tripo's Limb_n: upper, lower, foot, toe with {0} for L or R; no tip bone, so where the toes end is given from the last bone; no blade bone.
            public string[] HindNames, ForeNames;
            public Vector3 HindTip, ForeTip;
            public BeastClipSpec[] Clips;
        }

        const float k_BeastOnGroundWalk = 0.65f;

        static readonly BeastRigSpec k_LionRig = new()
        {
            Name = "CowardlyLion",
            SpineBack = "Spine_1",
            Chest = "Head_0",
            Neck = "Head_2",
            Clips = new[]
            {
                new BeastClipSpec { State = "Idle", Cycle = 4f, OnGround = 1f, Drop = 0.04f, Bob = 0.006f, Sway = 1f, LiftFore = 0f, LiftHind = 0f },
                new BeastClipSpec { State = "Walk", Cycle = 0.8f, Stride = 1.25f, OnGround = k_BeastOnGroundWalk, LandsLeftHind = 0f, LandsLeftFore = 0.25f, LandsRightHind = 0.5f, LandsRightFore = 0.75f, LiftFore = 0.15f, LiftHind = 0.13f, Drop = 0.085f, ForeBack = 0.14f, Blade = 12f, Bob = 0.012f, Rock = 0.8f, Sway = 1f },
                new BeastClipSpec { State = "Run", Cycle = 0.36f, Stride = 2f, OnGround = 0.42f, LandsLeftHind = 0f, LandsRightFore = 0.03f, LandsRightHind = 0.5f, LandsLeftFore = 0.53f, LiftFore = 0.24f, LiftHind = 0.22f, Drop = 0.1f, ForeBack = 0.12f, Blade = 12f, Bob = 0.03f, Rock = 2.5f, Sway = 1.3f },
            },
        };

        static readonly BeastRigSpec k_KalidahRig = new()
        {
            Name = "Kalidah",
            SpineBack = "Spine_1",
            Chest = "Spine_2",
            Neck = "Head_0",
            Head = "Head_1",
            Fore = new[] { 0, 2, 5, -1, 6 },
            MirrorLeftLegs = true,
            Scale = k_KalidahScale,
            Clips = new[]
            {
                new BeastClipSpec { State = "Idle", Cycle = 3.4f, OnGround = 1f, Drop = 0.05f, Bob = 0.008f, Sway = 1f, HindBack = 0.08f },
                new BeastClipSpec { State = "Walk", Cycle = 0.85f, Stride = 1.1f, OnGround = k_BeastOnGroundWalk, LandsLeftHind = 0f, LandsLeftFore = 0.25f, LandsRightHind = 0.5f, LandsRightFore = 0.75f, LiftFore = 0.14f, LiftHind = 0.12f, Drop = 0.08f, ForeBack = 0.06f, HindBack = 0.08f, Blade = 12f, Bob = 0.012f, Rock = 0.8f, Sway = 1f },
                new BeastClipSpec { State = "Run", Cycle = 0.4f, Stride = 1.9f, OnGround = 0.42f, LandsLeftHind = 0f, LandsRightFore = 0.03f, LandsRightHind = 0.5f, LandsLeftFore = 0.53f, LiftFore = 0.22f, LiftHind = 0.2f, Drop = 0.1f, ForeBack = 0.06f, HindBack = 0.08f, Blade = 12f, Bob = 0.03f, Rock = 2.5f, Sway = 1.3f },
                // Belly low, head out level on a stretched neck, one paw at a time and most of them down, the shoulder blades working high over the back.
                new BeastClipSpec { State = "Stalk", Cycle = 1.1f, Stride = 0.7f, OnGround = 0.8f, LandsLeftHind = 0f, LandsLeftFore = 0.25f, LandsRightHind = 0.5f, LandsRightFore = 0.75f, LiftFore = 0.07f, LiftHind = 0.05f, Drop = 0.34f, ForeBack = -0.05f, HindBack = 0.12f, Blade = 20f, Bob = 0.012f, Rock = 1f, Sway = 1.6f, NeckPitch = 26f, HeadPitch = -14f, BodyPitch = 3f },
            },
        };

        // Toto (the measures: docs/reviews/toto-20261104): his hand-keyed clips moved the paws at 31-47% of the body's speed. His legs are 17 cm and his fore legs stand straight, so the
        // paws cover what those legs can: he rides a little lower and shortens the time down as he speeds up. Walk and Trot and Run keep the hind legs in step, so they blend.
        static readonly BeastRigSpec k_TotoRig = new()
        {
            Name = "Toto",
            RootBone = "root",
            SpineBack = "spine",
            Chest = "chest",
            Neck = "neck",
            Tails = new[] { "tail.1", "tail.2", "tail.3", "tail.4" },
            Ears = new[] { "ear.L", "ear.R" },
            HindNames = new[] { "thigh.{0}", "shin.{0}", "hindfoot.{0}", "hindpaw.{0}" },
            ForeNames = new[] { "upperarm.{0}", "forearm.{0}", "frontpaw.{0}", null },
            HindTip = new Vector3(0f, -0.007f, 0.035f),
            ForeTip = new Vector3(0f, -0.015f, 0.035f),
            Clips = new[]
            {
                TotoClip(0, 0.55f, 0f, 0.25f, 0.75f, 0.03f, 0.003f, 0.8f, 0.5f),
                TotoClip(1, 0.4f, 0f, 0.53f, 0.03f, 0.04f, 0.006f, 1.5f, 0.7f),
                TotoClip(2, 0.27f, 0f, 0.54f, 0.04f, 0.05f, 0.012f, 2.5f, 1f),
            },
        };

        static BeastClipSpec TotoClip(int gait, float onGround, float leftHind, float leftFore, float rightFore, float lift, float bob, float rock, float sway)
        {
            var (name, stride, cycle) = CompanionAnimator.Gaits[gait];
            return new BeastClipSpec { State = name, Cycle = cycle, Stride = stride, OnGround = onGround, LandsLeftHind = leftHind, LandsRightHind = leftHind + 0.5f, LandsLeftFore = leftFore, LandsRightFore = rightFore, LiftFore = lift, LiftHind = lift, Drop = 0.035f, ForeBack = 0.015f, Bob = bob, Rock = rock, Sway = sway };
        }

        class BeastLeg
        {
            public Transform Upper, Lower, Foot, Toe, Tip, Blade;
            public bool Fore, Left;
            public Vector3 TipRest, FootRest, ToeRest;
            public Quaternion FootTurn, ToeTurn;
            public float BladeSign;
        }

        static float Lands(BeastClipSpec clip, BeastLeg leg) => leg.Fore ? (leg.Left ? clip.LandsLeftFore : clip.LandsRightFore) : (leg.Left ? clip.LandsLeftHind : clip.LandsRightHind);

        static Transform BeastBone(GameObject model, string suffix) => model.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.EndsWith(suffix));

        /// <summary>Stands the right legs as the left, mirrored: each bone of the chain turned to point the way its partner does. The rig's bind pose has them caught mid-stride.</summary>
        static void MirrorRightLegs(GameObject model)
        {
            foreach (int leg in new[] { 0, 1 })
                for (int part = 0; ; part++)
                {
                    var right = BeastBone(model, $"{leg}_Right_Limb_{part}");
                    var rightNext = BeastBone(model, $"{leg}_Right_Limb_{part + 1}");
                    var left = BeastBone(model, $"{leg}_Left_Limb_{part}");
                    var leftNext = BeastBone(model, $"{leg}_Left_Limb_{part + 1}");
                    if (right == null || rightNext == null || left == null || leftNext == null)
                        break;
                    var want = leftNext.position - left.position;
                    want.x = -want.x;
                    right.rotation = Quaternion.FromToRotation(rightNext.position - right.position, want) * right.rotation;
                }
        }

        static BeastLeg[] BeastLegs(GameObject model, BeastRigSpec rig)
        {
            var legs = new List<BeastLeg>();
            foreach (int kind in new[] { 1, 0 })
                foreach (bool left in new[] { true, false })
                {
                    string side = left ? "Left" : "Right";
                    bool fore = kind == 0;
                    var parts = fore ? rig.Fore : rig.Hind;
                    var names = fore ? rig.ForeNames : rig.HindNames;
                    Transform Limb(int part)
                    {
                        if (names != null)
                            return part >= names.Length || names[part] == null ? null : BeastBone(model, string.Format(names[part], left ? "L" : "R"));
                        return parts[part] < 0 ? null : BeastBone(model, $"{kind}_{side}_Limb_{parts[part]}");
                    }
                    var each = new BeastLeg { Upper = Limb(0), Lower = Limb(1), Foot = Limb(2), Toe = Limb(3), Fore = fore, Left = left };
                    each.Tip = names != null ? each.Toe ?? each.Foot : Limb(4);
                    each.Blade = fore && names == null ? each.Upper.parent : null;
                    each.TipRest = each.Tip.position + (names == null ? Vector3.zero : fore ? rig.ForeTip : rig.HindTip);
                    each.FootRest = each.Foot.position;
                    each.FootTurn = each.Foot.rotation;
                    if (each.Toe != null)
                    {
                        each.ToeRest = each.Toe.position;
                        each.ToeTurn = each.Toe.rotation;
                    }
                    if (each.Blade != null)
                    {
                        var arm = each.Upper.position - each.Blade.position;
                        each.BladeSign = Mathf.Sign((Quaternion.AngleAxis(10f, Vector3.right) * arm).z - arm.z);
                    }
                    legs.Add(each);
                }
            return legs.ToArray();
        }

        /// <summary>Where a paw is at a point of its own cycle, from its landing: forward of its rest, up, and how far the foot has rolled (up toward forward, degrees).</summary>
        static void BeastPaw(BeastClipSpec clip, float since, float lift, out float forward, out float up, out float roll)
        {
            float half = clip.Stride * clip.OnGround * 0.5f;
            if (since < clip.OnGround)
            {
                float u = since / clip.OnGround;
                forward = half - 2f * half * u;
                up = 0f;
                roll = half > 0f ? Mathf.Lerp(-5f, 30f, u * u) : 0f;
                return;
            }
            float v = (since - clip.OnGround) / (1f - clip.OnGround);
            forward = -half + 2f * half * Mathf.SmoothStep(0f, 1f, v);
            up = lift * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(v, 0.8f)), 1.2f);
            roll = v < 0.35f ? Mathf.Lerp(30f, 55f, Mathf.SmoothStep(0f, 1f, v / 0.35f)) : Mathf.Lerp(55f, -5f, Mathf.SmoothStep(0f, 1f, (v - 0.35f) / 0.65f));
        }

        static void BeastLegPose(BeastLeg leg, float forward, float up, float roll)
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

        static void BeastTurn(Transform bone, float pitch, float yaw, float roll)
        {
            if (bone != null)
                bone.rotation = Quaternion.Euler(pitch, yaw, roll) * bone.rotation;
        }

        static void BeastPose(GameObject model, BeastRigSpec rig, BeastClipSpec clip, BeastLeg[] legs, float phase)
        {
            float w = phase * Mathf.PI * 2f;
            bool moving = clip.Stride > 0f;
            float sway = clip.Sway;
            // Hips: two dips a cycle, across to the side bearing weight, turning with the hind legs. Standing, the same bones only breathe.
            var root = BeastBone(model, rig.RootBone);
            root.position += new Vector3(moving ? 0.012f * sway * Mathf.Sin(w) : 0f, -clip.Drop + clip.Bob * Mathf.Cos(2f * w + 0.6f), 0f);
            if (moving)
                BeastTurn(root, clip.BodyPitch + clip.Rock * Mathf.Cos(2f * w), 1.5f * sway * Mathf.Sin(w), 1.6f * sway * Mathf.Sin(w + 0.5f));
            // The spine turns back against them, a quarter behind, and the shoulders dip in their own time; the head rides level.
            BeastTurn(BeastBone(model, rig.SpineBack), 0f, moving ? -1.2f * sway * Mathf.Sin(w) : 0f, 0f);
            BeastTurn(BeastBone(model, rig.Chest), (moving ? 1.2f : 0.7f) * Mathf.Cos(2f * w + 1.6f), moving ? -1.5f * sway * Mathf.Sin(w - 0.8f) : 0f, moving ? -0.8f * sway * Mathf.Sin(w) : 0f);
            BeastTurn(BeastBone(model, rig.Neck), clip.NeckPitch + (moving ? -2.2f : -0.7f) * Mathf.Cos(2f * w + 1f), moving ? 1.5f * sway * Mathf.Sin(w - 0.8f) : 2.5f * Mathf.Sin(w), 0f);
            if (rig.Head != null)
                BeastTurn(BeastBone(model, rig.Head), clip.HeadPitch, 0f, 0f);
            for (int i = 0; i < rig.Tails.Length; i++)
                BeastTurn(BeastBone(model, rig.Tails[i]), 0f, Mathf.Sin(w - (moving ? 0.7f : 0.9f) * i) * (4f + 2.5f * i), 0f);
            // Ears lag the bounce, swinging out from the head.
            foreach (var name in rig.Ears)
            {
                var ear = BeastBone(model, name);
                BeastTurn(ear, 0f, 0f, Mathf.Sign(ear.position.x) * 3f * clip.Rock * Mathf.Cos(2f * w - 1.6f));
            }
            foreach (var leg in legs)
            {
                BeastPaw(clip, Mathf.Repeat(phase - Lands(clip, leg), 1f), leg.Fore ? clip.LiftFore : clip.LiftHind, out float forward, out float up, out float roll);
                // The shoulder blade swings with its arm, the reach a straight fore leg has not got.
                if (leg.Blade != null && moving)
                    leg.Blade.rotation = Quaternion.AngleAxis(leg.BladeSign * clip.Blade * forward / (clip.Stride * clip.OnGround * 0.5f), Vector3.right) * leg.Blade.rotation;
                // A straight fore leg reaches less far ahead than behind: its paws work a little further back.
                BeastLegPose(leg, forward - (leg.Fore ? clip.ForeBack : clip.HindBack), up, roll);
            }
        }

        static AnimationClip BeastClip(GameObject model, BeastRigSpec rig, string path, float length, System.Action<float> pose)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.ClearCurves();
            clip.frameRate = 60f;
            var bones = BeastBone(model, rig.RootBone).GetComponentsInChildren<Transform>();
            var root = bones[0];
            var restRotation = bones.Select(b => b.localRotation).ToArray();
            var restPosition = bones.Select(b => b.localPosition).ToArray();
            int frames = Mathf.Max(16, Mathf.RoundToInt(length * 60f));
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

        static BeastRigSpec BeastRig(string name) => name == k_LionRig.Name ? k_LionRig : name == k_KalidahRig.Name ? k_KalidahRig : null;

        /// <summary>Bakes all of a beast's clips from its rigged model, unturned at the origin, and gives its controller a state for each; the first is where it starts.</summary>
        static UnityEditor.Animations.AnimatorController BakeBeastController(GameObject asset, BeastRigSpec rig, string controllerPath)
        {
            var model = Object.Instantiate(asset);
            model.hideFlags = HideFlags.HideAndDontSave;
            model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (model.TryGetComponent<Animator>(out var animator))
                animator.enabled = false;
            if (rig.MirrorLeftLegs)
                MirrorRightLegs(model);
            var legs = BeastLegs(model, rig);
            var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(controllerPath)
                ?? UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var machine = controller.layers[0].stateMachine;
            foreach (var each in rig.Clips)
            {
                var clip = BeastClip(model, rig, $"Assets/_Project/Art/Graybox/Ch4_{rig.Name}_{each.State}.anim", each.Cycle, phase => BeastPose(model, rig, each, legs, phase));
                var state = machine.states.Select(c => c.state).FirstOrDefault(st => st.name == each.State) ?? machine.AddState(each.State);
                state.motion = clip;
                if (each == rig.Clips[0])
                    machine.defaultState = state;
            }
            EditorUtility.SetDirty(controller);
            Object.DestroyImmediate(model);
            return controller;
        }

        /// <summary>
        /// Bakes Toto's moving clips next to his model and puts them in his blend tree, in place, so every chapter has them at once with no rebuild.
        /// Not in a chapter's build: he belongs to none. Run again if SK_Toto.fbx is exported again.
        /// </summary>
        [MenuItem("YBR/Build/Toto Gait")]
        static void BakeTotoGait()
        {
            var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CharacterArt.TotoModelPath));
            model.hideFlags = HideFlags.HideAndDontSave;
            model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (model.TryGetComponent<Animator>(out var animator))
                animator.enabled = false;
            var legs = BeastLegs(model, k_TotoRig);
            foreach (var each in k_TotoRig.Clips)
                BeastClip(model, k_TotoRig, $"{CharacterArt.TotoFolder}/Toto_{each.State}.anim", each.Cycle, phase => BeastPose(model, k_TotoRig, each, legs, phase));
            Object.DestroyImmediate(model);
            AssetDatabase.SaveAssets();
            var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(CharacterArt.TotoControllerPath);
            var tree = (UnityEditor.Animations.BlendTree)controller.layers[0].stateMachine.states.First(c => c.state.name == "Locomotion").state.motion;
            CharacterArt.FillTotoLocomotion(tree);
            EditorUtility.SetDirty(tree);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("[YBR] Toto gait baked");
        }

        /// <summary>Gives a figure its gait speeds and its paws' planting, from the clips baked for it. The model must stand in its Idle's first frame.</summary>
        static void ConfigureBeastFeet(GameObject root, GameObject model, Animator animator, BeastRigSpec rig)
        {
            var idle = AssetDatabase.LoadAssetAtPath<AnimationClip>($"Assets/_Project/Art/Graybox/Ch4_{rig.Name}_Idle.anim");
            if (idle != null)
                idle.SampleAnimation(model, 0f);
            var legs = BeastLegs(model, rig);
            var plantLegs = legs.Select(leg => new BeastFootPlant.Leg { Upper = leg.Upper, Lower = leg.Lower, Foot = leg.Foot, Tip = leg.Tip, StandingHeight = leg.Tip.position.y - root.transform.position.y, Fore = leg.Fore }).ToArray();
            var timings = rig.Clips.Where(c => c.Stride > 0f).Select(c => new BeastFootPlant.Timing { State = c.State, OnGround = c.OnGround, Lands = legs.Select(leg => Lands(c, leg)).ToArray() }).ToArray();
            root.AddComponent<BeastFootPlant>().Configure(animator, plantLegs, timings);
        }

        static float BeastSpeed(BeastRigSpec rig, string state) => rig.Clips.First(c => c.State == state).SpeedAtOne * rig.Scale;
    }
}
