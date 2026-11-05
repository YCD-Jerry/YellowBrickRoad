using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;
using YBR.Narrative;
using YBR.UI;
using YBR.WorldMap;
using Object = UnityEngine.Object;

namespace YBR.EditorTools
{
    /// <summary>
    /// Turns a chapter's freshly built scene into its tile on the big map (docs/BIGMAP_DESIGN.md 2.1, 4.1).
    /// A chapter builder builds twice: once as always (its own scene, untouched by any of this), and once
    /// as a tile, inside <see cref="Begin"/> (the land flattens towards the seams) and ending in
    /// <see cref="SaveTile"/>, which takes out everything the World has one of (Dorothy, Toto, camera, HUD,
    /// pause menu, systems, sun, global volume, clouds), cuts the ground at the seams, drops what lies past
    /// them and the invisible walls across the road there, copies the chapter's light into a ChunkAtmosphere,
    /// hangs the rest under a ChunkRoot set where WorldLayout puts the chapter, and saves Scenes/World/ChN_Tile.
    /// </summary>
    public static class TileExport
    {
        public const string TileFolder = "Assets/_Project/Scenes/World";

        public static string TilePath(int chapter) => $"{TileFolder}/{WorldLayout.TileScene(chapter)}.unity";

        /// <summary>The chapter being built as a tile, or 0 while building a chapter's own scene.</summary>
        public static int Building { get; private set; }

        public static bool IsBuilding => Building != 0;

        static readonly HashSet<GameObject> s_Drop = new();

        // StoryDirector's own wiring: a tile's director takes these from the World's rig, so missing them is expected.
        static readonly HashSet<string> k_RigFields = new()
        {
            "m_Hud", "m_Cursor", "m_Look", "m_PlayerCamera", "m_CameraFx", "m_Grade",
            "m_Player", "m_Interactor", "m_Hand", "m_WarmGlow", "m_Toto", "m_TotoBark", "m_TotoAnim",
        };

        sealed class Scope : IDisposable
        {
            readonly Action m_End;
            public Scope(Action end) => m_End = end;
            public void Dispose() => m_End?.Invoke();
        }

        /// <summary>
        /// Wrap a chapter's build in this: `using var tile = TileExport.Begin(2, asTile);`. Building its own
        /// scene (asTile false) it does nothing at all; as a tile it flattens the land towards the seams
        /// (OzLand's frame) until disposed.
        /// </summary>
        public static IDisposable Begin(int chapter, bool asTile)
        {
            s_Drop.Clear();
            RoadClearance.ResetAllowed();
            if (!asTile)
            {
                Building = 0;
                return new Scope(null);
            }
            Building = chapter;
            var land = OzLand.UseFrame(WorldLayout.Frame(chapter));
            return new Scope(() =>
            {
                land.Dispose();
                Building = 0;
                s_Drop.Clear();
            });
        }

        /// <summary>Leave this out of the tile (the World has its own, e.g. a far landmark or a wall at a seam). No-op for a chapter's own scene.</summary>
        public static void Drop(GameObject go)
        {
            if (IsBuilding && go != null)
                s_Drop.Add(go);
        }

        /// <summary>Marks a companion (both builds; harmless in a chapter's own scene).</summary>
        public static void Cast(GameObject go, CastRole role)
        {
            if (go == null)
                return;
            if (!go.TryGetComponent<CastMember>(out var tag))
                tag = go.AddComponent<CastMember>();
            tag.Configure(role);
        }

        /// <summary>The road crossing the seams, with the straight ends the next chapter picks up (only while building a tile).</summary>
        public static Vector2[] SeamRoad(Vector2[] bends, bool toEntry = true, bool toExit = true) => IsBuilding ? WorldLayout.SeamRoad(Building, bends, toEntry, toExit) : bends;

