using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;
using YBR.Narrative;
using YBR.WorldMap;

namespace YBR.EditorTools
{
    /// <summary>
    /// The big map (docs/BIGMAP_DESIGN.md): YBR/Build/World builds every chapter's tile, then the World scene that
    /// streams them, one Dorothy, Toto, camera, HUD and pause menu for the whole road, the sun and the two
    /// chapter-light volumes, a grading volume, clouds along the road, and on each seam a wall (shut until both
    /// tiles are ready) and a NavMesh link for Toto and the others. Open Scenes/World/World and press Play.
    /// A chapter whose builder has no tile build yet (BuildChapterNTile) is cut from its own saved scene
    /// instead, with its director off: the road can be walked, the chapter's story waits for its session.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        const string k_WorldScenePath = WorldLayout.Folder + "/" + WorldLayout.WorldScene + ".unity";
        const string k_WorldGradePath = "Assets/_Project/Art/Graybox/World_Grade.asset";
        static readonly string[] k_OwnScenes = { "", "Ch1_FirstDay", "Ch2_Scarecrow", "Ch3_TinWoodman", "Ch4_CowardlyLion" };

        [MenuItem("YBR/Build/World (Chapters 1-4 as one map)")]
        public static void BuildWorld()
        {
            EditorSceneManager.SaveOpenScenes();
            for (int n = WorldLayout.First; n <= WorldLayout.Last; n++)
                BuildTile(n);
            BuildWorldScene();
        }

        /// <summary>
        /// The list WorldWarmup reads behind the prologue: the meshes, textures and materials the World and its first tile
        /// use, as saved now (a tile rebuilt later leaves it stale, which only means less is read ahead). No objects placed.
        /// </summary>
        static void WriteWarmup(UnityEngine.SceneManagement.Scene world)
        {
            string tilePath = WorldLayout.TilePath(WorldLayout.First);
            if (!System.IO.File.Exists(tilePath))
                return;
            var tile = EditorSceneManager.OpenScene(tilePath, OpenSceneMode.Additive);
            var roots = new List<Object>(world.GetRootGameObjects());
            roots.AddRange(tile.GetRootGameObjects());
            long bytes = 0;
            var assets = new List<Object>();
            foreach (var o in EditorUtility.CollectDependencies(roots.ToArray()))
                if (o is Mesh or Texture or Material && EditorUtility.IsPersistent(o) && AssetDatabase.GetAssetPath(o).StartsWith("Assets/"))
                {
                    assets.Add(o);
                    bytes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(o);
                }
            EditorSceneManager.CloseScene(tile, true);
            const string k_Path = "Assets/_Project/Resources/WorldWarmup.asset";
            var warmup = AssetDatabase.LoadAssetAtPath<WorldWarmup>(k_Path);
            if (warmup == null)
            {
                warmup = ScriptableObject.CreateInstance<WorldWarmup>();
                AssetDatabase.CreateAsset(warmup, k_Path);
            }
            warmup.Fill(assets.ToArray());
            EditorUtility.SetDirty(warmup);
            Debug.Log($"[YBR] World warm-up list: {assets.Count} assets, about {bytes / (1024 * 1024)} MB in the editor's memory");
        }

        [MenuItem("YBR/Build/World Scene Only (tiles as they are)")]
        public static void BuildWorldSceneOnly()
        {
            EditorSceneManager.SaveOpenScenes();
            BuildWorldScene();
        }

