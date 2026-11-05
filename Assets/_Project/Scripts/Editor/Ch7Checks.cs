using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using YBR.Gameplay;
using YBR.Narrative;

namespace YBR.EditorTools
{
    /// <summary>
    /// Chapter 7's wolves stepped at fixed times in edit mode (Ch7Wolves.Tick), nobody in Play: four kinds of player, how near anyone comes to anyone, and shots along the way.
    /// Moves nothing it keeps: the scene is opened again unsaved at the end. Writes docs/reviews/ch7-wolves-20261105/.
    /// </summary>
    public static class Ch7Checks
    {
        /// <summary>The graybox places from above and from where the player stands, to see that nothing stands in anything. Nobody in Play.</summary>
        [MenuItem("YBR/Check/Chapter 7 Places")]
        public static void Places()
        {
            if (EditorApplication.isPlaying)
                return;
            const string folder = "D:/GameDev/YellowBrickRoad/docs/reviews/ch7-whole-20261105/";
            Directory.CreateDirectory(folder);
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch7_WickedWitch.unity", OpenSceneMode.Single);
            ShaderUtil.allowAsyncCompilation = false;
            var go = new GameObject("ShotCam");
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 50f;
            cam.farClipPlane = 600f;
            cam.enabled = false;
            var rt = new RenderTexture(1280, 720, 24);
            var picture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            void Shot(string name, Vector3 eye, Vector3 look)
            {
                cam.transform.position = eye;
                cam.transform.LookAt(look);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                picture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                picture.Apply();
                RenderTexture.active = null;
                cam.targetTexture = null;
                File.WriteAllBytes(folder + name + ".png", picture.EncodeToPNG());
            }
            var door = Ch7Director.k_KitchenDoor;
            Shot("01_waste_from_the_start", Ch7Layout.WalkStart + new Vector3(4f, 2.4f, 0f), Ch7Layout.WalkStart + new Vector3(-30f, 1f, 0f));
            Shot("02_castle_from_the_east", new Vector3(-150f, 8f, 18f), new Vector3(-205f, 3f, 0f));
            Shot("03_castle_from_above", new Vector3(-205f, 44f, -14f), new Vector3(-205f, 0f, -1f));
            Shot("04_yard_from_the_gate", Ch7Director.k_CastleGate + new Vector3(0.5f, 2f, 0f), door + Vector3.up);
            Shot("05_kitchen_inside", door + new Vector3(4.5f, 1.8f, 2.6f), door + new Vector3(-3f, 0.8f, 7f));
            Shot("06_cage", Ch7Director.k_Cage + new Vector3(-4f, 2.2f, 7.5f), Ch7Director.k_Cage + Vector3.up);
            Shot("07_well", Ch7Director.k_Well + new Vector3(-3.5f, 1.8f, 1.5f), Ch7Director.k_Well + Vector3.up);
            Shot("08_rock_and_tree", new Vector3(-62f, 5f, 2f), new Vector3(-75f, 1.5f, 2f));
            Object.DestroyImmediate(go);
            rt.Release();
            ShaderUtil.allowAsyncCompilation = true;
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch7_WickedWitch.unity", OpenSceneMode.Single);
            Debug.Log("[YBR] Ch7 places shot");
        }