        /// <summary>Finish a tile: see the class summary. Logs what it took out and every reference left pointing at it.</summary>
        public static void SaveTile(Scene scene, int chapter)
        {
            var frame = WorldLayout.Frame(chapter);
            var log = new StringBuilder($"[YBR] Tile Ch{chapter}:\n");
            var roots = scene.GetRootGameObjects();
            T[] All<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();

            var directors = All<StoryDirector>();
            var keep = new HashSet<GameObject>();     // what directors point at is never cut away
            foreach (var director in directors)
            {
                keep.Add(director.gameObject);
                foreach (var target in References(director))
                    if (target is GameObject g)
                        keep.Add(g);
                    else if (target is Component c)
                        keep.Add(c.gameObject);
            }

            // ---- Where the chapter starts, before Dorothy and Toto go ----
            var player = All<PlayerController>().FirstOrDefault();
            var toto = directors.Select(d => new SerializedObject(d).FindProperty("m_Toto")?.objectReferenceValue as Component).FirstOrDefault(c => c != null);
            var start = new GameObject("ChapterStart").transform;
            var totoStart = new GameObject("TotoStart").transform;
            if (player != null)
                start.SetPositionAndRotation(player.transform.position, player.transform.rotation);
            if (toto != null)
                totoStart.SetPositionAndRotation(toto.transform.position, toto.transform.rotation);

            // ---- The chapter's light, before the sun and volume go ----
            var atmosphereHolder = new GameObject("Atmosphere");
            var atmosphere = atmosphereHolder.AddComponent<ChunkAtmosphere>();
            CaptureAtmosphere(atmosphere, All<Light>(), All<Volume>(), All<Camera>());

            // ---- What the World has one of ----
            var drop = new HashSet<GameObject>(s_Drop.Where(g => g != null));
            void DropAll<T>(Func<T, bool> when = null) where T : Component
            {
                foreach (var c in All<T>())
                    if (when == null || when(c))
                        drop.Add(c.gameObject);
            }
            if (player != null)
                drop.Add(player.gameObject);
            if (toto != null)
                drop.Add(toto.gameObject);
            // The player's camera only: a chapter's own story cameras (a lock on the bird tree) stay, and the
            // World's brain picks them up like any other.
            DropAll<Camera>(c => c.CompareTag("MainCamera") || c.GetComponent<CinemachineBrain>() != null);
            foreach (var director in directors)
                if (new SerializedObject(director).FindProperty("m_PlayerCamera")?.objectReferenceValue is Component playerCamera)
                    drop.Add(playerCamera.gameObject);
            DropAll<CameraLookDriver>();
            DropAll<CameraFx>();
            DropAll<Hud>();
            DropAll<PauseMenu>();
            DropAll<EventSystem>();
            DropAll<ColorGrade>();
            DropAll<Canvas>(c => c.isRootCanvas && c.renderMode != RenderMode.WorldSpace);
            DropAll<Light>(l => l.type == LightType.Directional);
            DropAll<Volume>(v => v.isGlobal);
            foreach (var t in All<Transform>())
                if (t.name == "Clouds")
                    drop.Add(t.gameObject);
            // A director's own object stays (only its systems go); so does anything a director needs.
            drop.RemoveWhere(g => g.GetComponentInChildren<StoryDirector>(true) != null);

            // Seam walls: invisible solid colliders across the road near a seam.
            foreach (var wall in SeamWalls(All<Collider>(), chapter))
                if (drop.Add(wall.gameObject))
                    log.AppendLine($"  seam wall dropped: {Path(wall.transform)}");

            // Past the seams: anything solid or seen whose pivot lies beyond, except the roads, the grass,
            // the ground (cut below) and what a director needs.
            var grounds = Grounds(All<MeshFilter>());
            foreach (var t in All<Transform>())
            {
                if (frame.Contains(t.position.z, -0.5f) || (t.hideFlags & HideFlags.DontSave) != 0)
                    continue;
                if (!t.TryGetComponent<Renderer>(out _) && !(t.TryGetComponent<Collider>(out var col) && !col.isTrigger))
                    continue;
                if (t.GetComponentInParent<RoadPath>(true) != null || t.GetComponentInParent<GrassField>(true) != null)
                    continue;
                if (grounds.Contains(t.gameObject) || keep.Contains(t.gameObject) || t.GetComponentInChildren<StoryDirector>(true) != null)
                    continue;
                drop.Add(t.gameObject);
            }
            log.AppendLine($"  {drop.Count} objects left out");

            // Remember everything going, then check who still points at it.
            var gone = new HashSet<int>();
            foreach (var g in drop)
                foreach (var t in g.GetComponentsInChildren<Transform>(true))
                {
                    gone.Add(t.gameObject.GetInstanceID());
                    foreach (var c in t.GetComponents<Component>())
                        if (c != null)
                            gone.Add(c.GetInstanceID());
                }

            // Systems on a director's object (cursor, debug keys, audio) go; the director stays.
            foreach (var director in directors)
                foreach (var c in director.GetComponents<MonoBehaviour>())
                    if (c is CursorController or DebugHotkeys or AudioDirector)
                    {
                        gone.Add(c.GetInstanceID());
                        Object.DestroyImmediate(c);
                    }

            foreach (var g in drop)
                if (g != null)
                    Object.DestroyImmediate(g);

            // ---- Cut the ground at the seams ----
            foreach (var g in grounds.Where(g => g != null))
            {
                var filter = g.GetComponent<MeshFilter>();
                // Wholly inside, nothing to cut: a copy would go into the scene, Chapter 5's merged far trees 140 MB of it beside the asset they are already in.
                var inside = g.GetComponent<Renderer>().bounds;
                if (frame.Contains(inside.min.z) && frame.Contains(inside.max.z))
                    continue;
                var cut = MeshClip.ToBand(filter.sharedMesh, g.transform, frame);
                if (g.TryGetComponent<MeshCollider>(out var collider) && collider.sharedMesh == filter.sharedMesh)
                    collider.sharedMesh = cut;
                filter.sharedMesh = cut;
                log.AppendLine($"  ground cut: {Path(g.transform)} ({cut.vertexCount} vertices)");
            }

            // ---- Strips near the seams, for the colour blend (SeamBlend, the user, 2026-10-30) ----
            // The biggest ground that reaches a seam, and every other in its material: with far land around her, only the biggest left a straight line where she walks (N-100, z 30 of Chapter 4).
            Material seamGround = null;
            foreach (var g in grounds.Where(g => g != null && g.TryGetComponent<MeshRenderer>(out _))
                .OrderByDescending(g => { var b = g.GetComponent<Renderer>().bounds.size; return b.x * b.z; }))
            {
                var material = g.GetComponent<MeshRenderer>().sharedMaterial;
                if (seamGround != null && material != seamGround)
                    continue;
                string strips = SeamStrips(g, chapter);
                log.Append(strips);
                if (strips.Length > 0)
                    seamGround = material;
            }

            // ---- The seams' bare strip filled with meadow, trees and undergrowth (the user, 2026-10-30) ----
            log.Append(Ch0GrayboxBuilder.FillSeams(scene, chapter));
            log.Append(Ch0GrayboxBuilder.FillGround(scene, chapter));

            // ---- Nothing stands on the yellow brick road (the user, 2026-10-28) ----
            log.Append(RoadClearance.Apply(scene, keep));

            // ---- References still pointing at what went ----
            int missing = 0;
            foreach (var behaviour in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)))
            {
                if (behaviour == null)
                    continue;
                var so = new SerializedObject(behaviour);
                var p = so.GetIterator();
                while (p.Next(true))
                {
                    if (p.propertyType != SerializedPropertyType.ObjectReference || !gone.Contains(p.objectReferenceInstanceIDValue))
                        continue;
                    if (behaviour is StoryDirector && k_RigFields.Contains(p.propertyPath))
                        continue;
                    log.AppendLine($"  REBIND {behaviour.GetType().Name}.{p.propertyPath} on {Path(behaviour.transform)}");
                    missing++;
                }
            }

