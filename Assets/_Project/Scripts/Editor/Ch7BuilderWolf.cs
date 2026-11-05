using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using YBR.Gameplay;
using YBR.Narrative;

namespace YBR.EditorTools
{
    /// <summary>
    /// The Tripo wolf: clips worked out on its own skeleton by BeastGaitBake's paws and bends. 1.28 m long, 0.82 m at the shoulder, so a stride is short for its speed: a real gallop, each paw down
    /// about 30% of the cycle with a moment in the air, the back flexing once a cycle. Its right hind chain is named one bone along from its left (bone_90 is the hip), so its legs are listed here.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        const string k_WolfController = "Assets/_Project/Art/Graybox/Ch7_Wolf.controller";
        const string k_WolfMesh = "Assets/_Project/Art/Graybox/Ch7_WolfSkin.asset";
        const float k_WolfEyeAcross = 0.055f, k_WolfEyeUp = 0.975f, k_WolfEyeAhead = 0.51f;

        static readonly BeastRigSpec k_WolfRig = new()
        {
            Name = "Wolf",
            SpineBack = "Spine_1",
            Chest = "Head_0",
            Neck = "Head_1",
            Head = "Head_3",
            Ears = new[] { "bone_7", "bone_9" },
            Clips = new[]
            {
                new BeastClipSpec { State = "Idle", Cycle = 3.6f, OnGround = 1f, Drop = 0.02f, Bob = 0.005f, Sway = 1f },
                new BeastClipSpec { State = "Walk", Cycle = 0.72f, Stride = 1.15f, OnGround = k_BeastOnGroundWalk, LandsLeftHind = 0f, LandsLeftFore = 0.25f, LandsRightHind = 0.5f, LandsRightFore = 0.75f, LiftFore = 0.12f, LiftHind = 0.1f, Drop = 0.07f, ForeBack = 0.02f, HindBack = -0.05f, Blade = 14f, Bob = 0.01f, Rock = 0.8f, Sway = 1f },
                new BeastClipSpec { State = "Run", Cycle = 0.36f, Stride = 2.5f, OnGround = 0.3f, LandsLeftHind = 0f, LandsRightHind = 0.1f, LandsLeftFore = 0.45f, LandsRightFore = 0.55f, LiftFore = 0.22f, LiftHind = 0.2f, Drop = 0.09f, ForeBack = 0.02f, HindBack = -0.08f, Blade = 16f, Sway = 0.8f, NeckPitch = 8f },
            },
        };

        static RuntimeAnimatorController s_WolfGait;
        static Mesh s_WolfSkin;

