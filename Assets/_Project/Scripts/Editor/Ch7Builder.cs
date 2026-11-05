using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;
using YBR.Narrative;

namespace YBR.EditorTools
{
    /// <summary>
    /// Chapter 7, "The Search for the Wicked Witch" (docs/chapters/ch7_outline.md; the book's chapters XII to XIV), all graybox so far: a piece of
    /// the roadless Winkie waste, the sun low in the west, the Tin Woodman in front, Dorothy, Toto, the Scarecrow and the Lion behind him, and the box wolves on the horizon (Ch7Wolves).
    /// Its own scene, not on the big map. Built from code like the other chapters: run "YBR/Build/Chapter 7", never hand-edit the scene.
    /// Colliders: the ground and the rocks solid; everyone in the cast and every wolf solid (capsule, kinematic, ignored layer, so not in the NavMesh); tufts and dust none.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        const string k_Ch7ScenePath = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
        const string k_Ch7VolumePath = "Assets/_Project/Art/Graybox/Ch7_Volume.asset";

        // West is -x: the wolves come out of the sun. Where everyone stands is Ch7Layout.
        const float k_Ch7West = 270f;

        [MenuItem("YBR/Build/Chapter 7")]
        public static void BuildChapter7()
        {
            s_Materials.Clear();
            s_StoryFigureController = null;
            ProjectSetup.EnsureFolder(k_MaterialDir);
            OzMaterials();
            ScarecrowMaterials();
            Ch3Materials();
            Ch4Materials();         // the Lion's and the Tin Woodman's boxes are Chapter 4's
            Mat("Ch7_Waste", new Color(0.74f, 0.63f, 0.36f));
            Mat("Ch7_Rock", new Color(0.46f, 0.41f, 0.34f));
            Mat("Ch7_Tuft", new Color(0.58f, 0.52f, 0.24f));
            Mat("Ch7_WolfFur", new Color(0.3f, 0.27f, 0.25f));
            Mat("Ch7_WolfDark", new Color(0.16f, 0.15f, 0.15f));
            var eye = Mat("Ch7_WolfEye", new Color(1f, 0.85f, 0.35f));
            eye.EnableKeyword("_EMISSION");
            eye.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            eye.SetColor("_EmissionColor", new Color(1f, 0.8f, 0.3f) * 3f);
            EditorUtility.SetDirty(eye);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLighting(out var sun);
            OzLight(sun);
            // The sun low and in the west: what they will walk towards (the outline's waste).
            sun.transform.rotation = Quaternion.Euler(30f, 90f, 0f);

            var environment = new GameObject("Environment");
            OzClouds.Build(environment.transform, 16, 220f, 72f, 14);
            var surface = environment.AddComponent<NavMeshSurface>();
            surface.agentTypeID = NavAgents.Dog();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~(1 << k_IgnoreRaycastLayer);
            environment.AddComponent<NavMeshRuntimeBaker>();

            var land = new GameObject("Waste").transform;
            land.SetParent(environment.transform);
            var ground = Box("Ground", land, new Vector3(-60f, -0.5f, 0f), new Vector3(440f, 1f, 240f), "Ch7_Waste");
            ground.layer = k_HouseLayer;     // the camera never sinks below it
            BuildCh7Rocks(land);
            var slopeMark = BuildCh7Slope(land);
            BuildCh7Tufts(land);

            // ---- Dorothy, Toto, the Scarecrow with the basket, the Lion, all behind him ----
            var player = BuildDorothy(Ch7Layout.WalkStart, k_Ch7West, out var hand, out var glow, out var cameraTarget);
            var toto = BuildToto(Ch7Layout.WalkStart + new Vector3(0.9f, 0f, -0.8f), out _, out var totoBark, out var totoUnderBed);
            Object.DestroyImmediate(totoUnderBed);
            toto.transform.rotation = Quaternion.Euler(0f, k_Ch7West, 0f);
            var scarecrow = ScarecrowFigure(land, Ch7Layout.WalkStart + new Vector3(1.6f, 0f, 1.5f), k_Ch7West, out var scarecrowParts);
            BasketProp(scarecrowParts.Hand);
            var tinMan = TinBoxFigure(land, Ch7Layout.WalkStart + new Vector3(2.2f, 0f, -1.8f), k_Ch7West, out _);
            var lion = LionFigure(land, Ch7Layout.WalkStart + new Vector3(4.2f, 0f, 0.4f), k_Ch7West, out _);
            lion.GetComponent<NavMeshAgent>().enabled = true;
            lion.GetComponent<CompanionFollower>().enabled = true;

            // ---- The pack on the horizon ----
            var pack = new GameObject("Wolves").transform;
            pack.SetParent(environment.transform);
            var wolves = BuildCh7Pack(pack);
            var wolfFight = pack.gameObject.AddComponent<Ch7Wolves>();
            SetArray(wolfFight, "m_Wolves", wolves.Cast<Object>().ToArray());
            Set(wolfFight, "m_Tin", tinMan);
            SetArray(wolfFight, "m_Party", new Object[] { player.transform, toto.transform, scarecrow, lion });

            // ---- Camera, colour, systems, HUD ----
            var rig = BuildCameraRig(cameraTarget, player.transform.position);
            rig.Camera.backgroundColor = new Color(0.55f, 0.7f, 0.9f);
            rig.Camera.clearFlags = CameraClearFlags.Skybox;

            var volumeGo = new GameObject("GlobalVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = CreateVolumeProfile(k_Ch7VolumePath, 0f);
            OzPost(volume.sharedProfile);
            var grade = volumeGo.AddComponent<ColorGrade>();

            var systems = new GameObject("Systems");
            var cursor = systems.AddComponent<CursorController>();
            systems.AddComponent<DebugHotkeys>();
            var audioDirector = systems.AddComponent<AudioDirector>();
            SetArray(audioDirector, "m_Clips", AudioArt.Clips());

            var hud = BuildHud(player.GetComponent<PlayerInteractor>());
            MenuBuilder.BuildPauseMenu(hud, cursor);
            MenuUi.EventSystem();

            // ---- Director ----
            var director = systems.AddComponent<Ch7Director>();
            Set(director, "m_Hud", hud);
            Set(director, "m_Cursor", cursor);
            Set(director, "m_Look", rig.Look);
            Set(director, "m_PlayerCamera", rig.PlayerCam);
            Set(director, "m_CameraFx", rig.Fx);
            Set(director, "m_Grade", grade);
            Set(director, "m_Player", player.GetComponent<PlayerController>());
            Set(director, "m_Interactor", player.GetComponent<PlayerInteractor>());
            Set(director, "m_Hand", hand);
            Set(director, "m_WarmGlow", glow);
            Set(director, "m_Toto", toto);
            Set(director, "m_TotoBark", totoBark);
            if (toto.TryGetComponent<CompanionAnimator>(out var totoAnim))
                Set(director, "m_TotoAnim", totoAnim);
            Set(director, "m_Sun", sun);
            Set(director, "m_SlopeMark", slopeMark);
            Set(director, "m_Wolves", wolfFight);
            BuildCh7Raids(director, environment.transform, player.transform, toto.transform, scarecrow, lion);
            BuildCh7Castle(director, environment.transform, rig.Look, player.transform);
            BuildCh7Gifts(director, player.transform, toto.transform, scarecrow, tinMan, lion);
            Set(director, "m_Scarecrow", scarecrow);
            Set(director, "m_ScarecrowFollower", scarecrow.GetComponent<CompanionFollower>());
            Set(director, "m_Lion", lion);
            Set(director, "m_LionFollower", lion.GetComponent<CompanionFollower>());
            Set(director, "m_TinMan", tinMan);
            Set(director, "m_TinFollower", tinMan.GetComponent<CompanionFollower>());
            Set(director, "m_TinAgent", tinMan.GetComponent<NavMeshAgent>());
            Set(director, "m_Dust", Burst("WolfDust", environment.transform, Mat("Ch7_Dust", new Color(0.8f, 0.7f, 0.5f)), Color.white, 0.08f, 0.22f, 0.5f, 1.1f, 2.6f, 0.25f));
            var chop = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Characters/TinWoodman/Animations/A_TinWoodman_Chop.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
            if (chop != null && tinMan.GetComponentInChildren<Animator>() is { } tinAnimator)
            {
                Set(director, "m_ChopClip", chop);
                SetFloat(director, "m_ChopHit", ChopHitTime(tinAnimator, chop) + 0.04f);     // a wolf is lower than the tree that time was measured on (at + 0.1 the blade is already past it, at his knee)
            }

            EditorSceneManager.SaveScene(scene, k_Ch7ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[YBR] Built {k_Ch7ScenePath}");
        }

        /// <summary>Open the chapter in the editor at its checkpoint, ready for Play.</summary>
        [MenuItem("YBR/Dev/Open Chapter 7 at its checkpoint")]
        public static void OpenChapter7()
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            EditorSceneManager.OpenScene(k_Ch7ScenePath);
            Debug.Log($"[YBR] Chapter 7 will start at {(Ch7Director.Stage)PlayerPrefs.GetInt(Ch7Director.k_StageKey, 0)}");
        }

        static void Ch7StartAt(Ch7Director.Stage stage)
        {
            PlayerPrefs.SetInt(Ch7Director.k_StageKey, (int)stage);
            PlayerPrefs.Save();
            OpenChapter7();
        }

        [MenuItem("YBR/Dev/Chapter 7 from/0 Opening")] static void Ch7From0() => Ch7StartAt(Ch7Director.Stage.Opening);
        [MenuItem("YBR/Dev/Chapter 7 from/1 Waste")] static void Ch7From1() => Ch7StartAt(Ch7Director.Stage.Waste);
        [MenuItem("YBR/Dev/Chapter 7 from/2a Wolves")] static void Ch7From2a() => Ch7StartAt(Ch7Director.Stage.Wolves);
        [MenuItem("YBR/Dev/Chapter 7 from/2b Crows")] static void Ch7From2b() => Ch7StartAt(Ch7Director.Stage.Crows);
        [MenuItem("YBR/Dev/Chapter 7 from/2c Bees")] static void Ch7From2c() => Ch7StartAt(Ch7Director.Stage.Bees);
        [MenuItem("YBR/Dev/Chapter 7 from/2d Winkies")] static void Ch7From2d() => Ch7StartAt(Ch7Director.Stage.Winkies);
        [MenuItem("YBR/Dev/Chapter 7 from/3 Monkeys")] static void Ch7From3() => Ch7StartAt(Ch7Director.Stage.Monkeys);
        [MenuItem("YBR/Dev/Chapter 7 from/4 Castle")] static void Ch7From4() => Ch7StartAt(Ch7Director.Stage.Castle);
        [MenuItem("YBR/Dev/Chapter 7 from/5 Witch")] static void Ch7From5() => Ch7StartAt(Ch7Director.Stage.Witch);
        [MenuItem("YBR/Dev/Chapter 7 from/6 Rescue")] static void Ch7From6() => Ch7StartAt(Ch7Director.Stage.Rescue);
        [MenuItem("YBR/Dev/Chapter 7 from/7 Home")] static void Ch7From7() => Ch7StartAt(Ch7Director.Stage.Home);

        /// <summary>The broken stones across the way where the first wave meets them, and the mark to walk to. Solid; a gap in the middle to walk through. No path, no other sign: the sun is the way (the outline's stage 1).</summary>
        static Transform BuildCh7Slope(Transform parent)
        {
            var random = new System.Random(74);
            for (int i = 0; i < 18; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                float z = side * (6f + (float)random.NextDouble() * 26f);
                float size = 0.5f + (float)random.NextDouble() * 1.3f;
                var rock = Box("SlopeRock", parent, new Vector3(Ch7Layout.Slope.x + (float)random.NextDouble() * 5f, size * 0.3f, z), new Vector3(size * 1.2f, size * 0.7f, size), "Ch7_Rock");
                rock.transform.rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, (float)random.NextDouble() * 10f);
            }
            return Marker("SlopeMark", parent, Ch7Layout.Slope + Vector3.up * 0.6f);
        }