        [MenuItem("YBR/Check/Chapter 7 Wolves")]
        public static void Run()
        {
            if (EditorApplication.isPlaying)
                return;
            const string dir = "D:/GameDev/YellowBrickRoad/docs/reviews/ch7-wolves-20261105/";
            Directory.CreateDirectory(dir);
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch7_WickedWitch.unity", OpenSceneMode.Single);
            var fight = Object.FindFirstObjectByType<Ch7Wolves>(FindObjectsInactive.Include);
            var so = new SerializedObject(fight);
            var tin = (Transform)so.FindProperty("m_Tin").objectReferenceValue;
            var partyProp = so.FindProperty("m_Party");
            var party = new List<Transform>();
            for (int i = 0; i < partyProp.arraySize; i++) party.Add((Transform)partyProp.GetArrayElementAtIndex(i).objectReferenceValue);
            fight.gameObject.SetActive(true);
            party[0].position = Ch7Layout.Dorothy; party[1].position = Ch7Layout.Toto; party[2].position = Ch7Layout.Beside; party[3].position = Ch7Layout.Lion;
            tin.position = Ch7Layout.Front;
            foreach (var who in party) who.rotation = Quaternion.Euler(0f, Ch7Layout.West, 0f);
            tin.rotation = Quaternion.Euler(0f, Ch7Layout.West, 0f);
            Physics.SyncTransforms();
            fight.Prepare();
            var tinHome = tin.position; var tinTurn = tin.rotation;
            var report = new StringBuilder();
            var director = Object.FindFirstObjectByType<Ch7Director>(FindObjectsInactive.Include);
            var dso = new SerializedObject(director);
            var chop = (AnimationClip)dso.FindProperty("m_ChopClip").objectReferenceValue;
            float chopHit = dso.FindProperty("m_ChopHit").floatValue;
            report.AppendLine($"wolves {fight.All.Count}; chop clip {(chop != null ? chop.length.ToString("F2") + " s" : "NONE")}, axe down at {chopHit:F2} s in it");
            var tinAnimator = tin.GetComponentInChildren<Animator>();
            report.AppendLine($"tin animator {(tinAnimator != null ? "yes, avatar " + (tinAnimator.avatar != null) : "no")}");
            foreach (var who in party.Append(tin))
            {
                var rs = who.GetComponentsInChildren<Renderer>();
                report.AppendLine($"  {who.name}: at {who.position}, collider {who.GetComponent<Collider>()?.GetType().Name}, layer {who.gameObject.layer}");
            }
            var w0 = fight.All[0].Root;
            var wb = new Bounds(w0.position, Vector3.zero);
            foreach (var r in w0.GetComponentsInChildren<Renderer>()) wb.Encapsulate(r.bounds);
            report.AppendLine($"a wolf at rest: {wb.size.x:F2} x {wb.size.y:F2} x {wb.size.z:F2} m (world axes), lowest {wb.min.y:F3}");
            report.AppendLine($"wolf collider {w0.GetComponent<CapsuleCollider>() != null}, kinematic {w0.GetComponent<Rigidbody>()?.isKinematic}, layer {w0.gameObject.layer}; rocks with collider {GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t => t.name == "Rock" && t.GetComponentInChildren<Collider>() != null)}, tufts with collider {GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t => t.name == "Tuft" && t.GetComponent<Collider>() != null)}");

            // ---- Shots ----
            ShaderUtil.allowAsyncCompilation = false;
            foreach (var skin in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) skin.forceMatrixRecalculationPerRender = true;
            var camGo = new GameObject("ShotCam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox; cam.fieldOfView = 45f; cam.farClipPlane = 400f; cam.enabled = false;
            var ux = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            ux.renderPostProcessing = true;
            var rt = new RenderTexture(1280, 720, 24);
            var picture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            void Shot(string name, Vector3 eye, Vector3 look)
            {
                cam.transform.position = eye; cam.transform.LookAt(look);
                cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt; picture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); picture.Apply(); RenderTexture.active = null; cam.targetTexture = null;
                File.WriteAllBytes(dir + name + ".png", picture.EncodeToPNG());
            }
            // Everyone's standing pose: the first frame of each one's idle, or a T would show.
            void StandEveryone()
            {
                foreach (var who in party.Append(tin))
                {
                    var a = who.GetComponentInChildren<Animator>();
                    if (a == null || a.runtimeAnimatorController == null) continue;
                    var clips = a.runtimeAnimatorController.animationClips;
                    var idle = clips.FirstOrDefault(c => c.name.ToLower().Contains("idle")) ?? clips.FirstOrDefault();
                    if (idle != null) { var sp = a.transform.position; var sr = a.transform.rotation; idle.SampleAnimation(a.gameObject, 0.1f); a.transform.SetPositionAndRotation(sp, sr); }
                }
            }
            void TinPose(float clipTime)
            {
                if (chop == null || tinAnimator == null) return;
                var sp = tinAnimator.transform.position; var sr = tinAnimator.transform.rotation;
                chop.SampleAnimation(tinAnimator.gameObject, clipTime);
                tinAnimator.transform.SetPositionAndRotation(sp, sr);
            }

            // ---- One run ----
            float MinGapFigures = 9f; string MinGapWho = ""; float MinGapPack = 9f; int MostActive = 0; int PackTicks = 0; string PackWho = "";
            int hits = 0, perfect = 0, whiffs = 0, clangs = 0, breaches = 0, fails = 0, flanks = 0, swings = 0;
            var hitsAtWave = new int[4];
            fight.Struck += w => { hits++; if (w.Perfect) perfect++; hitsAtWave[fight.WaveIndex]++; };
            fight.Whiffed += () => whiffs++;
            fight.Clanged += w => clangs++;
            fight.Breached += w => breaches++;
            fight.FlankCalled += w => flanks++;
            fight.SwingBegan += () => swings++;
            bool failed = false;
            fight.WaveFailed += () => { fails++; failed = true; };

            void Measure()
            {
                var active = fight.All.Where(w => w.State != Ch7Wolves.State.Gone && w.State != Ch7Wolves.State.Waiting).ToList();
                MostActive = Mathf.Max(MostActive, active.Count);
                foreach (var w in active)
                {
                    foreach (var f in party.Append(tin))
                    {
                        float gap = fight.GapTo(w.Root.position, w.Root.rotation, f);
                        if (gap < MinGapFigures) { MinGapFigures = gap; MinGapWho = w.Root.name + " " + w.State + " to " + f.name; }
                    }
                    var (a, b) = Ch7Wolves.BodyAt(w.Root.position, w.Root.rotation);
                    foreach (var o in fight.All)
                    {
                        if (o == w || o.State == Ch7Wolves.State.Gone) continue;
                        if ((o.Root.position - w.Root.position).sqrMagnitude > 9f) continue;
                        if (w.Root.position.y > 0.05f || o.Root.position.y > 0.05f) continue;     // over another in the air is allowed
                        var (c, d) = Ch7Wolves.BodyAt(o.Root.position, o.Root.rotation);
                        float packGap = Ch7Wolves.SegmentsApart(a, b, c, d) - 2f * Ch7Wolves.k_WolfRadius;
                        if (packGap < 0f)
                            PackTicks++;
                        if (packGap < MinGapPack)
                        {
                            MinGapPack = packGap;
                            PackWho = w.Root.name + " " + w.State + " and " + o.Root.name + " " + o.State;
                        }
                    }
                }
            }
            const float dt = 1f / 30f;
            string Run(string name, System.Func<float, bool> wantsSwing, bool walks, float limit, System.Action<float> eachTick)
            {
                MinGapFigures = 9f; MinGapWho = ""; MinGapPack = 9f; MostActive = 0; PackTicks = 0; PackWho = "";
                hits = perfect = whiffs = clangs = breaches = fails = flanks = swings = 0;
                System.Array.Clear(hitsAtWave, 0, 4);
                tin.SetPositionAndRotation(tinHome, tinTurn);
                failed = false;
                fight.Begin();
                float t = 0f;
                var waveEnds = new List<string>();
                int lastWave = 0;
                while (t < limit && !fight.Finished)
                {
                    t += dt;
                    fight.Tick(dt);
                    if (failed)
                    {
                        failed = false;
                        tin.SetPositionAndRotation(tinHome, tinTurn);
                        fight.Begin();
                    }
                    if (fight.WaveIndex != lastWave) { waveEnds.Add($"wave {lastWave + 1} over at {t:F1} s"); lastWave = fight.WaveIndex; }
                    if (wantsSwing(t)) fight.Press();
                    if (walks && !fight.TinBusy)
                    {
                        // Stands in front of them; goes to meet the ones going wide, and back, as a player would.
                    var wide = fight.All.Where(w => w.Flank && (w.State is Ch7Wolves.State.Run or Ch7Wolves.State.Tell) && (w.Root.position - party[0].position).magnitude < 26f)
                        .OrderBy(w => (w.Root.position - party[0].position).sqrMagnitude).FirstOrDefault();
                    var spot = wide != null ? party[0].position + (wide.Root.position - party[0].position).normalized * 3.4f : tinHome;
                    var to = spot - tin.position;
                    to.y = 0f;
                    if (to.magnitude > 0.2f)
                    {
                        var next = tin.position + to.normalized * (4.2f * dt);
                        if (fight.TinHasRoom(next))
                            tin.position = next;
                        tin.rotation = Quaternion.LookRotation(to);
                    }
                }
                Measure();
                    eachTick?.Invoke(t);
                }
                return $"{name}: {(fight.Finished ? "won at " + t.ToString("F1") + " s" : "not won by " + limit + " s, " + fight.Remaining + " left, wave " + (fight.WaveIndex + 1))}; hits {hits} (in the air {perfect}), swings {swings}, whiffs {whiffs}, rang off the tin {clangs}, got through {breaches}, waves failed {fails}, went wide {flanks}; most running at once {MostActive}; nearest wolf to anyone {MinGapFigures:F3} m ({MinGapWho}); nearest wolf to wolf on the ground {MinGapPack:F3} m ({PackWho}; overlapping in {PackTicks} pair-frames at 30 a second); wolves left {fight.All.Count(w => w.State != Ch7Wolves.State.Gone)}; {string.Join(", ", waveEnds)}{(fight.Finished ? "" : "; still moving: " + string.Join(" | ", fight.All.Where(w => w.State != Ch7Wolves.State.Gone && w.State != Ch7Wolves.State.Waiting).Select(w => $"{w.Root.name} {w.State} {w.T:F1}s at {w.Root.position.x:F1},{w.Root.position.z:F1} goal {(w.Goal != null ? w.Goal.name : "-")} flank {w.Flank} past {w.PastBend} slip {w.Slip} ret {w.Return}")) + $"; tin at {tin.position.x:F1},{tin.position.z:F1} {fight.SwingStage}")}";
            }
            bool WolfNear(float reach, params Ch7Wolves.State[] states) => fight.All.Any(w => states.Contains(w.State) && (w.Root.position - tin.position).magnitude <= reach);

            // A good player, with the shots along the way.
            int shot = 0; var taken = new HashSet<string>();
            void First(string key, System.Func<bool> when, System.Action take) { if (!taken.Contains(key) && when()) { taken.Add(key); take(); shot++; } }
            var chopT = 0f;
            var good = Run("good player (swings as one crouches or leaps, walks over)", t => WolfNear(2.5f, Ch7Wolves.State.Tell, Ch7Wolves.State.Leap), true, 240f, t =>
            {
                var from = tin.position + new Vector3(4.2f, 2.3f, 1.3f);
                var look = tin.position + new Vector3(-3f, 0.9f, 0f);
                First("01_start", () => t > 0.05f, () => { StandEveryone(); Shot("01_start_behind_tin", from, look); Shot("02_party_side", new Vector3(0.5f, 1.6f, 9f), new Vector3(-0.6f, 0.8f, -0.5f)); Shot("03_party_top", new Vector3(-1f, 12f, -0.1f), new Vector3(-1f, 0f, 0f)); Shot("04_pack_on_horizon", tin.position + new Vector3(1.5f, 1.7f, 0f), tin.position + new Vector3(-30f, 0.5f, 0f)); });
                Ch7Wolves.Wolf Is(Ch7Wolves.State s, float minT = 0f) => fight.All.FirstOrDefault(w => w.State == s && w.T >= minT && (w.Root.position - tin.position).magnitude < 4f);
                First("05_run", () => fight.All.Any(w => w.State == Ch7Wolves.State.Run && (w.Root.position - tin.position).magnitude < 7f), () => { StandEveryone(); var w = fight.All.First(x => x.State == Ch7Wolves.State.Run && (x.Root.position - tin.position).magnitude < 7f); Shot("05_wolf_running", w.Root.position + w.Root.right * 3.6f + Vector3.up * 1f, w.Root.position + Vector3.up * 0.7f); });
                First("06_tell", () => Is(Ch7Wolves.State.Tell, 0.2f) != null, () => { StandEveryone(); var w = Is(Ch7Wolves.State.Tell, 0.2f); Shot("06_wolf_crouches_tell", from, w.Root.position + Vector3.up * 0.6f); Shot("06b_tell_side", w.Root.position + w.Root.right * 3.2f + Vector3.up * 0.8f, w.Root.position + Vector3.up * 0.6f); });
                First("07_blow", () => fight.SwingStage == Ch7Wolves.Swing.Recover && fight.All.Any(w => w.State == Ch7Wolves.State.Flung && w.T < 0.2f), () => { StandEveryone(); TinPose(chopHit); var w = fight.All.First(x => x.State == Ch7Wolves.State.Flung); Shot("07_axe_lands_wolf_flung", tin.position + tin.right * 3.4f + Vector3.up * 1.4f - tin.forward * 0.8f, (tin.position + w.Root.position) * 0.5f + Vector3.up * 0.8f); });
                First("08_flung", () => fight.All.Any(w => w.State == Ch7Wolves.State.Flung && w.T > 0.3f), () => { StandEveryone(); var w = fight.All.First(x => x.State == Ch7Wolves.State.Flung && x.T > 0.3f); Shot("08_wolf_tumbling", w.Root.position + w.Root.right * 4f + Vector3.up * 1.5f, w.Root.position + Vector3.up * 0.8f); });
                First("09_flee", () => fight.All.Any(w => w.State == Ch7Wolves.State.Flee && !w.Return && w.T > 0.8f), () => { StandEveryone(); var w = fight.All.First(x => x.State == Ch7Wolves.State.Flee && x.T > 0.8f); Shot("09_wolf_runs_off", w.Root.position - w.Root.forward * 5f + Vector3.up * 1.6f, w.Root.position + Vector3.up * 0.6f); });
                First("10_crowd", () => fight.WaveIndex == 2 && fight.All.Count(w => w.State is Ch7Wolves.State.Run or Ch7Wolves.State.Tell && (w.Root.position - tin.position).magnitude < 16f) >= 2, () => { StandEveryone(); Shot("10_last_wave", from, look); });
            });
            report.AppendLine(good);
            report.AppendLine(Run("late, as it leaps (walks over)", t => fight.All.Any(w => (w.State == Ch7Wolves.State.Tell && w.T > w.TellSeconds - 0.28f || w.State == Ch7Wolves.State.Leap) && (w.Root.position - tin.position).magnitude <= 2.6f), true, 240f, null));
            report.AppendLine(Run("button masher (presses every frame, stands still)", t => true, false, 240f, null));
            report.AppendLine(Run("holds his ground (good timing, never walks)", t => WolfNear(2.5f, Ch7Wolves.State.Tell, Ch7Wolves.State.Leap), false, 240f, null));
            report.AppendLine(Run("nobody at the keys", t => false, false, 90f, null));

            // The first wolf's own timeline, in full.
            var line = new StringBuilder();
            tin.SetPositionAndRotation(tinHome, tinTurn);
            fight.Begin();
            var one = fight.All.FirstOrDefault(w => w.State == Ch7Wolves.State.Run);
            var state = (Ch7Wolves.State)(-1);
            float clock = 0f;
            fight.Tick(dt);
            one = fight.All.First(w => w.State == Ch7Wolves.State.Run);
            while (clock < 40f && one.State != Ch7Wolves.State.Flee)
            {
                clock += dt; fight.Tick(dt);
                if (one.State != state) { line.Append($"{clock:F2} s {one.State} at {(one.Root.position - tin.position).magnitude:F2} m from him; "); state = one.State; }
            }
            report.AppendLine("first wolf, no keys: " + line);

            // ---- The crows: nobody at the keys, a shake every so often ----
            var crows = Object.FindFirstObjectByType<Ch7Crows>(FindObjectsInactive.Include);
            if (crows != null)
            {
                crows.gameObject.SetActive(true);
                crows.Prepare();
                string CrowRun(float every)
                {
                    crows.Begin();
                    float crowClock = 0f, nextShake = every;
                    int shakes = 0;
                    while (crowClock < 120f && !crows.Won && !crows.Failed)
                    {
                        crowClock += dt;
                        crows.Tick(dt);
                        if (every > 0f && crowClock >= nextShake)
                        {
                            nextShake += every;
                            if (crows.Press())
                                shakes++;
                        }
                    }
                    return $"{(crows.Won ? "won" : crows.Failed ? "covered" : "neither")} at {crowClock:F1} s after {shakes} shakes, {crows.Perched} on him, {crows.GoneCount}/{crows.Total} gone";
                }
                report.AppendLine("crows, nobody at the keys: " + CrowRun(0f));
                report.AppendLine("crows, a shake a second: " + CrowRun(1f));
                report.AppendLine("crows, a shake every 3 s: " + CrowRun(3f));
                crows.Stop();
            }

            // ---- The Winkies: a roar too soon, then one with them close ----
            var winkies = Object.FindFirstObjectByType<Ch7Winkies>(FindObjectsInactive.Include);
            if (winkies != null)
            {
                winkies.gameObject.SetActive(true);
                winkies.Prepare();
                var roars = new List<string>();
                float roarClock = 0f;
                winkies.Roar += close => roars.Add($"{roarClock:F1} s {(close ? "they run" : "too soon")} (nearest {winkies.Nearest:F1} m)");
                winkies.Begin();
                while (roarClock < 90f && !winkies.AllGone)
                {
                    roarClock += dt;
                    // Holds for 2 s from the start and lets go; again from 10 s.
                    bool held = roarClock < 2f || (roarClock > 10f && roarClock < 12f);
                    winkies.Tick(dt, held);
                }
                report.AppendLine($"winkies: {string.Join(", ", roars)}; all gone at {roarClock:F1} s");
            }

            var boss = Object.FindFirstObjectByType<WitchBoss>(FindObjectsInactive.Include);
            if (boss != null)
            {
                boss.gameObject.SetActive(true);
                var her = party[0];
                var bossHome = Ch7Director.k_KitchenDoor + new Vector3(0f, 0f, -3.4f);
                string WitchRun(string name, bool dodges, float seconds)
                {
                    int bar = 0, eye = 0, brolly = 0, began = 0;
                    System.Action<WitchBoss.Move> caught = move => { if (move == WitchBoss.Move.Bar) bar++; else if (move == WitchBoss.Move.Eye) eye++; else brolly++; };
                    System.Action<WitchBoss.Move> start = move => began++;
                    boss.Caught += caught;
                    boss.Began += start;
                    her.position = Ch7Director.k_KitchenDoor + new Vector3(0f, 0f, -1f);
                    boss.transform.SetPositionAndRotation(bossHome, Quaternion.identity);
                    Physics.SyncTransforms();
                    boss.Begin(her);
                    float nearest = 99f;
                    for (float time = 0f; time < seconds; time += dt)
                    {
                        boss.Tick(dt);
                        var flat = her.position - boss.transform.position;
                        flat.y = 0f;
                        nearest = Mathf.Min(nearest, flat.magnitude);
                        if (dodges)
                        {
                            // At each warning: away from her, and behind the middle pillar from the eye.
                            Vector3 aim = boss.Current == WitchBoss.Move.Eye
                                ? new Vector3(-207.5f, 0f, -1.5f) + (new Vector3(-207.5f, 0f, -1.5f) - boss.transform.position).normalized * 1.1f
                                : her.position + flat.normalized * 2f;
                            aim.x = Mathf.Clamp(aim.x, -218f, -192f);
                            aim.z = Mathf.Clamp(aim.z, -6f, 4f);
                            her.position = Vector3.MoveTowards(her.position, aim, 4.2f * dt);
                            Physics.SyncTransforms();
                        }
                    }
                    boss.Stop();
                    boss.Caught -= caught;
                    boss.Began -= start;
                    return $"witch, {name}: in {seconds:F0} s {began} moves, caught by the bar {bar}, the eye {eye}, the umbrella {brolly}; nearest she came {nearest:F2} m";
                }
                report.AppendLine(WitchRun("stands still", false, 60f));
                report.AppendLine(WitchRun("runs at the warnings", true, 60f));
            }

            ShaderUtil.allowAsyncCompilation = true;
            Object.DestroyImmediate(camGo); rt.Release();
            File.WriteAllText(dir + "sim.txt", report.ToString(), new UTF8Encoding(false));
            // Nothing an eval moved stays.
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch7_WickedWitch.unity", OpenSceneMode.Single);
            Debug.Log("[YBR] Ch7 wolves checked, docs/reviews/ch7-wolves-20261105/sim.txt: " + report);
        }
    }
}
