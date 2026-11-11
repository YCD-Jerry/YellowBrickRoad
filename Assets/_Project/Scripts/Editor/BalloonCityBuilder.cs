using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using YBR.Core;
using YBR.WorldMap;

namespace YBR.EditorTools
{
    /// <summary>
    /// The Emerald City the balloon rises from (docs/design/balloon_ride.md section 11; the user: 「从城里头升空用真的城，然后穿过云层到第五章
    /// 就又是那个贴图城了」): Chapter 6's city as it looks and nothing more, copied from Ch6_EmeraldCity into a scene of its own, set where
    /// Chapter 5's far city (EC2_FarCity) stands on the big map. Only Transform, MeshFilter, MeshRenderer and LODGroup are kept: no director, no
    /// people, no lights, no colliders, no sound, so nothing of Chapter 6 can wake or save. Its meshes and materials are Chapter 6's own assets,
    /// never copies (a mesh that lives only inside Chapter 6's scene, its roads and grounds, is left out; Chapter 5's far meadow lies under it),
    /// so a split web build packs them once for both. The build refuses to save if any of that is not so.
    /// Rebuild after Chapter 6 is rebuilt (TEAM section 6) and commit BalloonCity.unity with it.
    /// Colliders: none (the balloon only rises over it).
    /// </summary>
    public static class BalloonCityBuilder
    {
        const string k_Ch6Scene = "Assets/_Project/Scenes/Ch6_EmeraldCity.unity";
        const string k_ScenePath = WorldLayout.Folder + "/" + ChapterFlow.CityScene + ".unity";

        /// <summary>
        /// What is copied: the city's outside and the plants about it. Its people, marks, zones, the pass curtain and the far forest are not, nor the
        /// gate room and the throne room (rooms: from the balloon not one pixel of them shows, under 0.5/255 at every height, and on the web they are
        /// some 28 MB; docs/reviews/balloon-phase2-20261111).
        /// </summary>
        static readonly string[] k_Parts =
        {
            "Environment/EmeraldCity/Floors", "Environment/EmeraldCity/Walls", "Environment/EmeraldCity/EC_CityGate",
            "Environment/EmeraldCity/Houses", "Environment/EmeraldCity/Skyline", "Environment/EmeraldCity/Skyline2", "Environment/EmeraldCity/Furniture",
            "Environment/EmeraldCity/KeepToStreet", "Environment/EmeraldCity/EC_PalaceFacade",
            "Environment/Country/Boundary", "Environment/Country/Plants",
        };

        /// <summary>
        /// Where the balloon leaves the ground: on the main street (Ch6Builder's StreetStart, a little inside the gate), this far along it, with the
        /// palace ahead. From before the palace gate itself the palace's front filled the picture all the way up.
        /// </summary>
        const string k_Takeoff = "Environment/EmeraldCity/Spots/StreetStart";
        const float k_TakeoffAlong = 34f;

        static readonly HashSet<System.Type> k_Kept = new() { typeof(Transform), typeof(MeshFilter), typeof(MeshRenderer), typeof(LODGroup) };

        [MenuItem("YBR/Build/Balloon City")]
        public static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[YBR] Balloon city: not while playing.");
                return;
            }
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                {
                    Debug.LogWarning("[YBR] Balloon city: not building over an unsaved scene: " + SceneManager.GetSceneAt(i).path);
                    return;
                }
            int meshesBefore = AssetDatabase.FindAssets("t:Mesh", new[] { "Assets" }).Length, materialsBefore = AssetDatabase.FindAssets("t:Material", new[] { "Assets" }).Length;
            EditorSceneManager.OpenScene(WorldLayout.Folder + "/" + WorldLayout.WorldScene + ".unity", OpenSceneMode.Single);
            try
            {
                // Where the far city stands: its bounds and the real city's are the same box (282 x 117 x 164 m), so their centres give the move.
                var tile = EditorSceneManager.OpenScene(WorldLayout.TilePath(5), OpenSceneMode.Additive);
                var far = tile.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MeshRenderer>(true)).FirstOrDefault(r => r.name == "EC2_FarCity");
                var ch6 = EditorSceneManager.OpenScene(k_Ch6Scene, OpenSceneMode.Additive);
                var roots = ch6.GetRootGameObjects();
                Transform Find(string path)
                {
                    int slash = path.IndexOf('/');
                    var root = roots.FirstOrDefault(r => r.name == path.Substring(0, slash));
                    return root != null ? root.transform.Find(path.Substring(slash + 1)) : null;
                }
                var cityGroup = Find("Environment/EmeraldCity");
                if (far == null || cityGroup == null)
                {
                    Debug.LogError("[YBR] Balloon city: no far city in Chapter 5's tile or no city in Chapter 6; nothing built.");
                    return;
                }
                var real = Bounds(cityGroup);
                var move = far.bounds.center - real.center;
                move = new Vector3(Mathf.Round(move.x * 10f) / 10f, Mathf.Round(move.y * 10f) / 10f, Mathf.Round(move.z * 10f) / 10f);
                string fit = $"far city {far.bounds.size:F1}, real {real.size:F1}, moved by {move:F1}";

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                var city = new GameObject("BalloonCity");
                SceneManager.MoveGameObjectToScene(city, scene);
                city.transform.position = move;
                int left = 0;
                var outOfScene = new List<string>();
                foreach (var path in k_Parts)
                {
                    var part = Find(path);
                    if (part == null)
                    {
                        Debug.LogWarning("[YBR] Balloon city: Chapter 6 has no " + path);
                        continue;
                    }
                    var copy = Object.Instantiate(part.gameObject, city.transform);
                    copy.name = part.name;
                    copy.transform.SetLocalPositionAndRotation(part.position, part.rotation);
                    copy.transform.localScale = part.lossyScale;
                    left += Strip(copy, outOfScene);
                }
                var takeoff = Find(k_Takeoff);
                var mark = new GameObject("Takeoff").transform;
                mark.SetParent(city.transform, false);
                mark.localPosition = takeoff != null ? new Vector3(takeoff.position.x, takeoff.position.y, k_TakeoffAlong) : new Vector3(0f, 0.1f, k_TakeoffAlong);