            // ---- Hang it all under the chunk, where the map puts it ----
            var root = new GameObject("Chunk");
            foreach (var g in scene.GetRootGameObjects())
                if (g != root)
                    g.transform.SetParent(root.transform, true);
            atmosphereHolder.transform.SetParent(root.transform, false);
            var chunk = root.AddComponent<ChunkRoot>();
            chunk.Configure(chapter, frame, start, toto != null ? totoStart : null);
            // The tile's NavMesh is baked after it loads: an agent saved on would wake with nothing under it
            // ("Failed to create agent", the commander, 2026-10-31), so the tile switches them on after the bake.
            var held = root.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(true).Where(a => a.enabled).ToArray();
            foreach (var agent in held)
                agent.enabled = false;
            chunk.HoldAgents(held);
            if (held.Length > 0)
                log.AppendLine($"  {held.Length} agents held off until the NavMesh: {string.Join(", ", held.Select(a => a.name))}");
            if (toto == null)
                Object.DestroyImmediate(totoStart.gameObject);
            var pose = WorldLayout.PoseOf(chapter);
            root.transform.SetPositionAndRotation(pose.position, pose.rotation);

            ProjectSetup.EnsureFolder(TileFolder);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, TilePath(chapter));
            log.AppendLine($"  {missing} references to rebind; saved {TilePath(chapter)}");
            if (missing > 0)
                Debug.LogWarning(log.ToString());
            else
                Debug.Log(log.ToString());
        }

        /// <summary>
        /// Splits the ground within <see cref="SeamBlend.Band"/> of each seam into sub-meshes <see cref="SeamBlend.Strip"/>
        /// metres wide (by each triangle's middle, in world z once posed) and adds a <see cref="GroundTint"/> that
        /// colours them; the collider keeps the same mesh.
        /// </summary>
        static string SeamStrips(GameObject ground, int chapter)
        {
            var filter = ground.GetComponent<MeshFilter>();
            var renderer = ground.GetComponent<MeshRenderer>();
            var material = renderer.sharedMaterial;
            if (filter.sharedMesh == null || material == null || !material.HasProperty("_BaseColor"))
                return "";
            bool hasBefore = SeamBlend.SeamAfter(chapter - 1, out float before);
            bool hasAfter = SeamBlend.SeamAfter(chapter, out float after);
            if (!hasBefore && !hasAfter)
                return "";
            var pose = WorldLayout.PoseOf(chapter);
            float WorldZ(Vector3 local) => (pose.position + pose.rotation * ground.transform.TransformPoint(local)).z;

            var mesh = filter.sharedMesh;
            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            var groups = new SortedDictionary<int, List<int>>();
            for (int i = 0; i < triangles.Length; i += 3)
            {
                float z = WorldZ((vertices[triangles[i]] + vertices[triangles[i + 1]] + vertices[triangles[i + 2]]) / 3f);
                int key = 0;
                if (hasBefore && z - before < SeamBlend.Band)
                    key = 1 + Mathf.Clamp(Mathf.FloorToInt((z - before) / SeamBlend.Strip), 0, 999);
                else if (hasAfter && after - z < SeamBlend.Band)
                    key = 1000 + Mathf.Clamp(Mathf.FloorToInt((after - z) / SeamBlend.Strip), 0, 999);
                if (!groups.TryGetValue(key, out var list))
                    groups[key] = list = new List<int>();
                list.Add(triangles[i]);
                list.Add(triangles[i + 1]);
                list.Add(triangles[i + 2]);
            }
            if (groups.Count < 2)
                return "";

            var split = Object.Instantiate(mesh);
            split.name = mesh.name;
            split.subMeshCount = groups.Count;
            var stripZ = new float[groups.Count];
            int index = 0;
            foreach (var (key, list) in groups)
            {
                split.SetTriangles(list, index, false);
                stripZ[index] = key == 0 ? float.NaN
                    : key < 1000 ? before + (key - 1 + 0.5f) * SeamBlend.Strip
                    : after - (key - 1000 + 0.5f) * SeamBlend.Strip;
                index++;
            }
            split.RecalculateBounds();
            if (ground.TryGetComponent<MeshCollider>(out var collider) && collider.sharedMesh == mesh)
                collider.sharedMesh = split;
            filter.sharedMesh = split;
            renderer.sharedMaterials = Enumerable.Repeat(material, groups.Count).ToArray();
            if (!ground.TryGetComponent<GroundTint>(out var tint))
                tint = ground.AddComponent<GroundTint>();
            tint.Configure(chapter, material.GetColor("_BaseColor"), stripZ);
            return $"  seam blend: {Path(ground.transform)} in {groups.Count - 1} strips of {SeamBlend.Strip:F0} m\n";
        }

        static IEnumerable<Object> References(Object o)
        {
            var p = new SerializedObject(o).GetIterator();
            while (p.Next(true))
                if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue != null)
                    yield return p.objectReferenceValue;
        }

        /// <summary>Big flat meshes are the ground (more than 60 m each way).</summary>
        internal static HashSet<GameObject> Grounds(IEnumerable<MeshFilter> filters)
        {
            var grounds = new HashSet<GameObject>();
            foreach (var f in filters)
            {
                if (f.sharedMesh == null || (f.hideFlags & HideFlags.DontSave) != 0)
                    continue;
                var size = f.TryGetComponent<Renderer>(out var r) ? r.bounds.size : Vector3.zero;
                if (size.x > 60f && size.z > 60f && size.y < 40f)
                    grounds.Add(f.gameObject);
            }
            return grounds;
        }

        /// <summary>
        /// Invisible solid walls within 25 m of a seam whose bounds reach the road there (4 m either side of it). At a short seam, with the story close by, only
        /// those across the seam itself (N-100: Chapter 4's bridge deck, rails and gulf walls stand within 25 m of its north seam and must stay).
        /// </summary>
        static IEnumerable<Collider> SeamWalls(IEnumerable<Collider> colliders, int chapter)
        {
            var c = WorldLayout.Get(chapter);
            var seams = new List<(Vector2 at, float reach)>();
            if (c.HasEntry)
                seams.Add((c.Entry, c.ShortEntry ? 1f : 25f));
            if (c.HasExit)
                seams.Add((c.Exit, c.ShortExit ? 1f : 25f));
            foreach (var collider in colliders)
            {
                if (collider.isTrigger || Seen(collider.gameObject) || collider is MeshCollider || collider is CharacterController)
                    continue;
                // Only walls nobody sees (a renderer switched off counts as none: Chapter 4's SouthWall, 2026-10-28):
                // a trunk's or a fence's collider sits beside the thing it stands for.
                var group = collider.transform.parent;
                if (group != null && SeenBelow(group))
                    continue;
                // Nor anyone in the story (a figure's body collider on its root, its model below).
                if (SeenBelow(collider.transform) || collider.GetComponentInParent<CastMember>(true) != null
                    || collider.GetComponent<UnityEngine.AI.NavMeshAgent>() != null)
                    continue;
                var b = collider.bounds;
                foreach (var (s, reach) in seams)
                {
                    bool nearSeam = b.max.z > s.y - reach && b.min.z < s.y + reach;
                    bool acrossRoad = b.max.x > s.x - 4f && b.min.x < s.x + 4f;
                    if (nearSeam && acrossRoad)
                    {
                        yield return collider;
                        break;
                    }
                }
            }
        }

        static bool Seen(GameObject g) => g.TryGetComponent<Renderer>(out var r) && r.enabled;

        static bool SeenBelow(Transform t)
        {
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                if (r.enabled)
                    return true;
            return false;
        }

        static void CaptureAtmosphere(ChunkAtmosphere a, Light[] lights, Volume[] volumes, Camera[] cameras)
        {
            var sun = lights.FirstOrDefault(l => l.type == LightType.Directional && l.isActiveAndEnabled) ?? lights.FirstOrDefault(l => l.type == LightType.Directional);
            if (sun != null)
            {
                a.SunRotation = sun.transform.rotation;
                a.SunColor = sun.color;
                a.SunIntensity = sun.intensity;
                a.ShadowStrength = sun.shadowStrength;
            }
            a.AmbientMode = RenderSettings.ambientMode;
            a.AmbientLight = RenderSettings.ambientLight;
            a.AmbientSky = RenderSettings.ambientSkyColor;
            a.AmbientEquator = RenderSettings.ambientEquatorColor;
            a.AmbientGround = RenderSettings.ambientGroundColor;
            a.AmbientIntensity = RenderSettings.ambientIntensity;
            a.Fog = RenderSettings.fog;
            a.FogMode = RenderSettings.fogMode;
            a.FogColor = RenderSettings.fogColor;
            a.FogDensity = RenderSettings.fogDensity;
            a.FogStart = RenderSettings.fogStartDistance;
            a.FogEnd = RenderSettings.fogEndDistance;
            a.Skybox = RenderSettings.skybox;
            var camera = cameras.FirstOrDefault(c => c.CompareTag("MainCamera")) ?? cameras.FirstOrDefault();
            if (camera != null)
            {
                a.ClearFlags = camera.clearFlags;
                a.Background = camera.backgroundColor;
            }
            var global = volumes.FirstOrDefault(v => v.isGlobal);
            if (global != null)
                a.Profile = global.sharedProfile;
        }

        static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;
    }

    /// <summary>Cuts a mesh to the stretch of land between a frame's seams (triangles split exactly on the seam lines).</summary>
    static class MeshClip
    {
        struct V
        {
            public Vector3 P;
            public Vector3 N;
            public Vector2 Uv;
        }

        /// <summary>Vertices at the same place with the same UV are one (the grid's, and the new ones on a seam line).</summary>
        static (int, int, int, int, int) Key(V v) =>
            (Mathf.RoundToInt(v.P.x * 1000f), Mathf.RoundToInt(v.P.y * 1000f), Mathf.RoundToInt(v.P.z * 1000f),
             Mathf.RoundToInt(v.Uv.x * 100000f), Mathf.RoundToInt(v.Uv.y * 100000f));

        public static Mesh ToBand(Mesh source, Transform owner, LandFrame frame)
        {
            var positions = source.vertices;
            var normals = source.normals;
            var uvs = source.uv;
            bool hasN = normals.Length == positions.Length, hasUv = uvs.Length == positions.Length;
            var tris = new List<V[]>();
            var indices = source.triangles;
            for (int i = 0; i < indices.Length; i += 3)
            {
                var tri = new V[3];
                for (int k = 0; k < 3; k++)
                {
                    int v = indices[i + k];
                    tri[k] = new V { P = positions[v], N = hasN ? normals[v] : Vector3.up, Uv = hasUv ? uvs[v] : Vector2.zero };
                }
                tris.Add(tri);
            }
            // The planes in the mesh's own space: land z = seam, the tile being built at the land's origin.
            float Z(Vector3 local) => owner.TransformPoint(local).z;
            if (frame.HasSouth)
                tris = Clip(tris, v => Z(v.P) - frame.South);
            if (frame.HasNorth)
                tris = Clip(tris, v => frame.North - Z(v.P));

            var outP = new List<Vector3>();
            var outN = new List<Vector3>();
            var outUv = new List<Vector2>();
            var outT = new List<int>();
            var index = new Dictionary<(int, int, int, int, int), int>();
            foreach (var tri in tris)
                foreach (var v in tri)
                {
                    var key = Key(v);
                    if (!index.TryGetValue(key, out int at))
                    {
                        at = outP.Count;
                        index[key] = at;
                        outP.Add(v.P);
                        outN.Add(v.N);
                        outUv.Add(v.Uv);
                    }
                    outT.Add(at);
                }
            var mesh = new Mesh { name = source.name + "_Tile" };
            if (outP.Count > 65535)
                mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(outP);
            mesh.SetNormals(outN);
            if (hasUv)
                mesh.SetUVs(0, outUv);
            mesh.SetTriangles(outT, 0);
            mesh.RecalculateBounds();
            if (!hasN)
                mesh.RecalculateNormals();
            mesh.Optimize();
            return mesh;
        }

        /// <summary>Keeps the part of each triangle where side(v) >= 0, splitting triangles that cross.</summary>
        static List<V[]> Clip(List<V[]> tris, Func<V, float> side)
        {
            var result = new List<V[]>(tris.Count);
            var poly = new List<V>(4);
            foreach (var tri in tris)
            {
                float d0 = side(tri[0]), d1 = side(tri[1]), d2 = side(tri[2]);
                if (d0 >= 0f && d1 >= 0f && d2 >= 0f)
                {
                    result.Add(tri);
                    continue;
                }
                if (d0 < 0f && d1 < 0f && d2 < 0f)
                    continue;
                poly.Clear();
                var d = new[] { d0, d1, d2 };
                for (int i = 0; i < 3; i++)
                {
                    int j = (i + 1) % 3;
                    if (d[i] >= 0f)
                        poly.Add(tri[i]);
                    if ((d[i] >= 0f) != (d[j] >= 0f))
                    {
                        float t = d[i] / (d[i] - d[j]);
                        poly.Add(new V
                        {
                            P = Vector3.Lerp(tri[i].P, tri[j].P, t),
                            N = Vector3.Lerp(tri[i].N, tri[j].N, t).normalized,
                            Uv = Vector2.Lerp(tri[i].Uv, tri[j].Uv, t),
                        });
                    }
                }
                for (int k = 1; k + 1 < poly.Count; k++)
                    result.Add(new[] { poly[0], poly[k], poly[k + 1] });
            }
            return result;
        }
    }
}
