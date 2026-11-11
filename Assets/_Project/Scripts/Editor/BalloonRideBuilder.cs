using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using YBR.Core;
using YBR.Gameplay;
using YBR.WorldMap;

namespace YBR.EditorTools
{
    /// <summary>
    /// The balloon ride's own scene (docs/design/balloon_ride.md), opened on top of the World only while riding: the balloon (建模's SM_Balloon,
    /// full, its brazier and flame hidden: the book's fire is on the ground), where Dorothy stands in it, and the way it flies. Nothing else: the
    /// land is the five tiles as they are (the user, 2026-11-11: 「我们地图就这么大，这些不需要给我们的玩家遮掩」).
    /// The way is measured from the World and its tiles as built: about 7 m over the yellow brick road (the user: 「观光，不是从高空直升机视角」,
    /// straight on through the woods' crowns: 「撞树直接不用管」), from the poppy field back south to Chapter 1, coming down onto the brick plaza
    /// before the little house.
    /// Colliders: none (nothing in it is walked on or bumped into; the balloon is in the air, and on the plaza only for its last seconds).
    /// </summary>
    public static class BalloonRideBuilder
    {
        const string k_ScenePath = WorldLayout.Folder + "/" + ChapterFlow.RideScene + ".unity";
        const string k_BalloonModel = "Assets/_Project/Art/Environment/Ch8/SM_Balloon.fbx";
        const int k_IgnoreRaycastLayer = 2;

        /// <summary>The brick plaza at Chapter 1's fork, in its tile's own metres (Ch1Builder.k_RoadStart), and how far its bricks stand on the ground.</summary>
        static readonly Vector3 k_Plaza = new(0f, 0f, -11f);
        const float k_PlazaLift = 0.08f;

        /// <summary>Over the ground (the basket's floor), a point every 2 m; how far the balloon may sit beside the road's middle.</summary>
        const float k_Height = 7f, k_Step = 2f;
        /// <summary>Where the way begins when the poppy field can't be found (its north edge otherwise), metres of world z.</summary>
        const float k_NorthFallback = 660f;
        /// <summary>The last metres of the way, over which it comes down onto the plaza (BalloonRideDirector.m_Landing).</summary>
        const float k_Landing = 30f;