        static void BuildTile(int chapter)
        {
            var method = typeof(Ch0GrayboxBuilder).GetMethod($"BuildChapter{chapter}Tile",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            if (method != null)
            {
                method.Invoke(null, null);
                return;
            }
            TileFromOwnScene(chapter);
        }

        // ---------------------------------------------------------------- A tile cut from a chapter's own scene

        /// <summary>
        /// The chapter's saved scene, fitted to its frame (ground flattened towards the seams, things there moved
        /// down with it, the roads run on to the seam anchors), its director switched off and its story props as
        /// before the story starts, then saved as its tile. The chapter's own scene file is not touched.
        /// </summary>
        static void TileFromOwnScene(int chapter)
        {
            string path = $"Assets/_Project/Scenes/{k_OwnScenes[chapter]}.unity";
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            using (TileExport.Begin(chapter, true))
            {
                FitToFrame(scene, chapter);
                Idle(scene, chapter);
                TileExport.SaveTile(scene, chapter);
            }
            Debug.Log($"[YBR] World: Chapter {chapter}'s tile was cut from {path} (its builder has no BuildChapter{chapter}Tile yet; its story is off).");
        }

        static void FitToFrame(Scene scene, int chapter)
        {
            var frame = WorldLayout.Frame(chapter);
            float Delta(float x, float z) => OzLand.Height(x, z, frame) - OzLand.Height(x, z, LandFrame.None);
            var roots = scene.GetRootGameObjects();
            var grounds = TileExport.Grounds(roots.SelectMany(r => r.GetComponentsInChildren<MeshFilter>(true)));

            foreach (var g in grounds)
            {
                var filter = g.GetComponent<MeshFilter>();
                var mesh = Object.Instantiate(filter.sharedMesh);
                mesh.name = filter.sharedMesh.name;
                var vertices = mesh.vertices;
                for (int i = 0; i < vertices.Length; i++)
                {
                    var p = g.transform.TransformPoint(vertices[i]);
                    p.y += Delta(p.x, p.z);
                    vertices[i] = g.transform.InverseTransformPoint(p);
                }
                mesh.vertices = vertices;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                if (g.TryGetComponent<MeshCollider>(out var collider) && collider.sharedMesh == filter.sharedMesh)
                    collider.sharedMesh = mesh;
                filter.sharedMesh = mesh;
            }

            // What stands on the ground near a seam goes down with it (the highest such object only).
            var standing = new HashSet<Transform>();
            foreach (var t in roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)))
            {
                if (grounds.Contains(t.gameObject) || t.GetComponentInParent<RoadPath>(true) != null || t.GetComponentInParent<GrassField>(true) != null)
                    continue;
                if (frame.HillScale(t.position.z) >= 1f)
                    continue;
                if (t.TryGetComponent<Renderer>(out _) || t.TryGetComponent<Collider>(out _))
                    standing.Add(t);
            }
            foreach (var t in standing)
            {
                bool under = false;
                for (var p = t.parent; p != null && !under; p = p.parent)
                    under = standing.Contains(p);
                if (!under)
                    t.position += Vector3.up * Delta(t.position.x, t.position.z);
            }

