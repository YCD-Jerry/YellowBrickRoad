using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using YBR.Gameplay;

namespace YBR.EditorTools
{
    /// <summary>
    /// Data checks for how the companions walk (G-8, 2026-11-02), run in edit mode, never in Play. For a chapter scene:
    /// 1. what is placed with no collider but stands on walkable ground (a leg can go through it); 2. each companion's
    /// capsule against his model's real width; 3. a fixed-step simulation of the party following a Dorothy who walks at
    /// random about the chapter: the real <see cref="PartyStroll"/> on the baked meshes, old way and new way, reporting
    /// how far they stay, how often someone is out of her sight, overlapping her or inside something solid.
    /// The simulation walks the path corners itself (no NavMeshAgent outside Play), so agent avoidance is not in it.
    /// </summary>
    public static class CompanionChecks
    {
        static readonly Regex k_NotSolidByRule = new("grass|flower|petal|clover|plant_|cloud|water|brook|road|brick|plaza|fern|mushroom|leaf|leaves|ground|land|meadow|wheat|corn|sunflower|pebble|smoke|dust|sky|poppy|moss|shadow|glow|light|effect|stars?$", RegexOptions.IgnoreCase);

        const float k_Step = 0.1f;
        const float k_Seconds = 300f;
        const float k_HerWalk = 1.4f, k_HerRun = 4.2f;

        struct Who
        {
            public string Name;
            public PartyStroll.Temper Temper;
            public float Radius, Run;
        }

        static readonly Who[] k_Party =
        {
            new() { Name = "Toto", Temper = PartyStroll.Temper.Lively, Radius = 0.2f, Run = 4.5f },
            new() { Name = "Scarecrow", Temper = PartyStroll.Temper.Roamer, Radius = 0.3f, Run = 4.6f },
            new() { Name = "TinWoodman", Temper = PartyStroll.Temper.Steady, Radius = 0.32f, Run = 4.2f },
            new() { Name = "Lion", Temper = PartyStroll.Temper.Laggard, Radius = 0.55f, Run = 5.5f },
        };

        [MenuItem("YBR/Check/Companions (open scene)")]
        static void RunOpen() => Debug.Log(RunOn(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path));

        /// <summary>
        /// Opens the scene, bakes both meshes, reports; the scene is not saved. `widenTrunks`: a scene not yet rebuilt
        /// since the trees' colliders grew, so they are widened here first, to see what its rebuild will do.
        /// </summary>
        public static string RunOn(string scenePath, bool widenTrunks = false)
        {
            if (EditorApplication.isPlaying)
                return "skipped: playing";
            NavAgents.Walker();
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var report = new StringBuilder();
            report.AppendLine($"## {scene.name}" + (widenTrunks ? " (trunks widened in memory: as after its rebuild)" : ""));
            if (widenTrunks)
                foreach (var capsule in Object.FindObjectsByType<CapsuleCollider>(FindObjectsSortMode.None))
                    if (capsule.name == "Trunk" && capsule.transform.parent != null)
                        capsule.radius *= Ch0GrayboxBuilder.TreeSolidGrowth(capsule.transform.parent.name);
            foreach (var surface in Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None))
            {
                surface.BuildNavMesh();
                WalkerMesh.AddSurface(surface)?.BuildNavMesh();
            }
            Physics.SyncTransforms();
            var triangulation = NavMesh.CalculateTriangulation();
            if (triangulation.vertices.Length == 0)
            {
                report.AppendLine("no NavMesh baked in edit mode (its ground is made on load): skipped");
                return report.ToString();
            }
            var dog = new NavMeshQueryFilter { agentTypeID = NavAgents.Dog(), areaMask = NavMesh.AllAreas };
            var walker = new NavMeshQueryFilter { agentTypeID = WalkerMesh.k_TypeId, areaMask = NavMesh.AllAreas };
            var random = new System.Random(11);
            var start = BestStart(triangulation.vertices, dog, random);
            Reach(report, triangulation.vertices, start, dog, walker, random);
            Bodies(report);
            Colliders(report, walker);
            foreach (bool improved in new[] { false, true })
                Simulate(report, improved, start, dog, walker);
            return report.ToString();
        }