        [MenuItem("YBR/Build/Balloon Ride")]
        public static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[YBR] Balloon ride: not while playing.");
                return;
            }
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var open = SceneManager.GetSceneAt(i);
                if (open.isDirty && !open.path.StartsWith(WorldLayout.Folder + "/"))
                {
                    Debug.LogWarning("[YBR] Balloon ride: not building over unsaved " + (string.IsNullOrEmpty(open.path) ? open.name : open.path));
                    return;
                }
            }
            EditorSceneManager.OpenScene(WorldLayout.Folder + "/" + WorldLayout.WorldScene + ".unity", OpenSceneMode.Single);
            for (int n = WorldLayout.First; n <= WorldLayout.Last; n++)
                EditorSceneManager.OpenScene(WorldLayout.TilePath(n), OpenSceneMode.Additive);
            var probes = new List<Collider>();
            try
            {
                Grounds(probes);
                Physics.SyncTransforms();
                var road = Road();
                var path = Way(road, probes, out string note);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                var root = new GameObject("BalloonRide");
                SceneManager.MoveGameObjectToScene(root, scene);
                var (balloon, stand) = BuildBalloon(root.transform);
                var director = root.AddComponent<BalloonRideDirector>();
                var so = new SerializedObject(director);
                so.FindProperty("m_Balloon").objectReferenceValue = balloon;
                so.FindProperty("m_Stand").objectReferenceValue = stand;
                so.FindProperty("m_Landing").floatValue = k_Landing;
                var points = so.FindProperty("m_Path");
                points.arraySize = path.Count;
                for (int i = 0; i < path.Count; i++)
                    points.GetArrayElementAtIndex(i).vector3Value = path[i];
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.SaveScene(scene, k_ScenePath);
                EditorSceneManager.CloseScene(scene, true);
                AddToBuild();
                float length = 0f;
                for (int i = 1; i < path.Count; i++)
                    length += Vector3.Distance(path[i - 1], path[i]);
                Debug.Log($"[YBR] Built balloon ride: way {length:F0} m in {path.Count} points, from {path[0]:F1} to {path[path.Count - 1]:F1}; {note}");
            }
            finally
            {
                foreach (var probe in probes)
                    if (probe != null)
                        Object.DestroyImmediate(probe);
                // Hand the editor back as TEAM §6 rule 11 asks: the World only, as saved.
                EditorSceneManager.OpenScene(WorldLayout.Folder + "/" + WorldLayout.WorldScene + ".unity", OpenSceneMode.Single);
            }
        }

        // ---------------------------------------------------------------- What is there

        /// <summary>The tiles' grounds as colliders for heights (made here on their own meshes, thrown away after).</summary>
        static void Grounds(List<Collider> probes)
        {
            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (renderer.name != "Ground" || ChunkRoot.Of(renderer) == null)
                    continue;
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null)
                    continue;
                var probe = renderer.gameObject.AddComponent<MeshCollider>();
                probe.sharedMesh = filter.sharedMesh;
                probes.Add(probe);
            }
        }

        /// <summary>The highest ground under a point, or NaN where there is none.</summary>
        static float GroundAt(List<Collider> probes, float x, float z)
        {
            float best = float.NaN;
            var ray = new Ray(new Vector3(x, 300f, z), Vector3.down);
            foreach (var probe in probes)
                if (probe.Raycast(ray, out var hit, 600f) && (float.IsNaN(best) || hit.point.y > best))
                    best = hit.point.y;
            return best;
        }

        /// <summary>The highest ground within a few metres of a point (a bank or a bridge's ramp under the basket's edge), 0 where there is none.</summary>
        static float GroundNear(List<Collider> probes, float x, float z, float reach)
        {
            float top = float.NaN;
            for (float dx = -reach; dx <= reach; dx += reach)
                for (float dz = -reach; dz <= reach; dz += reach)
                {
                    float h = GroundAt(probes, x + dx, z + dz);
                    if (!float.IsNaN(h) && (float.IsNaN(top) || h > top))
                        top = h;
                }
            return float.IsNaN(top) ? 0f : top;
        }

        /// <summary>The yellow brick road's middle line on the map, every point of every tile's yellow road, in world metres.</summary>
        static List<Vector2> Road()
        {
            var points = new List<Vector2>();
            foreach (var road in Object.FindObjectsByType<RoadPath>(FindObjectsSortMode.None))
            {
                if (!road.name.Contains("Yellow") || road.Points == null)
                    continue;
                var chunk = road.GetComponentInParent<ChunkRoot>();
                foreach (var p in road.Points)
                {
                    var world = new Vector3(p.x, 0f, p.y);
                    if (chunk != null)
                        world = chunk.ToWorld(world);
                    points.Add(new Vector2(world.x, world.z));
                }
            }
            return points;
        }

        static float RoadX(List<Vector2> road, float z)
        {
            float best = float.MaxValue, x = 0f;
            foreach (var p in road)
            {
                float d = Mathf.Abs(p.y - z);
                if (d < best)
                {
                    best = d;
                    x = p.x;
                }
            }
            return x;
        }

        /// <summary>The poppy field's north edge in world z (Chapter 5's poppies), or NaN.</summary>
        static float PoppyNorth()
        {
            float north = float.NaN;
            foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var chunk = ChunkRoot.Of(renderer);
                if (chunk == null || chunk.Chapter != 5 || !renderer.name.Contains("Poppy") || !renderer.enabled)
                    continue;
                float z = renderer.bounds.max.z;
                if (float.IsNaN(north) || z > north)
                    north = z;
            }
            return north;
        }

        // ---------------------------------------------------------------- The way

        /// <summary>
        /// North to south over the road's middle, smoothed into easy curves, k_Height over the ground below; then from the road's south end to
        /// the plaza's middle, and down onto its bricks over the last k_Landing metres.
        /// </summary>
        static List<Vector3> Way(List<Vector2> road, List<Collider> probes, out string note)
        {
            float top = road.Max(p => p.y), bottom = road.Min(p => p.y);
            float poppies = PoppyNorth();
            float north = float.IsNaN(poppies) ? k_NorthFallback : Mathf.Min(poppies - 6f, top - 4f);
            var chunk1 = Object.FindObjectsByType<ChunkRoot>(FindObjectsSortMode.None).FirstOrDefault(c => c.Chapter == 1);
            var plaza = chunk1 != null ? chunk1.ToWorld(k_Plaza) : new Vector3(RoadX(road, bottom), 0f, bottom - 6f);
            float plazaGround = GroundAt(probes, plaza.x, plaza.z);
            plaza.y = (float.IsNaN(plazaGround) ? 0f : plazaGround) + k_PlazaLift;
            note = $"poppy field's north edge {(float.IsNaN(poppies) ? "not found" : poppies.ToString("F0"))}, plaza {plaza:F1}";

            // Over the road, a point every k_Step of z down to its south end.
            var flat = new List<Vector2>();
            for (float z = north; z >= bottom; z -= k_Step)
                flat.Add(new Vector2(RoadX(road, z), z));
            var xs = Smooth(flat.Select(p => p.x).ToArray(), 6f / k_Step);
            for (int i = 0; i < flat.Count; i++)
                flat[i] = new Vector2(xs[i], flat[i].y);
            // On to the plaza's middle, about a step at a time.
            var end = new Vector2(plaza.x, plaza.z);
            var last = flat[flat.Count - 1];
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(last, end) / k_Step));
            for (int s = 1; s <= steps; s++)
                flat.Add(Vector2.Lerp(last, end, s / (float)steps));

            // Height: k_Height over the highest ground under the basket, smoothed; then down onto the plaza.
            var ys = Smooth(flat.Select(p => GroundNear(probes, p.x, p.y, 3f) + k_Height).ToArray(), 10f / k_Step);
            var along = new float[flat.Count];
            for (int i = 1; i < flat.Count; i++)
                along[i] = along[i - 1] + Vector2.Distance(flat[i - 1], flat[i]);
            float total = along[flat.Count - 1];
            var path = new List<Vector3>();
            for (int i = 0; i < flat.Count; i++)
            {
                float left = total - along[i];
                float y = ys[i];
                if (left < k_Landing)
                    y = Mathf.Lerp(plaza.y, y, Mathf.SmoothStep(0f, 1f, left / k_Landing));
                path.Add(new Vector3(flat[i].x, y, flat[i].y));
            }
            path[path.Count - 1] = plaza;
            return path;
        }

        /// <summary>A Gaussian blur along a list, its ends held (the window shrinks there rather than pulling them in).</summary>
        static float[] Smooth(float[] values, float sigma)
        {
            int reach = Mathf.CeilToInt(sigma * 2.5f);
            var result = new float[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                float sum = 0f, weights = 0f;
                for (int k = -reach; k <= reach; k++)
                {
                    int j = i + k;
                    if (j < 0 || j >= values.Length)
                        continue;
                    float w = Mathf.Exp(-0.5f * k * k / (sigma * sigma));
                    sum += values[j] * w;
                    weights += w;
                }
                result[i] = sum / weights;
            }
            return result;
        }

        // ---------------------------------------------------------------- The balloon

        static (Transform balloon, Transform stand) BuildBalloon(Transform root)
        {
            var balloon = new GameObject("Balloon") { layer = k_IgnoreRaycastLayer }.transform;
            balloon.SetParent(root, false);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(k_BalloonModel);
            if (model != null)
            {
                var copy = (GameObject)PrefabUtility.InstantiatePrefab(model);
                copy.transform.SetParent(balloon, false);
                // Upright on the root, as Chapter 8 places it (the file's own root turn would lay the silk on its side).
                copy.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                // The book's fire is on the ground (Chapter 8 hides these the same way, Ch8Builder).
                foreach (var part in new[] { "Brazier", "Flame" })
                    if (copy.transform.Find(part) is { } piece)
                        piece.gameObject.SetActive(false);
                foreach (var t in copy.GetComponentsInChildren<Transform>(true))
                    t.gameObject.layer = k_IgnoreRaycastLayer;
                foreach (var renderer in copy.GetComponentsInChildren<Renderer>(true))
                    renderer.shadowCastingMode = ShadowCastingMode.On;
                // Its silk full (the model's blend shapes start it laid out on the ground, as Chapter 8 needs).
                balloon.gameObject.AddComponent<BalloonFill>().Fill = 1f;
            }
            // Her feet on the basket's floor (3.5 cm, measured for Chapter 8), and a little, as her soles reach just under her root.
            var stand = new GameObject("Stand").transform;
            stand.SetParent(balloon, false);
            stand.localPosition = new Vector3(0f, 0.035f + 0.011f, 0f);
            return (balloon, stand);
        }

        static void AddToBuild()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == k_ScenePath))
                return;
            scenes.Add(new EditorBuildSettingsScene(k_ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