        /// <summary>
        /// Tripo's automatic skin ties some of the hind paws to the tail's tip and to the fore paws, and some of each paw to the other side's, so a paw stretches into a spike as soon as its leg moves.
        /// A copy of the mesh with those ties undone, by where each vertex stands in the rest pose (rewritten in place each build): the source FBX stays as Tripo gave it.
        /// </summary>
        static Mesh WolfSkin(GameObject asset)
        {
            if (s_WolfSkin != null)
                return s_WolfSkin;
            int Limb(string bone)
            {
                if (bone.Contains("1_Right_Limb") || bone is "bone_90" or "bone_95") return 0;
                if (bone.Contains("1_Left_Limb") || bone == "bone_89") return 1;
                if (bone.Contains("0_Right_Limb") || bone is "bone_83" or "bone_81" or "bone_82" or "bone_77" or "bone_78" or "bone_79") return 2;
                if (bone.Contains("0_Left_Limb") || bone is "bone_71" or "bone_67" or "bone_68" or "bone_69") return 3;
                if (bone.Contains("Tail") || bone is "bone_96" or "bone_100") return 4;
                return -1;
            }
            bool Allowed(int limb, Vector3 at)
            {
                if (limb == 4)
                    return !(at.y < 0.4f && ((at.z > -0.46f && Mathf.Abs(at.x) > 0.05f) || Mathf.Abs(at.x) > 0.09f));
                if (limb < 0 || at.y >= 0.45f)
                    return true;
                bool hind = limb < 2, right = limb == 0 || limb == 2;
                if (hind && at.z < -0.46f && Mathf.Abs(at.x) < 0.1f)
                    return false;
                return hind == at.z < 0f && right == at.x > 0f;
            }
            var model = Object.Instantiate(asset);
            model.hideFlags = HideFlags.HideAndDontSave;
            model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var renderer = model.GetComponentInChildren<SkinnedMeshRenderer>();
            var bake = new Mesh();
            renderer.BakeMesh(bake, true);
            var rest = bake.vertices;
            var limbs = renderer.bones.Select(bone => Limb(bone.name)).ToArray();
            var source = renderer.sharedMesh;
            var counts = source.GetBonesPerVertex();
            var weights = source.GetAllBoneWeights();
            var newCounts = new byte[rest.Length];
            var kept = new List<BoneWeight1>(weights.Length);
            int start = 0, undone = 0;
            for (int v = 0; v < rest.Length; v++)
            {
                var at = renderer.transform.TransformPoint(rest[v]);
                int first = kept.Count, count = counts[v];
                float total = 0f;
                for (int i = 0; i < count; i++)
                    if (Allowed(limbs[weights[start + i].boneIndex], at))
                    {
                        kept.Add(weights[start + i]);
                        total += weights[start + i].weight;
                    }
                if (total <= 0.001f)
                {
                    // Nothing left: as it was.
                    for (int i = 0; i < count; i++)
                        kept.Add(weights[start + i]);
                    total = 1f;
                }
                else if (kept.Count - first < count)
                    undone++;
                for (int i = first; i < kept.Count; i++)
                {
                    var one = kept[i];
                    one.weight /= total;
                    kept[i] = one;
                }
                newCounts[v] = (byte)(kept.Count - first);
                start += count;
            }
            var mesh = Object.Instantiate(source);
            mesh.name = "Ch7_WolfSkin";
            using (var countArray = new Unity.Collections.NativeArray<byte>(newCounts, Unity.Collections.Allocator.Temp))
            using (var weightArray = new Unity.Collections.NativeArray<BoneWeight1>(kept.ToArray(), Unity.Collections.Allocator.Temp))
                mesh.SetBoneWeights(countArray, weightArray);
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(k_WolfMesh);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                mesh = existing;
                EditorUtility.SetDirty(mesh);
            }
            else
                AssetDatabase.CreateAsset(mesh, k_WolfMesh);
            Object.DestroyImmediate(bake);
            Object.DestroyImmediate(model);
            Debug.Log($"[YBR] Wolf skin: {undone} of {rest.Length} vertices had ties undone");
            s_WolfSkin = mesh;
            return mesh;
        }

        static BeastLeg[] WolfLegs(GameObject model)
        {
            BeastLeg Leg(bool fore, bool left, params string[] names)
            {
                var bones = names.Select(name => BeastBone(model, name) ?? throw new System.Exception($"Chapter 7: the wolf has no bone {name}")).ToArray();
                var leg = new BeastLeg { Upper = bones[0], Lower = bones[1], Foot = bones[2], Toe = bones[3], Tip = bones[4], Fore = fore, Left = left, Blade = fore ? bones[0].parent : null };
                leg.TipRest = leg.Tip.position;
                leg.FootRest = leg.Foot.position;
                leg.FootTurn = leg.Foot.rotation;
                leg.ToeRest = leg.Toe.position;
                leg.ToeTurn = leg.Toe.rotation;
                if (fore)
                {
                    var arm = leg.Upper.position - leg.Blade.position;
                    leg.BladeSign = Mathf.Sign((Quaternion.AngleAxis(10f, Vector3.right) * arm).z - arm.z);
                }
                return leg;
            }
            return new[]
            {
                Leg(false, true, "1_Left_Limb_0", "1_Left_Limb_1", "1_Left_Limb_2", "1_Left_Limb_3", "1_Left_Limb_4"),
                Leg(false, false, "bone_90", "1_Right_Limb_0", "1_Right_Limb_1", "1_Right_Limb_2", "1_Right_Limb_3"),
                Leg(true, true, "0_Left_Limb_0", "0_Left_Limb_1", "0_Left_Limb_2", "0_Left_Limb_3", "0_Left_Limb_4"),
                Leg(true, false, "0_Right_Limb_0", "0_Right_Limb_1", "0_Right_Limb_2", "0_Right_Limb_3", "0_Right_Limb_4"),
            };
        }

        /// <summary>Rewritten in place, so the GUIDs stay. Run bends its back once a cycle (BeastPose's rock is twice, for a trot): before the paws, which then find the ground from there.</summary>
        static RuntimeAnimatorController WolfGait(GameObject asset)
        {
            if (s_WolfGait != null)
                return s_WolfGait;
            var model = Object.Instantiate(asset);
            model.hideFlags = HideFlags.HideAndDontSave;
            model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (model.TryGetComponent<Animator>(out var animator))
                animator.enabled = false;
            var legs = WolfLegs(model);
            var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(k_WolfController)
                ?? UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(k_WolfController);
            var machine = controller.layers[0].stateMachine;
            foreach (var each in k_WolfRig.Clips)
            {
                bool gallop = each.State == "Run";
                var clip = BeastClip(model, k_WolfRig, $"Assets/_Project/Art/Graybox/Ch7_Wolf_{each.State}.anim", each.Cycle, phase =>
                {
                    if (gallop)
                    {
                        // Gathered as the hind paws land, stretched in the moment before them; the whole body rises into that moment.
                        float w = phase * Mathf.PI * 2f;
                        BeastBone(model, k_WolfRig.RootBone).position += Vector3.up * (0.035f * Mathf.Cos(w + 0.9f));
                        BeastTurn(BeastBone(model, k_WolfRig.RootBone), 5f * Mathf.Sin(w), 0f, 0f);
                        BeastTurn(BeastBone(model, "Spine_0"), -5f * Mathf.Sin(w + 0.4f), 0f, 0f);
                        BeastTurn(BeastBone(model, "Spine_1"), -5f * Mathf.Sin(w + 0.8f), 0f, 0f);
                    }
                    BeastPose(model, k_WolfRig, each, legs, phase);
                });
                var state = machine.states.Select(c => c.state).FirstOrDefault(st => st.name == each.State) ?? machine.AddState(each.State);
                state.motion = clip;
                if (each == k_WolfRig.Clips[0])
                    machine.defaultState = state;
            }
            EditorUtility.SetDirty(controller);
            Object.DestroyImmediate(model);
            s_WolfGait = controller;
            return controller;
        }

        /// <summary>A wolf beside a girl of 1.45 m. Solid: the capsule is Ch7Wolves.BodyAt's, kinematic, on the ignored layer. Its eyes' gleam on its head bone, off until it crouches.</summary>
        static Transform Ch7Wolf(string name, Transform parent, Vector3 feet, Quaternion facing)
        {
            var root = new GameObject(name) { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(parent);
            root.transform.SetPositionAndRotation(feet, facing);
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.direction = 2;
            capsule.center = new Vector3(0f, Ch7Wolves.k_BodyHeight, (Ch7Wolves.k_BodyFore - Ch7Wolves.k_BodyHind) * 0.5f);
            capsule.radius = Ch7Wolves.k_WolfRadius;
            capsule.height = Ch7Wolves.k_BodyFore + Ch7Wolves.k_BodyHind + 2f * Ch7Wolves.k_WolfRadius;
            root.AddComponent<Rigidbody>().isKinematic = true;

            // Not FigureModel: that makes a model Humanoid, and these clips are on its own bones.
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{k_CharacterArt}/Wolf/SK_Wolf.fbx");
            if (asset == null || ((ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(asset))).animationType != ModelImporterAnimationType.Generic)
                throw new System.Exception("Chapter 7: the wolf must be there and Generic");
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
            visual.name = "Visual";
            visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var skin = FigureMaterial("Wolf/SK_Wolf");
            foreach (var renderer in visual.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                renderer.sharedMaterial = skin;
                renderer.sharedMesh = WolfSkin(asset);
            }
            var animator = visual.GetComponent<Animator>();
            if (animator == null)
                animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = WolfGait(asset);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var gait = root.AddComponent<BeastGait>();
            gait.Configure(animator, BeastSpeed(k_WolfRig, "Walk"), null, null);
            gait.ConfigureRun(BeastSpeed(k_WolfRig, "Run"), 3f);
            var leap = root.AddComponent<BeastLeapPose>();
            var legs = WolfLegs(visual);
            Transform[] Pick(bool fore, System.Func<BeastLeg, Transform> part) => legs.Where(leg => leg.Fore == fore).Select(part).ToArray();
            leap.Configure(Pick(true, leg => leg.Upper), Pick(true, leg => leg.Lower), Pick(false, leg => leg.Upper), Pick(false, leg => leg.Lower));
            var head = BeastBone(visual, k_WolfRig.Head);
            leap.ConfigureHead(head);
            var paws = legs.Select(leg => leg.Foot).ToArray();

            var eyes = new List<Transform>();
            foreach (float side in new[] { -1f, 1f })
            {
                var world = root.transform.TransformPoint(new Vector3(side * k_WolfEyeAcross, k_WolfEyeUp, k_WolfEyeAhead));
                var mount = BoneMount($"Eye{(side < 0f ? "L" : "R")}", head, world, head.rotation);
                var gleam = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                gleam.name = "Gleam";
                Object.DestroyImmediate(gleam.GetComponent<Collider>());
                gleam.transform.SetParent(mount, false);
                gleam.GetComponent<Renderer>().sharedMaterial = Mat("Ch7_WolfEye", Color.white);
                gleam.SetActive(false);
                eyes.Add(gleam.transform);
            }
            root.AddComponent<Ch7WolfBody>().Configure(gait, leap, BeastBone(visual, "Tail_0"), BeastBone(visual, k_WolfRig.Neck), eyes.ToArray(), paws, paws.Select(paw => Quaternion.Inverse(root.transform.rotation) * paw.rotation).ToArray());

            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = k_IgnoreRaycastLayer;
            return root.transform;
        }
    }
}
