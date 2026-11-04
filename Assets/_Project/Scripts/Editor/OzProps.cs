using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using YBR.Gameplay;

namespace YBR.EditorTools
{
    /// <summary>
    /// Props and figures more than one chapter places (plain geometry until their models arrive). The
    /// Scarecrow here is Chapter 2's stand-in (Ch2Builder.BuildScarecrow) with his feet at the pivot
    /// and his legs already free, for the chapters after he comes down off his pole; Chapter 2 still
    /// builds its own, on the pole, so its scene is unchanged. Swap both for the Tripo model (ART-132)
    /// in one place when it comes.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        const string k_TinWoodmanModel = "TinWoodman/SK_TinWoodman";

        /// <summary>
        /// The Tripo Tin Woodman (ART-134; SK_TinWoodman, 1.8 m, Mixamo bones) under `root`, whose pivot is at
        /// his feet: Humanoid through the story-figure pipeline (the shared Idle/Walk/Run controller,
        /// HumanoidAnimator driven by his agent, FootGrounder), on the ignored layer, his texture a little
        /// cooler and more metal (it comes in creamy). Null when the model isn't imported, and the caller
        /// keeps its boxes. Chapters 3 and 4 both place him through this.
        /// </summary>
        static GameObject TinWoodmanModel(Transform root)
        {
            var asset = FigureModel($"{k_CharacterArt}/{k_TinWoodmanModel}.fbx");
            if (asset == null)
                return null;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, root);
            model.name = "Model";
            model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            ConfigureStoryFigureAnimation(root.gameObject, model);
            var skin = FigureMaterial(k_TinWoodmanModel);
            skin.SetColor("_BaseColor", new Color(0.8f, 0.86f, 0.96f));
            skin.SetFloat("_Metallic", 0.55f);
            skin.SetFloat("_Smoothness", 0.55f);
            EditorUtility.SetDirty(skin);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterial = skin;
            foreach (var child in model.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            return model;
        }

        /// <summary>
        /// A child of `bone` that keeps world size 1 (Mixamo bones carry the skeleton's x0.01 import scale),
        /// placed at `world` and turned to `rotation`: where props and markers ride on a rigged figure.
        /// </summary>
        static Transform BoneMount(string name, Transform bone, Vector3 world, Quaternion rotation)
        {
            var mount = new GameObject(name) { layer = k_IgnoreRaycastLayer }.transform;
            mount.SetParent(bone, false);
            mount.SetPositionAndRotation(world, rotation);
            var scale = bone.lossyScale;
            mount.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            return mount;
        }

        const string k_ScarecrowModel = "Scarecrow/SK_Scarecrow";

        /// <summary>
        /// The Tripo Scarecrow (ART-132; SK_Scarecrow, 1.7 m, Mixamo bones, a blank sack face) under `root`,
        /// whose pivot is at his feet: Humanoid through the story-figure pipeline, on the ignored layer, with
        /// his painted face as a FaceExpression decal on his head bone (ART-132F, YBR/FaceDecal, multiplied
        /// over the sack). The box stand-in under `standIn` goes dark (its pivots may stay for a director).
        /// Null when the model isn't imported, and the caller keeps its boxes. Chapters 2 to 5 place him
        /// through this.
        /// </summary>
        static GameObject ScarecrowModel(Transform root, Transform standIn)
        {
            var asset = FigureModel($"{k_CharacterArt}/{k_ScarecrowModel}.fbx");
            if (asset == null)
                return null;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, root);
            model.name = "Model";
            model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            ConfigureStoryFigureAnimation(root.gameObject, model);
            var skin = FigureMaterial(k_ScarecrowModel);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterial = skin;
            if (standIn != null)
                foreach (var renderer in standIn.GetComponentsInChildren<Renderer>(true))
                    renderer.enabled = false;