        /// <summary>Solid rocks behind and beside the party, none in the wolves' front or the lanes they run off along. He can't get this far anyway (the director's leash).</summary>
        static void BuildCh7Rocks(Transform parent)
        {
            var random = new System.Random(71);
            for (int i = 0; i < 26; i++)
            {
                float bearing = (95f + (float)random.NextDouble() * 85f) * (i % 2 == 0 ? 1f : -1f) * Mathf.Deg2Rad;     // 0 is due west
                float r = 14f + (float)random.NextDouble() * 50f;
                float size = 0.6f + (float)random.NextDouble() * 1.7f;
                var at = new Vector3(-Mathf.Cos(bearing) * r, size * 0.32f, Mathf.Sin(bearing) * r);
                if (Mathf.Abs(at.z) < 7f)
                    continue;       // the way west stays open
                var rock = Box("Rock", parent, at, new Vector3(size * 1.3f, size * 0.8f, size), "Ch7_Rock");
                rock.transform.rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, (float)random.NextDouble() * 12f);
            }
        }

        /// <summary>Dry tufts so the flat ground shows how fast one moves over it. Not solid.</summary>
        static void BuildCh7Tufts(Transform parent)
        {
            var random = new System.Random(72);
            for (int i = 0; i < 180; i++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                float r = 4f + (float)random.NextDouble() * 62f;
                float height = 0.1f + (float)random.NextDouble() * 0.22f;
                Box("Tuft", parent, new Vector3(Mathf.Cos(angle) * r, height * 0.5f, Mathf.Sin(angle) * r), new Vector3(0.22f, height, 0.22f), "Ch7_Tuft", false);
            }
        }

        /// <summary>The wolves in a row across the west, each turned towards her. All the boxes are there from the start: the player watches the pack thin out.</summary>
        static Transform[] BuildCh7Pack(Transform parent)
        {
            var random = new System.Random(73);
            var wolves = new List<Transform>();
            (float radius, int count)[] rows = { (40f, Ch7Wolves.k_Total) };
            foreach (var (radius, count) in rows)
                for (int i = 0; i < count; i++)
                {
                    float spread = Mathf.Lerp(-36f, 36f, (i + 0.5f) / count) + ((float)random.NextDouble() - 0.5f) * 1.6f;
                    float bearing = spread * Mathf.Deg2Rad;
                    float r = radius + ((float)random.NextDouble() - 0.5f) * 1.2f;
                    var at = new Vector3(-Mathf.Cos(bearing) * r, 0f, Mathf.Sin(bearing) * r);
                    // Each turned its own way: head on, they read as a row of people.
                    wolves.Add(Ch7Wolf($"Wolf{wolves.Count:00}", parent, at, Quaternion.LookRotation(-at) * Quaternion.Euler(0f, ((float)random.NextDouble() - 0.5f) * 110f, 0f)));
                }
            return wolves.ToArray();
        }

        /// <summary>
        /// A box wolf with its pivots for Ch7Wolves to pose, for the Tripo one to replace: about 0.85 m at the shoulder and 1.6 m nose to tail-root, a great wolf beside a girl of 1.45 m.
        /// Solid: the capsule is Ch7Wolves.BodyAt's, kinematic, on the ignored layer.
        /// </summary>
        static Transform Ch7Wolf(string name, Transform parent, Vector3 feet, Quaternion facing)
        {
            var root = new GameObject(name) { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(parent);
            root.transform.SetPositionAndRotation(feet, facing);
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.direction = 2;
            capsule.center = new Vector3(0f, 0.62f, 0.06f);
            capsule.radius = Ch7Wolves.k_WolfRadius;
            capsule.height = 1.12f + 2f * Ch7Wolves.k_WolfRadius;
            root.AddComponent<Rigidbody>().isKinematic = true;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            Slab("Body", visual, new Vector3(0f, 0.68f, -0.08f), new Vector3(0.38f, 0.4f, 1f), "Ch7_WolfFur");
            Slab("Chest", visual, new Vector3(0f, 0.72f, 0.34f), new Vector3(0.44f, 0.5f, 0.42f), "Ch7_WolfFur");

            var head = new GameObject("Head").transform;
            head.SetParent(visual, false);
            head.localPosition = new Vector3(0f, 0.92f, 0.58f);
            Slab("Skull", head, new Vector3(0f, 0f, 0.12f), new Vector3(0.28f, 0.26f, 0.3f), "Ch7_WolfFur");
            Slab("Snout", head, new Vector3(0f, -0.05f, 0.34f), new Vector3(0.15f, 0.13f, 0.22f), "Ch7_WolfDark");
            Slab("EarL", head, new Vector3(-0.09f, 0.18f, 0.03f), new Vector3(0.07f, 0.13f, 0.05f), "Ch7_WolfDark");
            Slab("EarR", head, new Vector3(0.09f, 0.18f, 0.03f), new Vector3(0.07f, 0.13f, 0.05f), "Ch7_WolfDark");
            Slab("EyeL", head, new Vector3(-0.08f, 0.04f, 0.27f), new Vector3(0.035f, 0.035f, 0.03f), "Ch7_WolfEye");
            Slab("EyeR", head, new Vector3(0.08f, 0.04f, 0.27f), new Vector3(0.035f, 0.035f, 0.03f), "Ch7_WolfEye");

            void Leg(string legName, float x, float z)
            {
                var leg = new GameObject(legName).transform;
                leg.SetParent(visual, false);
                leg.localPosition = new Vector3(x, 0.54f, z);
                Slab("Bone", leg, new Vector3(0f, -0.26f, 0f), new Vector3(0.11f, 0.54f, 0.11f), "Ch7_WolfDark");
            }
            Leg("LegFL", -0.15f, 0.36f);
            Leg("LegFR", 0.15f, 0.36f);
            Leg("LegBL", -0.14f, -0.48f);
            Leg("LegBR", 0.14f, -0.48f);

            var tail = new GameObject("Tail").transform;
            tail.SetParent(visual, false);
            tail.localPosition = new Vector3(0f, 0.78f, -0.56f);
            Slab("Brush", tail, new Vector3(0f, 0f, -0.25f), new Vector3(0.1f, 0.1f, 0.5f), "Ch7_WolfDark");

            foreach (var child in root.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            return root.transform;
        }
    }
}