        /// <summary>The point from which the most of the Dog mesh can be reached (a scene may have shut rooms).</summary>
        static Vector3 BestStart(Vector3[] vertices, NavMeshQueryFilter dog, System.Random random)
        {
            var path = new NavMeshPath();
            Vector3 best = vertices[0];
            int bestCount = -1;
            for (int i = 0; i < 8; i++)
            {
                if (!NavMesh.SamplePosition(vertices[random.Next(vertices.Length)], out var from, 1f, dog))
                    continue;
                int count = 0;
                for (int j = 0; j < 30; j++)
                    if (NavMesh.SamplePosition(vertices[random.Next(vertices.Length)], out var to, 1f, dog)
                        && NavMesh.CalculatePath(from.position, to.position, dog, path) && path.status == NavMeshPathStatus.PathComplete)
                        count++;
                if (count > bestCount)
                {
                    bestCount = count;
                    best = from.position;
                }
            }
            return best;
        }

        /// <summary>Can the wider mesh still get everywhere the old one could? A shut door or a narrow gap shows here.</summary>
        static void Reach(StringBuilder report, Vector3[] vertices, Vector3 start, NavMeshQueryFilter dog, NavMeshQueryFilter walker, System.Random random)
        {
            var path = new NavMeshPath();
            int onDog = 0, onWalker = 0;
            var missed = new List<Vector3>();
            bool startOn = NavMesh.SamplePosition(start, out var walkerStart, 1.5f, walker);
            for (int i = 0; i < 300; i++)
            {
                if (!NavMesh.SamplePosition(vertices[random.Next(vertices.Length)], out var to, 1f, dog)
                    || !NavMesh.CalculatePath(start, to.position, dog, path) || path.status != NavMeshPathStatus.PathComplete)
                    continue;
                onDog++;
                if (startOn && NavMesh.SamplePosition(to.position, out var w, 1f, walker)
                    && NavMesh.CalculatePath(walkerStart.position, w.position, walker, path) && path.status == NavMeshPathStatus.PathComplete)
                    onWalker++;
                else if (missed.Count < 6)
                    missed.Add(to.position);
            }
            report.AppendLine($"reach: of {onDog} points Toto's mesh gets to, the walkers' gets to {onWalker}" + (missed.Count > 0 ? "; missed e.g. " + string.Join(" ", missed.Select(p => $"({p.x:F0},{p.z:F0})")) : ""));
        }

        /// <summary>Every companion in the scene: capsule against the model's width.</summary>
        static void Bodies(StringBuilder report)
        {
            foreach (var follower in Object.FindObjectsByType<CompanionFollower>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var capsule = follower.GetComponent<CapsuleCollider>();
                var agent = follower.GetComponent<NavMeshAgent>();
                var model = follower.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(r => r.bounds).ToArray();
                if (model.Length == 0)
                    continue;
                var bounds = model[0];
                foreach (var b in model)
                    bounds.Encapsulate(b);
                report.AppendLine($"body {follower.name}: capsule r {(capsule != null ? capsule.radius : 0f):F2}, agent r {(agent != null ? agent.radius : 0f):F2}, model {bounds.size.x:F2} x {bounds.size.z:F2} x {bounds.size.y:F2} (T-pose arms in the width)");
            }
        }