            // The face: a small quad just in front of the sack, on the head bone so it turns with him.
            var animator = model.GetComponent<Animator>();
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (head != null)
            {
                var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>($"{k_CharacterArt}/Scarecrow/T_ScarecrowFaces.png");
                var material = AssetDatabase.LoadAssetAtPath<Material>($"{k_MaterialDir}/Ch2_ScarecrowFace.mat");
                if (material == null)
                {
                    material = new Material(Shader.Find("YBR/FaceDecal"));
                    AssetDatabase.CreateAsset(material, $"{k_MaterialDir}/Ch2_ScarecrowFace.mat");
                }
                material.shader = Shader.Find("YBR/FaceDecal");
                material.SetTexture("_BaseMap", atlas);
                // The first cell (Smile) by default, so one face shows before FaceExpression picks a cell (and in
                // the editor, where it does not run); left at 1 x 1 the whole 4 x 3 atlas lands on his sack.
                material.SetTextureScale("_BaseMap", new Vector2(1f / 4f, 1f / 3f));
                material.SetTextureOffset("_BaseMap", new Vector2(0f, 2f / 3f));
                EditorUtility.SetDirty(material);
                var mount = BoneMount("FaceMount", head, head.position + root.forward * k_ScarecrowFaceFront + root.up * k_ScarecrowFaceUp, root.rotation);
                var decal = GameObject.CreatePrimitive(PrimitiveType.Quad);
                decal.name = "Face";
                Object.DestroyImmediate(decal.GetComponent<Collider>());
                decal.transform.SetParent(mount, false);
                // A quad faces -z; turned round it looks out of his face (+z).
                decal.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
                decal.transform.localScale = new Vector3(k_ScarecrowFaceSize, k_ScarecrowFaceSize * k_ScarecrowFaceAspect, 1f);
                var renderer = decal.GetComponent<Renderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var face = model.AddComponent<FaceExpression>();
                var serialized = new SerializedObject(face);
                serialized.FindProperty("m_Decal").objectReferenceValue = renderer;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            foreach (var child in model.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            return model;
        }

        /// <summary>
        /// Where the face sits on the head bone: this far in front of it, this far up, this wide (m), and a cell's
        /// height over its width. The atlas cells are 362 x 452 px with the mouth moved down (SourceArt/tools/
        /// scarecrow_face_atlas.py), so the eyes land above his cone nose and the mouth below it (2026-10-31). 14 cm
        /// out: at 13 the sack bulging under the nose hid the top of an open mouth.
        /// </summary>
        const float k_ScarecrowFaceFront = 0.14f, k_ScarecrowFaceUp = 0.12f, k_ScarecrowFaceSize = 0.26f, k_ScarecrowFaceAspect = 452f / 362f;

        /// <summary>
        /// A Tripo crow (ART-133; SM_Crow, 0.3 m, origin at its feet) in place of a box crow's pieces under
        /// `crow`, whose pivot is the old box body's middle. The pieces go dark; the crow's own transform (and
        /// so the director's pecking and flying) is untouched. Not solid. Null without the model.
        /// </summary>
        static GameObject CrowModel(Transform crow)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Environment/Ch2/SM_Crow.fbx");
            if (asset == null)
                return null;
            foreach (var renderer in crow.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, crow);
            model.name = "Model";
            // Feet under the old body's middle; its beak comes in along +x (read off the mesh, N-80).
            model.transform.SetLocalPositionAndRotation(new Vector3(0f, -0.1f, 0f), Quaternion.Euler(0f, k_CrowYaw, 0f) * asset.transform.rotation);
            var material = Mat("Ch2_CrowTripo", Color.white);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Environment/Ch2/T_Crow_BaseColor.png"));
            material.SetFloat("_Smoothness", 0.35f);
            EditorUtility.SetDirty(material);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterial = material;
                renderer.gameObject.layer = k_IgnoreRaycastLayer;
            }
            model.layer = k_IgnoreRaycastLayer;
            return model;
        }

        /// <summary>Turn on the crow model so its beak points along its root's +z. It was 0 till N-80: every crow flew sideways.</summary>
        const float k_CrowYaw = -90f;

        /// <summary>The Scarecrow's colours, the same values Chapter 2 sets (Mat writes them on every build).</summary>
        static void ScarecrowMaterials()
        {
            Mat("Basket", new Color(0.62f, 0.46f, 0.28f));
            Mat("Cloth", new Color(0.95f, 0.94f, 0.9f));
            Mat("Ch2_Straw", new Color(0.92f, 0.78f, 0.36f));
            Mat("Ch2_Sack", new Color(0.9f, 0.84f, 0.7f));
            Mat("Ch2_SuitBlue", new Color(0.32f, 0.44f, 0.72f));
            Mat("Ch2_BootBlue", new Color(0.2f, 0.28f, 0.5f));
            Mat("Ch2_Ink", new Color(0.08f, 0.08f, 0.1f));
        }

        struct ScarecrowFigureParts
        {
            public Transform Head;
            public Transform Eye;
            public Transform Hand;
        }

        /// <summary>
        /// The Scarecrow walking with the party: sack head with a painted face, old pointed blue hat,
        /// faded blue suit stuffed with straw, boots with blue tops. His root's pivot is at his feet, on
        /// the ground; solid (capsule, kinematic), with a NavMesh agent and CompanionFollower that are on
        /// from the start (the director tells him whom to follow), on the ignored layer so the NavMesh
        /// isn't baked round him. `yaw` is where he faces. Plain geometry until the Tripo model (ART-132).
        /// </summary>
        static Transform ScarecrowFigure(Transform parent, Vector3 feet, float yaw, out ScarecrowFigureParts parts)
        {
            var facing = Quaternion.Euler(0f, yaw, 0f);
            var root = new GameObject("Scarecrow") { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(parent);
            root.transform.SetPositionAndRotation(feet, facing);
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.85f, 0f);
            capsule.radius = 0.3f;
            capsule.height = 1.7f;
            root.AddComponent<Rigidbody>().isKinematic = true;
            var agent = root.AddComponent<NavMeshAgent>();
            agent.agentTypeID = NavAgents.Dog();           // the chapters' NavMesh is baked for Toto's type
            agent.radius = 0.3f;
            agent.height = 1.7f;
            agent.speed = 2.4f;
            agent.acceleration = 16f;
            agent.angularSpeed = 540f;
            agent.stoppingDistance = 1.6f;
            var follower = root.AddComponent<CompanionFollower>();
            SetFloat(follower, "m_FollowDistance", 3.0f);
            SetFloat(follower, "m_CatchUpDistance", 7f);
            SetFloat(follower, "m_WalkSpeed", 2.4f);
            SetFloat(follower, "m_RunSpeed", 4.6f);

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            GameObject Part(string name, Transform under, Vector3 local, Vector3 size, string material, Vector3? euler = null)
            {
                var part = Box(name, under, Vector3.zero, size, material, collider: false);
                part.transform.SetLocalPositionAndRotation(local, Quaternion.Euler(euler ?? Vector3.zero));
                return part;
            }
            foreach (int side in new[] { -1, 1 })
            {
                Part("Boot", visual, new Vector3(side * 0.12f, 0.1f, 0.05f), new Vector3(0.18f, 0.2f, 0.32f), "Ch2_BootBlue");
                Part("Leg", visual, new Vector3(side * 0.12f, 0.5f, 0f), new Vector3(0.17f, 0.62f, 0.17f), "Ch2_SuitBlue");
                Part("Straw", visual, new Vector3(side * 0.12f, 0.22f, 0.02f), new Vector3(0.22f, 0.06f, 0.22f), "Ch2_Straw");
                // Arms down at his sides now that he is off the crossbar, a little out, as stuffed arms hang.
                Part("Arm", visual, new Vector3(side * 0.36f, 0.96f, 0.02f), new Vector3(0.14f, 0.62f, 0.14f), "Ch2_SuitBlue", new Vector3(0f, 0f, side * -14f));
                Part("Straw", visual, new Vector3(side * 0.44f, 0.64f, 0.02f), new Vector3(0.18f, 0.14f, 0.18f), "Ch2_Straw");
            }
            Part("Body", visual, new Vector3(0f, 1.0f, 0f), new Vector3(0.5f, 0.64f, 0.3f), "Ch2_SuitBlue");
            Part("Straw", visual, new Vector3(0f, 1.33f, 0f), new Vector3(0.3f, 0.06f, 0.26f), "Ch2_Straw");
            var head = new GameObject("Head").transform;
            head.SetParent(visual, false);
            head.localPosition = new Vector3(0f, 1.52f, 0f);
            Part("Sack", head, Vector3.zero, new Vector3(0.34f, 0.36f, 0.32f), "Ch2_Sack");
            Part("EyeL", head, new Vector3(-0.08f, 0.05f, 0.165f), new Vector3(0.06f, 0.07f, 0.02f), "Ch2_Ink");
            var eye = Part("EyeR", head, new Vector3(0.08f, 0.05f, 0.165f), new Vector3(0.06f, 0.07f, 0.02f), "Ch2_Ink");
            Part("Nose", head, new Vector3(0f, -0.02f, 0.17f), new Vector3(0.05f, 0.06f, 0.03f), "Ch2_Ink");
            Part("Mouth", head, new Vector3(0f, -0.1f, 0.165f), new Vector3(0.16f, 0.025f, 0.02f), "Ch2_Ink");
            var hat = new GameObject("Hat").transform;
            hat.SetParent(head, false);
            hat.localPosition = new Vector3(0f, 0.17f, 0f);
            hat.localRotation = Quaternion.Euler(0f, 0f, -8f);
            void Tier(string name, float y, float radius, float height, string material)
            {
                var tier = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tier.name = name;
                Object.DestroyImmediate(tier.GetComponent<Collider>());
                tier.transform.SetParent(hat, false);
                tier.transform.localPosition = new Vector3(0f, y, 0f);
                tier.transform.localScale = new Vector3(radius * 2f, height / 2f, radius * 2f);
                tier.GetComponent<Renderer>().sharedMaterial = s_Materials[material];
            }
            Tier("Brim", 0.01f, 0.3f, 0.02f, "Ch2_SuitBlue");
            Tier("Crown1", 0.12f, 0.16f, 0.2f, "Ch2_SuitBlue");
            Tier("Crown2", 0.3f, 0.1f, 0.18f, "Ch2_SuitBlue");
            Tier("Crown3", 0.44f, 0.05f, 0.12f, "Ch2_SuitBlue");
            // His left hand, where the basket (and anything else he carries) hangs.
            var handMarker = Marker("Hand", visual, Vector3.zero);
            handMarker.localPosition = new Vector3(-0.48f, 0.6f, 0.1f);
            foreach (var child in root.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;

            // The Tripo model when it is in: the basket in his left hand, his head turned by the old pivot.
            var model = ScarecrowModel(root.transform, visual);
            if (model != null)
            {
                var hand = model.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.LeftHand);
                var grip = BoneMount("BasketGrip", hand, hand.position, root.transform.rotation);
                Object.DestroyImmediate(handMarker.gameObject);
                handMarker = grip;
                model.AddComponent<PivotPose>().Configure(head, null, null, null, null, null);
            }
            parts = new ScarecrowFigureParts { Head = head, Eye = eye.transform, Hand = handMarker };
            return root.transform;
        }

        /// <summary>
        /// Dorothy's basket hung from a hand marker by its handle: the Tripo SM_Basket (origin at its base, 0.33 m to
        /// the top of the handle, shown at 0.8 like hers in Chapter 1) under an unscaled "Basket" whose origin is the
        /// grip, so what a director puts in it is not stretched. The old box and cloth when the model isn't in.
        /// Not solid (carried).
        /// </summary>
        static GameObject BasketProp(Transform hand)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(k_BasketModel);
            if (model == null)
            {
                var box = Box("Basket", hand, Vector3.zero, new Vector3(0.36f, 0.18f, 0.26f), "Basket", collider: false);
                box.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                box.layer = k_IgnoreRaycastLayer;
                var cloth = Box("Cloth", box.transform, Vector3.zero, Vector3.one, "Cloth", collider: false);
                cloth.transform.SetLocalPositionAndRotation(new Vector3(0f, 0.55f, 0f), Quaternion.identity);
                cloth.transform.localScale = new Vector3(0.95f, 0.12f, 0.95f);
                cloth.layer = k_IgnoreRaycastLayer;
                return box;
            }
            var basket = new GameObject("Basket");
            basket.transform.SetParent(hand, false);
            basket.layer = k_IgnoreRaycastLayer;
            var mesh = (GameObject)PrefabUtility.InstantiatePrefab(model, basket.transform);
            mesh.name = "SM_Basket";
            // The fist closes round the handle a little below the hand bone; the handle's top sits in it.
            mesh.transform.SetLocalPositionAndRotation(new Vector3(0f, -k_BasketGripDrop - 0.33f * k_BasketScale, 0f), Quaternion.identity);
            mesh.transform.localScale = Vector3.one * k_BasketScale;
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Props/M_Basket.mat");
            if (material != null)
                foreach (var renderer in mesh.GetComponentsInChildren<Renderer>())
                    renderer.sharedMaterial = material;
            foreach (var child in mesh.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            return basket;
        }

        const string k_BasketModel = "Assets/_Project/Art/Props/SM_Basket.fbx";
        const float k_BasketScale = 0.8f, k_BasketGripDrop = 0.06f;
    }
}
