// N-97: how much the Lion's body shakes, measured by fixed-time samples at 60 steps a second, on the road's real bricks (each chunk given the collider it gets in play) against a flat floor. Not play mode, nothing saved.
// Body = what BeastFootPlant adds (its height offset, its pitch); shoulder = the fore leg's top bone against the root. "p2p" = highest minus lowest in each 1 s window: mean and worst.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity");
UnityEngine.Physics.SyncTransforms();
var sb = new System.Text.StringBuilder(); var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var ser = new UnityEditor.SerializedObject(UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch4Director>());
var lion = (UnityEngine.Transform)ser.FindProperty("m_Lion").objectReferenceValue; var kal = (UnityEngine.Transform)ser.FindProperty("m_Kalidahs").GetArrayElementAtIndex(0).objectReferenceValue;
const int mask = ~(1 << 2);
float Ray(float x, float z) => UnityEngine.Physics.Raycast(new UnityEngine.Vector3(x, 40f, z), UnityEngine.Vector3.down, out var hit, 90f, mask) ? hit.point.y : -99f;
YBR.Gameplay.RoadPath road = null; float best = 99f, along0 = 0f;
foreach (var r in UnityEngine.Object.FindObjectsByType<YBR.Gameplay.RoadPath>(UnityEngine.FindObjectsSortMode.None)) { float a = r.Locate(new UnityEngine.Vector3(0.5f, 0f, -50f), out float off); if (off < best) { best = off; road = r; along0 = a; } }
int pathN = 900; var mid = new UnityEngine.Vector3[pathN]; var side = new UnityEngine.Vector3[pathN];
for (int i = 0; i < pathN; i++) { var p = road.PointAt(along0 + i * 0.03f); var q = road.PointAt(along0 + (i + 1) * 0.03f); var f = q - p; f.y = 0f; mid[i] = p; side[i] = new UnityEngine.Vector3(f.z, 0f, -f.x).normalized; }
// Heights where a walker's root goes: the ground before the road has colliders, on a 0.1 m grid.
var groundCache = new System.Collections.Generic.Dictionary<long, float>();
long Key(float x, float z) => ((long)UnityEngine.Mathf.RoundToInt(x * 10f) << 32) ^ (uint)UnityEngine.Mathf.RoundToInt(z * 10f);
for (int i = 0; i < pathN; i += 2) for (float o = -2f; o <= 2.01f; o += 0.1f) { var at = mid[i] + side[i] * o; long k = Key(at.x, at.z); if (!groundCache.ContainsKey(k)) groundCache[k] = Ray(UnityEngine.Mathf.Round(at.x * 10f) / 10f, UnityEngine.Mathf.Round(at.z * 10f) / 10f); }
float Ground(float x, float z) => groundCache.TryGetValue(Key(x, z), out float h) ? h : Ray(x, z);
var added = new System.Collections.Generic.List<UnityEngine.Component>();
var flat = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube); flat.hideFlags = UnityEngine.HideFlags.HideAndDontSave; flat.transform.localScale = new UnityEngine.Vector3(400f, 1f, 800f); flat.transform.position = new UnityEngine.Vector3(0f, 30f, 0f); flat.SetActive(false);
foreach (var f in road.GetComponentsInChildren<UnityEngine.MeshFilter>()) { if (f.gameObject == road.gameObject || f.sharedMesh == null) continue; var c = f.gameObject.AddComponent<UnityEngine.MeshCollider>(); c.sharedMesh = f.sharedMesh; added.Add(c); }
UnityEngine.Physics.SyncTransforms();
var tPlant = typeof(YBR.Gameplay.BeastFootPlant);
void Reset(YBR.Gameplay.BeastFootPlant plant) { tPlant.GetField("m_Holds", flags).SetValue(plant, null); foreach (var n in new[] { "m_BodyDown", "m_BodyUp", "m_BodyPitch", "m_PeakShort" }) { var fi = tPlant.GetField(n, flags); if (fi != null) fi.SetValue(plant, 0f); } }
string Windows(System.Collections.Generic.List<float> v, float unit, string form) { const int w = 60; float sum = 0f, worst = 0f; int n = 0; for (int i = 0; i + w <= v.Count; i += w) { float lo = 1e9f, hi = -1e9f; for (int k = i; k < i + w; k++) { if (v[k] < lo) lo = v[k]; if (v[k] > hi) hi = v[k]; } sum += hi - lo; if (hi - lo > worst) worst = hi - lo; n++; } return (sum / UnityEngine.Mathf.Max(1, n) * unit).ToString(form) + " / " + (worst * unit).ToString(form); }
void Run(UnityEngine.Transform who, string title, string state, float clipSpeed, float speed, System.Func<float, float> offset, bool onFlat)
{
    who.gameObject.SetActive(true);
    var plant = who.GetComponent<YBR.Gameplay.BeastFootPlant>(); var legs = (YBR.Gameplay.BeastFootPlant.Leg[])tPlant.GetField("m_Legs", flags).GetValue(plant); var a = who.GetComponentInChildren<UnityEngine.Animator>();
    flat.SetActive(onFlat); UnityEngine.Physics.SyncTransforms(); Reset(plant);
    float dt = 1f / 60f; float s = 0f;
    (UnityEngine.Vector3 p, UnityEngine.Vector3 f) At(float dist) { float k = dist / 0.03f; int i = UnityEngine.Mathf.Clamp((int)k, 0, pathN - 2); var c = UnityEngine.Vector3.Lerp(mid[i], mid[i + 1], k - i); var fw = mid[i + 1] - mid[i]; fw.y = 0f; var p = c + side[i] * offset(dist); return (p, fw.normalized); }
    int hash = UnityEngine.Animator.StringToHash(state); a.Rebind(); a.speed = 1f; a.Play(hash, 0, 0f); a.Update(0.0001f); a.speed = speed > 0f && clipSpeed > 0f ? speed / clipSpeed : 1f;
    var body = new System.Collections.Generic.List<float>(); var pitch = new System.Collections.Generic.List<float>(); var shoulder = new System.Collections.Generic.List<float>(); float pawUp = -1f;
    float total = speed > 0f ? UnityEngine.Mathf.Min(10f, 22f / speed) : 8f; var hold = At(6f);
    for (float t = 0f; t < total; t += dt)
    {
        s += speed * dt; var here = speed > 0f ? At(s) : hold; var look = speed > 0f ? here.f : UnityEngine.Quaternion.Euler(0f, 35f, 0f) * here.f;
        float y = onFlat ? 30.5f : Ground(here.p.x, here.p.z); who.SetPositionAndRotation(new UnityEngine.Vector3(here.p.x, y, here.p.z), UnityEngine.Quaternion.LookRotation(look));
        UnityEngine.Physics.SyncTransforms();
        a.Update(dt); plant.Step(dt);
        if (t < 1f) continue;
        body.Add((float)tPlant.GetField("m_BodyUp", flags).GetValue(plant) - (float)tPlant.GetField("m_BodyDown", flags).GetValue(plant));
        pitch.Add((float)tPlant.GetField("m_BodyPitch", flags).GetValue(plant));
        shoulder.Add(legs[2].Upper.position.y - who.position.y);
        { YBR.Gameplay.BeastFootPlant.Timing timing = null; foreach (var each in (YBR.Gameplay.BeastFootPlant.Timing[])tPlant.GetField("m_Timings", flags).GetValue(plant)) if (each.State == state) timing = each; float phase = UnityEngine.Mathf.Repeat(a.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f); for (int i = 0; i < legs.Length; i++) { float since = timing != null ? UnityEngine.Mathf.Repeat(phase - timing.Lands[i], 1f) : 0f; if (timing != null && since >= timing.OnGround) continue; var tip = legs[i].Tip.position; float top = float.MinValue; foreach (var o in new[] { new UnityEngine.Vector2(0f, 0f), new UnityEngine.Vector2(0.08f, 0f), new UnityEngine.Vector2(-0.08f, 0f), new UnityEngine.Vector2(0f, 0.08f), new UnityEngine.Vector2(0f, -0.08f) }) if (UnityEngine.Physics.Raycast(new UnityEngine.Vector3(tip.x + o.x, who.position.y + 1.2f, tip.z + o.y), UnityEngine.Vector3.down, out var h, 2.6f, mask)) top = UnityEngine.Mathf.Max(top, h.point.y); if (top > float.MinValue) { float above = tip.y - legs[i].StandingHeight - top; if (above > pawUp) pawUp = above; } } }
    }
    sb.Append(title.PadRight(50) + " body " + Windows(body, 100f, "F1") + " cm   pitch " + Windows(pitch, 1f, "F1") + " deg   shoulder " + Windows(shoulder, 100f, "F1") + " cm   paw up " + (pawUp * 100f).ToString("F1") + " cm\n");
    flat.SetActive(false);
}
foreach (var (who, name) in new[] { (lion, "Lion"), (kal, "Kalidah") })
{
    float w = (float)typeof(YBR.Gameplay.BeastGait).GetField("m_WalkSpeed", flags).GetValue(who.GetComponent<YBR.Gameplay.BeastGait>());
    sb.Append(name + " (walk at 1x " + w.ToString("F2") + " m/s); p2p mean / worst\n");
    foreach (float v in new[] { w, 2.4f })
    {
        Run(who, " flat floor, walk " + v.ToString("F2"), "Walk", w, v, d => 0f, true);
        Run(who, " road middle, walk " + v.ToString("F2"), "Walk", w, v, d => 0f, false);
        Run(who, " along the kerb, walk " + v.ToString("F2"), "Walk", w, v, d => 1.55f, false);
        Run(who, " on and off the road, walk " + v.ToString("F2"), "Walk", w, v, d => 1.55f * UnityEngine.Mathf.Sin(d * 0.5f), false);
    }
    Run(who, " flat floor, standing", "Idle", 0f, 0f, d => 0f, true);
    Run(who, " standing across the kerb, fore paws on the road", "Idle", 0f, 0f, d => 1.2f, false);
    Run(who, " standing on the road", "Idle", 0f, 0f, d => 0f, false);
}
UnityEngine.Object.DestroyImmediate(flat); foreach (var c in added) UnityEngine.Object.DestroyImmediate(c); UnityEngine.Physics.SyncTransforms();
string label = System.IO.File.Exists("D:/GameDev/_wip/n55/foot_label.txt") ? System.IO.File.ReadAllText("D:/GameDev/_wip/n55/foot_label.txt").Trim() : "x";
System.IO.File.WriteAllText("D:/GameDev/YellowBrickRoad/docs/reviews/ch4-playtest-20261105/foot_" + label + ".txt", sb.ToString());
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return "written foot_" + label;