        /// <summary>Tall things with no collider where a walker can stand: the scene's holes.</summary>
        static void Colliders(StringBuilder report, NavMeshQueryFilter walker)
        {
            int checkedCount = 0;
            var holes = new Dictionary<string, (int count, Vector3 at)>();
            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                var b = renderer.bounds;
                if (b.size.y < 0.35f || Mathf.Max(b.size.x, b.size.z) < 0.15f || Mathf.Max(b.size.x, b.size.z) > 30f)
                    continue;
                if (renderer.GetComponentInParent<Animator>() != null || renderer.GetComponentInParent<NavMeshAgent>() != null || renderer.GetComponentInParent<ParticleSystem>() != null)
                    continue;
                // The thing's own name and its model's: a parent like Meadow says nothing about what stands in it.
                var model = PrefabUtility.GetNearestPrefabInstanceRoot(renderer);
                if (k_NotSolidByRule.IsMatch(renderer.name + "/" + (model != null ? model.name : "")))
                    continue;
                checkedCount++;
                var low = new Vector3(b.center.x, b.min.y + b.size.y * 0.2f, b.center.z);
                var half = new Vector3(Mathf.Max(0.05f, b.extents.x * 0.6f), b.size.y * 0.15f, Mathf.Max(0.05f, b.extents.z * 0.6f));
                bool solid = Physics.OverlapBox(low, half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore).Any(c => c.bounds.size.y > 0.2f && c.bounds.size.x < 60f);
                if (solid || !NavMesh.SamplePosition(new Vector3(b.center.x, b.min.y, b.center.z), out _, 0.3f, walker))
                    continue;
                holes.TryGetValue(renderer.name, out var seen);
                holes[renderer.name] = (seen.count + 1, b.center);
            }
            report.AppendLine($"colliders: {checkedCount} tall things checked, {holes.Values.Sum(h => h.count)} with no collider on walkable ground" + (holes.Count > 0 ? ":" : ""));
            foreach (var hole in holes.OrderByDescending(h => h.Value.count).Take(15))
                report.AppendLine($"  {hole.Key} x{hole.Value.count} e.g. ({hole.Value.at.x:F1},{hole.Value.at.z:F1})");
        }

        sealed class Member
        {
            public Who Who;
            public PartyStroll Stroll;
            public Vector3 Position;
            public NavMeshPath Path = new();
            public int Corner;
            public readonly List<float> Gaps = new();
            public int Unseen, OverHer, Inside, Teleports, Samples;
            public int Ahead, Behind, Paused, Walked, Jogged, Ran, OnPoint, OnToto;
            public float Bearing, Turned;
            public readonly Dictionary<string, int> InsideOf = new();
            public readonly Dictionary<string, int> FarAt = new();
        }

        /// <summary>The party on a Dorothy who walks to random places for five minutes. `improved` false: the way it was.</summary>
        static void Simulate(StringBuilder report, bool improved, Vector3 start, NavMeshQueryFilter dog, NavMeshQueryFilter walker)
        {
            var random = new System.Random(5);
            var party = k_Party.Select((who, i) => new Member { Who = who, Stroll = new PartyStroll(who.Temper, 100 + i), Position = start }).ToArray();
            var herPath = new NavMeshPath();
            var her = start;
            var heading = Vector3.forward;
            var herCorners = new Vector3[0];
            int herCorner = 0;
            float herPause = 0f, herSpeedNow = 0f, herPace = k_HerWalk;
            var last = her;
            var cameraObject = new GameObject("CheckCamera") { hideFlags = HideFlags.HideAndDontSave };
            var camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.fieldOfView = 55f;
            camera.aspect = 16f / 9f;
            var planes = new Plane[6];
            var triangulation = NavMesh.CalculateTriangulation().vertices;
            var others = new List<Vector3>();
            var points = Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None).Select(p => p.transform.position).ToList();

            NavMeshQueryFilter FilterOf(Member m) => improved && m.Who.Temper != PartyStroll.Temper.Lively ? walker : dog;
            for (int tick = 0; tick * k_Step < k_Seconds; tick++)
            {
                float time = tick * k_Step;
                // Dorothy.
                if (herPause > 0f)
                    herPause -= k_Step;
                else if (herCorner >= herCorners.Length)
                {
                    herPause = random.NextDouble() < 0.25 ? 2f + (float)random.NextDouble() * 3f : 0f;
                    herPace = random.NextDouble() < 0.6 ? k_HerRun : k_HerWalk;
                    for (int tries = 0; tries < 12; tries++)
                    {
                        var near = her + Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f) * Vector3.forward * (12f + (float)random.NextDouble() * 25f);
                        if (NavMesh.SamplePosition(near, out var to, 3f, dog) && NavMesh.CalculatePath(her, to.position, dog, herPath) && herPath.status == NavMeshPathStatus.PathComplete)
                        {
                            herCorners = herPath.corners;
                            herCorner = 1;
                            break;
                        }
                    }
                }
                else
                {
                    float left = herPace * k_Step;
                    while (left > 0f && herCorner < herCorners.Length)
                    {
                        var to = herCorners[herCorner] - her;
                        if (to.magnitude <= left)
                        {
                            left -= to.magnitude;
                            her = herCorners[herCorner++];
                        }
                        else
                        {
                            her += to.normalized * left;
                            left = 0f;
                        }
                    }
                }
                var moved = her - last;
                moved.y = 0f;
                last = her;
                herSpeedNow = Mathf.Lerp(herSpeedNow, moved.magnitude / k_Step, 0.4f);
                if (moved.sqrMagnitude > 1e-4f)
                    heading = Vector3.Slerp(heading, moved.normalized, 0.25f).normalized;
                camera.transform.position = her - heading * 4.5f + Vector3.up * 2.2f;
                camera.transform.LookAt(her + Vector3.up * 1.1f);
                GeometryUtility.CalculateFrustumPlanes(camera, planes);
                bool InView(Vector3 p) => GeometryUtility.TestPlanesAABB(planes, new Bounds(p + Vector3.up * 0.8f, new Vector3(0.6f, 1.6f, 0.6f)));

                foreach (var m in party)
                {
                    var filter = FilterOf(m);
                    Vector3 ClearLine(Vector3 from, Vector3 to)
                    {
                        if (!NavMesh.SamplePosition(from, out var s, 1.5f, filter))
                            return to;
                        return NavMesh.Raycast(s.position, to, out var hit, filter) ? hit.position : to;
                    }
                    float body = m.Stroll.Body;
                    float gap = Flat(m.Position - her).magnitude;
                    if (tick % 2 == 0)
                    {
                        others.Clear();
                        foreach (var o in party)
                            if (o != m)
                                others.Add(o.Stroll.Goal);
                        m.Stroll.Tick(time, her, heading, herSpeedNow, m.Position, others, points, improved ? ClearLine : null, improved ? InView : null, 1f);
                        var goal = PartyStroll.KeepOut(m.Stroll.Goal, her, heading * herSpeedNow, PartyStroll.k_HerBody + body + 0.15f);
                        if (NavMesh.SamplePosition(goal, out var on, 2f, filter) && NavMesh.SamplePosition(m.Position, out var self, 2f, filter)
                            && NavMesh.CalculatePath(self.position, on.position, filter, m.Path) && m.Path.status != NavMeshPathStatus.PathInvalid)
                            m.Corner = 1;
                        // As WatchForLost: too far, or the way back is long or broken (he is on the far side of something).
                        float way = 0f;
                        for (int c = 1; c < m.Path.corners.Length; c++)
                            way += Vector3.Distance(m.Path.corners[c - 1], m.Path.corners[c]);
                        bool broken = m.Path.status != NavMeshPathStatus.PathComplete;
                        bool seen = InView(m.Position) && !Physics.Linecast(her + Vector3.up * 1.2f, m.Position + Vector3.up * 1.2f, ~(1 << 2), QueryTriggerInteraction.Ignore);
                        if (improved && !seen && (gap > 14f || (gap > 6f && (broken || way > 22f)) || (gap > 8f && (broken || way > gap * 1.5f))))
                            for (int i = 0; i < 24; i++)
                            {
                                var near = her + Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward * (4f + i % 3 * 1.5f);
                                if (NavMesh.SamplePosition(near, out var there, 1f, filter) && !InView(there.position) && Flat(ClearLine(her, there.position) - there.position).sqrMagnitude < 0.1f)
                                {
                                    m.Position = there.position;
                                    m.Teleports++;
                                    m.Corner = int.MaxValue;
                                    break;
                                }
                            }
                    }
                    if (m.Stroll.Current != PartyStroll.Gait.Pause && m.Corner < m.Path.corners.Length)
                    {
                        float left = m.Stroll.Speed(herSpeedNow, m.Who.Run) * k_Step;
                        var corners = m.Path.corners;
                        while (left > 0f && m.Corner < corners.Length)
                        {
                            var to = corners[m.Corner] - m.Position;
                            if (to.magnitude <= left)
                            {
                                left -= to.magnitude;
                                m.Position = corners[m.Corner++];
                            }
                            else
                            {
                                m.Position += to.normalized * left;
                                left = 0f;
                            }
                        }
                    }
                    // A body wider than the mesh's margin keeps off its edges, as KeepOffEdges does.
                    float extra = improved ? Mathf.Max(m.Who.Radius, body * 0.8f) - (filter.agentTypeID == WalkerMesh.k_TypeId ? WalkerMesh.k_Radius : 0.2f) : 0f;
                    if (extra > 0.01f && NavMesh.FindClosestEdge(m.Position, out var rim, filter) && rim.distance < extra)
                    {
                        var pushed = m.Position + Flat(rim.normal).normalized * Mathf.Min(extra - rim.distance, 0.8f * k_Step);
                        m.Position = NavMesh.Raycast(rim.position, pushed, out var stop, filter) ? stop.position : pushed;
                    }
                    // The hard separation from her, as LateUpdate does it, along the mesh.
                    var apart = PartyStroll.Separate(her, m.Position, PartyStroll.k_HerBody + (improved ? Mathf.Min(m.Who.Radius, body) : body), heading * herSpeedNow);
                    if (NavMesh.SamplePosition(m.Position, out var a, 1f, filter))
                        m.Position = NavMesh.Raycast(a.position, apart, out var edge, filter) ? edge.position : apart;

                    // Everybody keeps off Toto, as KeepOffEveryone does: he is pushed out of each one's circle.
                    if (m.Who.Temper == PartyStroll.Temper.Lively)
                        foreach (var o in party)
                            if (o != m && NavMesh.SamplePosition(m.Position, out var t0, 1f, filter))
                            {
                                var clear = PartyStroll.Separate(o.Position, m.Position, o.Who.Radius + 0.1f + body, heading);
                                m.Position = NavMesh.Raycast(t0.position, clear, out var t1, filter) ? t1.position : clear;
                            }

                    if (tick % 5 != 0)
                        continue;
                    m.Samples++;
                    var rel = Flat(m.Position - her);
                    float along = Vector3.Dot(rel, heading);
                    if (along > 1f)
                        m.Ahead++;
                    else if (along < -1f)
                        m.Behind++;
                    float bearing = Vector3.SignedAngle(heading, rel, Vector3.up);
                    if (m.Samples > 1)
                        m.Turned += Mathf.Abs(Mathf.DeltaAngle(m.Bearing, bearing));
                    m.Bearing = bearing;
                    switch (m.Stroll.Current)
                    {
                        case PartyStroll.Gait.Pause: m.Paused++; break;
                        case PartyStroll.Gait.Walk: m.Walked++; break;
                        case PartyStroll.Gait.Jog: m.Jogged++; break;
                        default: m.Ran++; break;
                    }
                    if (points.Any(p => Flat(p - m.Position).magnitude < 1f))
                        m.OnPoint++;
                    if (m.Who.Temper == PartyStroll.Temper.Lively)
                        foreach (var o in party)
                            if (o != m && Flat(o.Position - m.Position).magnitude < o.Who.Radius + 0.17f - 0.02f)
                            {
                                m.OnToto++;
                                break;
                            }
                    m.Gaps.Add(Flat(m.Position - her).magnitude);
                    if (Flat(m.Position - her).magnitude > 8f)
                    {
                        // Where she was (10 m cells) when he was far from her: a gap he can't take shows as one cell.
                        string cell = $"({Mathf.Round(her.x / 10f) * 10f:F0},{Mathf.Round(her.z / 10f) * 10f:F0})";
                        m.FarAt.TryGetValue(cell, out int far);
                        m.FarAt[cell] = far + 1;
                    }
                    if (Physics.Linecast(her + Vector3.up * 1.2f, m.Position + Vector3.up * 1.2f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                        m.Unseen++;
                    if (Flat(m.Position - her).magnitude < PartyStroll.k_HerBody + m.Who.Radius - 0.05f)
                        m.OverHer++;
                    var feet = m.Position + Vector3.up * (m.Who.Radius + 0.3f);
                    var head = m.Position + Vector3.up * Mathf.Max(m.Who.Radius + 0.31f, m.Who.Temper == PartyStroll.Temper.Lively ? 0.5f : 1.5f);
                    foreach (var c in Physics.OverlapCapsule(feet, head, m.Who.Radius - 0.04f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                    {
                        if (c.bounds.size.x > 60f || c.GetComponentInParent<Animator>() != null)
                            continue;
                        m.Inside++;
                        m.InsideOf.TryGetValue(c.name, out int n);
                        m.InsideOf[c.name] = n + 1;
                        break;
                    }
                }
            }
            Object.DestroyImmediate(cameraObject);

            report.AppendLine(improved ? "follow, new way:" : "follow, old way (Toto's mesh for all, no clear-line spots, no bringing up):");
            foreach (var m in party)
            {
                var gaps = m.Gaps.OrderBy(g => g).ToList();
                float Pct(int n) => 100f * n / Mathf.Max(1, m.Samples);
                float P(float q) => gaps[Mathf.Clamp((int)(gaps.Count * q), 0, gaps.Count - 1)];
                var inside = string.Join(", ", m.InsideOf.OrderByDescending(p => p.Value).Take(4).Select(p => $"{p.Key} {p.Value}"));
                report.AppendLine($"  {m.Who.Name,-10} gap m p50 {P(0.5f):F1} p95 {P(0.95f):F1} max {gaps[^1]:F1}; over 5.25 m {Pct(m.Gaps.Count(g => g > 5.25f)):F1}%; over 8 m {Pct(m.Gaps.Count(g => g > 8f)):F1}%; ahead {Pct(m.Ahead):F0}% behind {Pct(m.Behind):F0}%; pause {Pct(m.Paused):F0}% walk {Pct(m.Walked):F0}% jog {Pct(m.Jogged):F0}% run {Pct(m.Ran):F0}%; rounds of her a minute {m.Turned / 360f / (k_Seconds / 60f):F1}; within 1 m of a point {Pct(m.OnPoint):F1}%;{(m.Who.Temper == PartyStroll.Temper.Lively ? $" someone on Toto {Pct(m.OnToto):F1}%;" : "")} out of her sight {Pct(m.Unseen):F1}%; on her {Pct(m.OverHer):F1}%; inside something {Pct(m.Inside):F1}%{(inside.Length > 0 ? " (" + inside + ")" : "")}; brought up {m.Teleports}{(m.FarAt.Count > 0 ? "; she was at " + string.Join(" ", m.FarAt.OrderByDescending(p => p.Value).Take(4).Select(p => $"{p.Key} {p.Value}")) : "")}");
            }
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }
    }
}
