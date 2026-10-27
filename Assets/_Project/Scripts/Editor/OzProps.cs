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

            parts = new ScarecrowFigureParts { Head = head, Eye = eye.transform, Hand = handMarker };
            return root.transform;
        }

        /// <summary>Dorothy's basket with its cloth, hung from a hand marker. Not solid.</summary>
        static GameObject BasketProp(Transform hand)
        {
            var basket = Box("Basket", hand, Vector3.zero, new Vector3(0.36f, 0.18f, 0.26f), "Basket", collider: false);
            basket.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            basket.layer = k_IgnoreRaycastLayer;
            var cloth = Box("Cloth", basket.transform, Vector3.zero, Vector3.one, "Cloth", collider: false);
            cloth.transform.SetLocalPositionAndRotation(new Vector3(0f, 0.55f, 0f), Quaternion.identity);
            cloth.transform.localScale = new Vector3(0.95f, 0.12f, 0.95f);
            cloth.layer = k_IgnoreRaycastLayer;
            return basket;
        }
    }
}