                // The checks: nothing that runs, nothing that isn't Chapter 6's own asset, no new asset made.
                var problems = new List<string>();
                var scripts = city.GetComponentsInChildren<MonoBehaviour>(true);
                if (scripts.Length > 0)
                    problems.Add($"{scripts.Length} scripts left ({string.Join(", ", scripts.Select(s => s.GetType().Name).Distinct())})");
                var others = city.GetComponentsInChildren<Component>(true).Where(c => c != null && !k_Kept.Contains(c.GetType())).ToList();
                if (others.Count > 0)
                    problems.Add($"{others.Count} components besides the four ({string.Join(", ", others.Select(c => c.GetType().Name).Distinct())})");
                var meshes = new HashSet<Mesh>();
                var materials = new HashSet<Material>();
                foreach (var filter in city.GetComponentsInChildren<MeshFilter>(true))
                    if (filter.sharedMesh != null)
                        meshes.Add(filter.sharedMesh);
                foreach (var renderer in city.GetComponentsInChildren<MeshRenderer>(true))
                    foreach (var material in renderer.sharedMaterials)
                        if (material != null)
                            materials.Add(material);
                foreach (var asset in meshes.Cast<Object>().Concat(materials))
                    if (!IsSharedAsset(asset))
                        problems.Add($"{asset.GetType().Name} {asset.name} is not one of Chapter 6's assets");
                if (AssetDatabase.FindAssets("t:Mesh", new[] { "Assets" }).Length != meshesBefore || AssetDatabase.FindAssets("t:Material", new[] { "Assets" }).Length != materialsBefore)
                    problems.Add("a mesh or material asset was made");
                if (problems.Count > 0)
                {
                    Debug.LogError("[YBR] Balloon city NOT saved: " + string.Join("; ", problems.Take(12)));
                    EditorSceneManager.CloseScene(scene, true);
                    return;
                }
                EditorSceneManager.SaveScene(scene, k_ScenePath);
                EditorSceneManager.CloseScene(scene, true);
                AddToBuild();
                Debug.Log($"[YBR] Built balloon city: {fit}; {left} renderers, {meshes.Count} meshes and {materials.Count} materials, all Chapter 6's assets; " +
                    $"left out {outOfScene.Count} pieces whose mesh lives only in Chapter 6's scene ({string.Join(", ", outOfScene.Distinct().Take(8))})");
            }
            finally
            {
                // Hand the editor back as TEAM section 6 rule 11 asks: the World only, as saved (Chapter 6 and the tile closed unsaved).
                EditorSceneManager.OpenScene(WorldLayout.Folder + "/" + WorldLayout.WorldScene + ".unity", OpenSceneMode.Single);
            }
        }

        /// <summary>A real asset file of its own, not something kept inside a scene.</summary>
        static bool IsSharedAsset(Object asset)
        {
            string path = AssetDatabase.GetAssetPath(asset);
            return !string.IsNullOrEmpty(path) && !path.EndsWith(".unity");
        }

        static Bounds Bounds(Transform group)
        {
            var renderers = group.GetComponentsInChildren<Renderer>(true);
            var b = renderers[0].bounds;
            foreach (var r in renderers)
                b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>
        /// Everything but the four kept components off the copy (a few passes: one component can need another gone first); a mesh that lives only
        /// in Chapter 6's scene goes with its renderer. Returns the renderers left.
        /// </summary>
        static int Strip(GameObject copy, List<string> outOfScene)
        {
            foreach (var filter in copy.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || IsSharedAsset(filter.sharedMesh))
                    continue;
                outOfScene.Add(filter.sharedMesh.name);
                if (filter.TryGetComponent<MeshRenderer>(out var renderer))
                    Object.DestroyImmediate(renderer);
                Object.DestroyImmediate(filter);
            }
            for (int pass = 0; pass < 6; pass++)
            {
                bool any = false;
                foreach (var c in copy.GetComponentsInChildren<Component>(true))
                {
                    if (c == null || k_Kept.Contains(c.GetType()))
                        continue;
                    Object.DestroyImmediate(c);
                    any = true;
                }
                if (!any)
                    break;
            }
            // LOD lists that pointed at a renderer now gone keep working (Unity skips the empty ones).
            return copy.GetComponentsInChildren<MeshRenderer>(true).Length;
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