            // Roads that end near a seam run on, straight, to its anchor.
            var c = WorldLayout.Get(chapter);
            foreach (var road in roots.SelectMany(r => r.GetComponentsInChildren<RoadPath>(true)))
            {
                var points = road.Points?.ToList();
                if (points == null || points.Count < 2)
                    continue;
                bool changed = false;
                if (c.HasEntry && Vector2.Distance(points[0], c.Entry) < 15f)
                {
                    points.InsertRange(0, new[] { c.Entry, c.Entry + c.Travel * 3f });
                    changed = true;
                }
                if (c.HasExit && Vector2.Distance(points[^1], c.Exit) < 15f)
                {
                    points.AddRange(new[] { c.Exit - c.Travel * 3f, c.Exit });
                    changed = true;
                }
                if (!changed)
                    continue;
                var so = new SerializedObject(road);
                var array = so.FindProperty("m_Points");
                array.arraySize = points.Count;
                for (int i = 0; i < points.Count; i++)
                    array.GetArrayElementAtIndex(i).vector2Value = points[i];
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>
        /// The director off, so the road is free: nothing to press (prompts off), the story's people and props
        /// hidden as the director hides them before it starts; Chapter 1's door open and Dorothy outside it.
        /// </summary>
        static void Idle(Scene scene, int chapter)
        {
            var roots = scene.GetRootGameObjects();
            foreach (var director in roots.SelectMany(r => r.GetComponentsInChildren<StoryDirector>(true)))
            {
                var so = new SerializedObject(director);
                foreach (var field in new[] { "m_Witch", "m_Munchkins", "m_Slate", "m_ShoesOnTable", "m_Basket", "m_Bonnet" })
                {
                    var p = so.FindProperty(field);
                    if (p == null)
                        continue;
                    if (p.isArray && p.propertyType != SerializedPropertyType.String)
                    {
                        for (int i = 0; i < p.arraySize; i++)
                            Hide(p.GetArrayElementAtIndex(i).objectReferenceValue);
                    }
                    else if (p.propertyType == SerializedPropertyType.ObjectReference)
                        Hide(p.objectReferenceValue);
                }
                if (chapter == 1 && so.FindProperty("m_Door")?.objectReferenceValue is Transform door)
                    door.localRotation = Quaternion.Euler(0f, 100f, 0f);
                director.enabled = false;
            }
            foreach (var spot in roots.SelectMany(r => r.GetComponentsInChildren<Interactable>(true)))
                spot.enabled = false;
            foreach (var t in roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)))
                if (t.name == "DoorShut")
                    t.gameObject.SetActive(false);
            if (chapter == 1)
            {
                // Out of the front door (the house faces south, its door at z -3), facing the road.
                var player = roots.SelectMany(r => r.GetComponentsInChildren<PlayerController>(true)).FirstOrDefault();
                if (player != null)
                    player.transform.SetPositionAndRotation(new Vector3(0f, OzLand.GroundHeight(0f, -5.2f), -5.2f), Quaternion.Euler(0f, 180f, 0f));
            }
        }

        static void Hide(Object o)
        {
            if (o is GameObject g)
                g.SetActive(false);
            else if (o is Component c)
                c.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- The World scene

        static void BuildWorldScene()
        {
            s_Materials.Clear();
            s_StoryFigureController = null;
            ProjectSetup.EnsureFolder(k_MaterialDir);
            ProjectSetup.EnsureFolder(WorldLayout.Folder);
            OzMaterials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLighting(out var sun);
            OzLight(sun);
            Ch1Horizon();

            var world = new GameObject("World");
            // Clouds along the whole road (the tiles' own skies stay out of their tiles).
            foreach (float z in WorldLayout.FifthOnMap ? new[] { 30f, 240f, 450f, 660f } : new[] { 30f, 240f, 450f })
            {
                var group = new GameObject("Sky").transform;
                group.SetParent(world.transform, false);
                OzClouds.Build(group, 11 + (int)z, 210f, 70f, 14);
                group.position = new Vector3(0f, 0f, z);
            }

            // ---- Dorothy outside her front door (Chapter 1 is turned round: its south is the map's north) ----
            var ch1 = WorldLayout.PoseOf(1);
            var start = ch1.position + ch1.rotation * new Vector3(0f, OzLand.GroundHeight(0f, -5.2f), -5.2f);
            float yaw = (ch1.rotation * Quaternion.Euler(0f, 180f, 0f)).eulerAngles.y;
            // In the prologue's Kansas frock until she dresses at the washstand (as Chapter 1, 2426162).
            var player = BuildDorothy(start, yaw, out var hand, out var glow, out var cameraTarget, CharacterArt.DorothyKansasModelPath);
            var toto = BuildToto(start + ch1.rotation * new Vector3(0.9f, 0f, 0.8f), out _, out var totoBark, out var totoUnderBed);
            Object.DestroyImmediate(totoUnderBed);
            // No NavMesh exists until the first tile is baked: WorldStreamer switches his agent on when he is placed.
            toto.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false;
            player.AddComponent<Footsteps>().Configure("SFX-01", "SFX-02", 0.62f, 0.45f, "SFX-31");
            toto.gameObject.AddComponent<Footsteps>().Configure("SFX-06", "SFX-06", 1.7f, 0.35f);
            // As Chapter 1 builds her: her Oz clothes a second model, hidden until she dresses (Chapter 1) or the
            // World starts at a later chapter (WorldStreamer); the one basket for the whole road hangs from a grip
            // in that model's right hand.
            var ozBody = DorothyOzBody(player);
            var ozAnimator = ozBody != null ? ozBody.GetComponent<Animator>() : player.GetComponentInChildren<Animator>();
            var rightHand = ozAnimator != null && ozAnimator.isHuman ? ozAnimator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (rightHand != null)
            {
                var grip = new GameObject("BasketGrip").transform;
                grip.SetParent(rightHand, false);
                grip.localPosition = new Vector3(0f, 0.08f, 0.02f);
                hand = grip;
            }
            var basket = BasketModel(player.transform, hand.position - Vector3.up * 0.31f);
            basket.SetActive(false);        // a chapter's director shows it when the story gives it to her

            // ---- Camera, light, grading ----
            var rig = BuildCameraRig(cameraTarget, player.transform.position);
            rig.Camera.backgroundColor = new Color(0.62f, 0.78f, 0.95f);
            rig.Camera.clearFlags = CameraClearFlags.Skybox;
            rig.Camera.farClipPlane = Mathf.Max(rig.Camera.farClipPlane, 400f);
            // Chapters' local volumes stand on Ignore Raycast (Chapter 4's DarkWoods, so ground rays miss its box).
            var cameraData = rig.Camera.GetUniversalAdditionalCameraData();
            cameraData.volumeLayerMask |= 1 << k_IgnoreRaycastLayer;

            Volume ChapterVolume(string name, float weight)
            {
                var go = new GameObject(name);
                go.transform.SetParent(world.transform, false);
                var v = go.AddComponent<Volume>();
                v.isGlobal = true;
                v.priority = 0f;
                v.weight = weight;
                return v;
            }
            var lightA = ChapterVolume("ChapterLightA", 1f);
            var lightB = ChapterVolume("ChapterLightB", 0f);
            // Saturation only, over every chapter's grading. Its base is Kansas's (ColorGrade.KansasSaturation: when gray,
            // Chapter 1 opens in it and fades it out at the door); the later chapters set full colour themselves, as does a World started there.
            var gradeGo = new GameObject("Grade");
            gradeGo.transform.SetParent(world.transform, false);
            var gradeVolume = gradeGo.AddComponent<Volume>();
            gradeVolume.isGlobal = true;
            // Above the chapter light (0), below a tile's local volumes (1 and up): Chapter 4's dark woods keep their
            // exposure and saturation (at priority 10 with exposure overridden this grade cancelled them, 2026-10-30).
            gradeVolume.priority = 0.5f;
            gradeVolume.sharedProfile = CreateVolumeProfile(k_WorldGradePath, 0f);
            if (gradeVolume.sharedProfile.TryGet<ColorAdjustments>(out var adjustments))
            {
                foreach (var parameter in adjustments.parameters)
                    parameter.overrideState = false;
                adjustments.saturation.overrideState = true;
            }
            if (gradeVolume.sharedProfile.TryGet<Vignette>(out var vignette))
                vignette.active = false;
            EditorUtility.SetDirty(gradeVolume.sharedProfile);
            var grade = gradeGo.AddComponent<ColorGrade>();

            // ---- Systems, HUD, pause ----
            var systems = new GameObject("Systems");
            var cursor = systems.AddComponent<CursorController>();
            systems.AddComponent<DebugHotkeys>();
            var audioDirector = systems.AddComponent<AudioDirector>();
            SetArray(audioDirector, "m_Clips", AudioArt.Clips());
            var hud = BuildHud(player.GetComponent<PlayerInteractor>());
            MenuBuilder.BuildPauseMenu(hud, cursor);
            MenuUi.EventSystem();

            var worldRig = world.AddComponent<WorldRig>();
            Set(worldRig, "m_Hud", hud);
            Set(worldRig, "m_Cursor", cursor);
            Set(worldRig, "m_Look", rig.Look);
            Set(worldRig, "m_PlayerCamera", rig.PlayerCam);
            Set(worldRig, "m_CameraFx", rig.Fx);
            Set(worldRig, "m_Grade", grade);
            Set(worldRig, "m_Player", player.GetComponent<PlayerController>());
            Set(worldRig, "m_Interactor", player.GetComponent<PlayerInteractor>());
            Set(worldRig, "m_Hand", hand);
            Set(worldRig, "m_WarmGlow", glow);
            Set(worldRig, "m_Basket", basket);
            Set(worldRig, "m_Toto", toto);
            Set(worldRig, "m_TotoBark", totoBark);
            if (toto.TryGetComponent<CompanionAnimator>(out var totoAnim))
                Set(worldRig, "m_TotoAnim", totoAnim);

            var atmosphere = world.AddComponent<WorldAtmosphere>();
            Set(atmosphere, "m_Sun", sun);
            Set(atmosphere, "m_Camera", rig.Camera);
            Set(atmosphere, "m_VolumeA", lightA);
            Set(atmosphere, "m_VolumeB", lightB);
            Set(atmosphere, "m_Sky", RenderSettings.skybox);

            // ---- The seams: a wall until both sides are ready, and a link for the NavMesh ----
            var gates = new List<Object>();
            for (int n = WorldLayout.First + 1; n <= WorldLayout.Last; n++)
            {
                var pose = WorldLayout.PoseOf(n);
                var at = pose.position + pose.rotation * new Vector3(WorldLayout.Get(n).Entry.x, 0f, WorldLayout.Get(n).Entry.y);
                var seam = new GameObject($"Seam{n - 1}{n}");
                seam.transform.SetParent(world.transform, false);
                seam.transform.position = at;
                var gate = new GameObject("Gate") { layer = k_IgnoreRaycastLayer };
                gate.transform.SetParent(seam.transform, false);
                var wall = gate.AddComponent<BoxCollider>();      // solid, unseen: shut while a side is loading, or two chapters back
                wall.center = new Vector3(0f, 8f, 0f);
                wall.size = new Vector3(160f, 30f, 0.6f);
                gates.Add(wall);
                var link = seam.AddComponent<NavMeshLink>();
                link.agentTypeID = NavAgents.Dog();
                link.startPoint = new Vector3(0f, 0f, -2.5f);
                link.endPoint = new Vector3(0f, 0f, 2.5f);
                link.width = 14f;
                link.bidirectional = true;
            }

            var streamer = world.AddComponent<WorldStreamer>();
            Set(streamer, "m_Player", player.GetComponent<PlayerController>());
            SetArray(streamer, "m_SeamGates", gates.ToArray());

            EditorSceneManager.SaveScene(scene, k_WorldScenePath);
            WriteWarmup(scene);
            MenuBuilder.ApplySceneList();
            AssetDatabase.SaveAssets();
            Debug.Log("[YBR] Built " + k_WorldScenePath);
        }
    }
}
