// N-34, second round: every moving clip of the Lion and the Kalidah measured by fixed-time samples, on a flat floor and on the road's real bricks (each road chunk given the collider it gets in play). Sequence sheets. Not play mode.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity");
UnityEngine.Physics.SyncTransforms();
var dir = "D:/GameDev/YellowBrickRoad/docs/reviews/n34-20261104"; System.IO.Directory.CreateDirectory(dir);
var sb = new System.Text.StringBuilder();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch4Director>();
var ser = new UnityEditor.SerializedObject(director);
var lion = (UnityEngine.Transform)ser.FindProperty("m_Lion").objectReferenceValue;
var kal = (UnityEngine.Transform)ser.FindProperty("m_Kalidahs").GetArrayElementAtIndex(0).objectReferenceValue;
foreach (var smr in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) smr.forceMatrixRecalculationPerRender = true;
const int mask = ~(1 << 2);
float Ray(float x, float z) { return UnityEngine.Physics.Raycast(new UnityEngine.Vector3(x, 40f, z), UnityEngine.Vector3.down, out var hit, 90f, mask) ? hit.point.y : -99f; }
// The road along the first stretch, with the height of the ground under it before the bricks get colliders.
YBR.Gameplay.RoadPath road = null; float best = 99f; float along0 = 0f;
foreach (var r in UnityEngine.Object.FindObjectsByType<YBR.Gameplay.RoadPath>(UnityEngine.FindObjectsSortMode.None)) { float a = r.Locate(new UnityEngine.Vector3(0.5f, 0f, -50f), out float off); if (off < best) { best = off; road = r; along0 = a; } }
int pathN = 900; var path = new UnityEngine.Vector3[pathN]; var groundY = new float[pathN];
for (int i = 0; i < pathN; i++) { var p = road.PointAt(along0 + i * 0.03f); path[i] = p; groundY[i] = Ray(p.x, p.z); }
var added = new System.Collections.Generic.List<UnityEngine.Component>();
foreach (var f in road.GetComponentsInChildren<UnityEngine.MeshFilter>()) { if (f.gameObject == road.gameObject || f.sharedMesh == null) continue; var c = f.gameObject.AddComponent<UnityEngine.MeshCollider>(); c.sharedMesh = f.sharedMesh; added.Add(c); }
UnityEngine.Physics.SyncTransforms();
{
    var diffs = new System.Collections.Generic.List<float>();
    for (int i = 0; i < pathN; i += 10) diffs.Add(Ray(path[i].x, path[i].z) - groundY[i]);
    diffs.Sort();
    sb.Append("Bricks minus ground under the middle of the road, " + (pathN * 0.03f).ToString("F0") + " m from z -50, " + diffs.Count + " points: lowest " + (diffs[0] * 100f).ToString("F1") + ", median " + (diffs[diffs.Count / 2] * 100f).ToString("F1") + ", highest " + (diffs[diffs.Count - 1] * 100f).ToString("F1") + " cm; chunks given colliders " + added.Count + "\n");
}
{ float worst = 0f; for (int i = 40; i < pathN; i += 10) { float rise = groundY[i] - groundY[i - 40]; float slope = UnityEngine.Mathf.Abs(rise) / 1.2f; if (slope > worst) worst = slope; } sb.Append("Steepest over 1.2 m along that stretch: " + (worst * 100f).ToString("F1") + "% (" + (worst * 120f).ToString("F1") + " cm between hind and fore paws)" + "\n"); }
var flat = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube); flat.hideFlags = UnityEngine.HideFlags.HideAndDontSave; flat.transform.localScale = new UnityEngine.Vector3(400f, 1f, 800f); flat.transform.position = new UnityEngine.Vector3(0f, 30f, 0f); flat.SetActive(false);
float[] Measure(UnityEngine.Transform who, YBR.Gameplay.BeastFootPlant plant, YBR.Gameplay.BeastFootPlant.Leg[] legs, string state, float[] lands, float onGround, float clipSpeed, float speed, bool onFlat)
{
    int hash = UnityEngine.Animator.StringToHash(state);
    var a = who.GetComponentInChildren<UnityEngine.Animator>();
    float rate = speed / clipSpeed; float dt = 1f / 120f;
    flat.SetActive(onFlat); UnityEngine.Physics.SyncTransforms();
    int step = 0; float s0 = 0f;
    UnityEngine.Vector3 At(float dist, out float y) { float k = dist / 0.03f; int i = UnityEngine.Mathf.Clamp((int)k, 0, pathN - 2); var p = UnityEngine.Vector3.Lerp(path[i], path[i + 1], k - i); y = onFlat ? 30.5f : UnityEngine.Mathf.Lerp(groundY[i], groundY[i + 1], k - i); return p; }
    var p0 = At(0f, out float y0); who.position = new UnityEngine.Vector3(p0.x, y0, p0.z); who.rotation = UnityEngine.Quaternion.identity;
    a.Rebind(); a.speed = 1f; a.Play(hash, 0, 0f); a.Update(0.0001f); a.speed = rate;
    typeof(YBR.Gameplay.BeastFootPlant).GetField("m_Holds", flags).SetValue(plant, null);
    typeof(YBR.Gameplay.BeastFootPlant).GetField("m_BodyDown", flags).SetValue(plant, 0f); typeof(YBR.Gameplay.BeastFootPlant).GetField("m_BodyUp", flags).SetValue(plant, 0f); typeof(YBR.Gameplay.BeastFootPlant).GetField("m_BodyPitch", flags).SetValue(plant, 0f);
    var aboves = new System.Collections.Generic.List<float>(); var last = new UnityEngine.Vector3[4]; var slip = new float[4]; var was = new bool[4]; float worstSlip = 0f, worstUp = 0f, worstDown = 0f, worstUpLate = 0f; float bodyDown = 0f;
    float total = UnityEngine.Mathf.Min(6f, 24f / UnityEngine.Mathf.Max(speed, 0.1f));
    for (float t = 0f; t < total; t += dt, step++)
    {
        s0 += speed * dt;
        var here = At(s0, out float y); var ahead = At(s0 + 0.3f, out _); var look = ahead - here; look.y = 0f;
        who.position = new UnityEngine.Vector3(here.x, y, here.z); if (look.sqrMagnitude > 0.0001f) who.rotation = UnityEngine.Quaternion.LookRotation(look);
        a.Update(dt);
        float phase = UnityEngine.Mathf.Repeat(a.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f);
        plant.Step(dt);
        if (t < 0.6f) continue;
        for (int i = 0; i < 4; i++)
        {
            var p = legs[i].Tip.position; float since = UnityEngine.Mathf.Repeat(phase - lands[i], 1f); bool down = since < onGround;
            float top = float.MinValue; foreach (var off in new[] { new UnityEngine.Vector2(0f, 0f), new UnityEngine.Vector2(0.08f, 0f), new UnityEngine.Vector2(-0.08f, 0f), new UnityEngine.Vector2(0f, 0.08f), new UnityEngine.Vector2(0f, -0.08f) }) if (UnityEngine.Physics.Raycast(new UnityEngine.Vector3(p.x + off.x, y + 1.2f, p.z + off.y), UnityEngine.Vector3.down, out var hit, 2.6f, mask) && hit.point.y > top) top = hit.point.y; if (top == float.MinValue) top = y; float above = p.y - (top + legs[i].StandingHeight);
            if (down)
            {
                if (was[i]) { slip[i] += new UnityEngine.Vector2(p.x - last[i].x, p.z - last[i].z).magnitude; if (slip[i] > worstSlip) worstSlip = slip[i]; } else slip[i] = 0f;
                aboves.Add(UnityEngine.Mathf.Abs(above)); if (above > worstUp) worstUp = above; if (above < worstDown) worstDown = above;
                if (since > onGround * 0.05f && above > worstUpLate) worstUpLate = above;
            }
            was[i] = down; last[i] = p;
        }
        bodyDown = UnityEngine.Mathf.Max(bodyDown, (float)typeof(YBR.Gameplay.BeastFootPlant).GetField("m_BodyDown", flags).GetValue(plant));
    }
    aboves.Sort(); int over = 0; foreach (var v in aboves) if (v > 0.015f) over++; return new[] { worstSlip * 100f, worstUp * 100f, worstUpLate * 100f, worstDown * 100f, bodyDown * 100f, aboves[(int)(aboves.Count * 0.95f)] * 100f, aboves[aboves.Count / 2] * 100f, 100f * over / aboves.Count };
}
void Beast(UnityEngine.Transform who, string title, (string state, float speed)[] tests)
{
    who.gameObject.SetActive(true);
    var plant = who.GetComponent<YBR.Gameplay.BeastFootPlant>(); var gait = who.GetComponent<YBR.Gameplay.BeastGait>();
    var legs = (YBR.Gameplay.BeastFootPlant.Leg[])typeof(YBR.Gameplay.BeastFootPlant).GetField("m_Legs", flags).GetValue(plant);
    var timings = (YBR.Gameplay.BeastFootPlant.Timing[])typeof(YBR.Gameplay.BeastFootPlant).GetField("m_Timings", flags).GetValue(plant);
    var a = who.GetComponentInChildren<UnityEngine.Animator>();
    string[] labels = { "LH", "RH", "LF", "RF" };
    sb.Append(title + "\n");
    foreach (var timing in timings)
    {
        // The clip alone, in the figure's frame.
        int hash = UnityEngine.Animator.StringToHash(timing.State); int n = 240; var z = new float[4, n]; var y = new float[4, n];
        a.Rebind(); a.speed = 1f; typeof(YBR.Gameplay.BeastFootPlant).GetField("m_Holds", flags).SetValue(plant, null);
        for (int s = 0; s < n; s++) { a.Play(hash, 0, s / (float)n); a.Update(0.0001f); for (int i = 0; i < 4; i++) { var l = who.InverseTransformPoint(legs[i].Tip.position); z[i, s] = l.z; y[i, s] = l.y; } }
        var strides = new float[4]; var land = new float[4]; var downShare = new float[4]; var lift = new float[4];
        for (int i = 0; i < 4; i++) { float a0 = 9f, a1 = -9f, b0 = 9f, b1 = -9f; int front = 0; for (int s = 0; s < n; s++) { if (z[i, s] < a0) a0 = z[i, s]; if (z[i, s] > a1) { a1 = z[i, s]; front = s; } if (y[i, s] < b0) b0 = y[i, s]; if (y[i, s] > b1) b1 = y[i, s]; } strides[i] = a1 - a0; land[i] = front / (float)n; lift[i] = b1 - b0; int low = 0; for (int s = 0; s < n; s++) if (y[i, s] < b0 + 0.015f) low++; downShare[i] = low / (float)n; }
        sb.Append(" " + timing.State + ": on ground " + (timing.OnGround * 100f).ToString("F0") + "%\n  ");
        for (int i = 0; i < 4; i++) sb.Append(labels[i] + " lands " + land[i].ToString("F2") + " travels " + strides[i].ToString("F2") + " m lifts " + (lift[i] * 100f).ToString("F0") + " cm down " + (downShare[i] * 100f).ToString("F0") + "%;  ");
        sb.Append("\n  left/right difference hind " + (100f * UnityEngine.Mathf.Abs(strides[0] - strides[1]) / UnityEngine.Mathf.Max(0.01f, strides[0])).ToString("F1") + "% fore " + (100f * UnityEngine.Mathf.Abs(strides[2] - strides[3]) / UnityEngine.Mathf.Max(0.01f, strides[2])).ToString("F1") + "%; fore/hind " + ((strides[2] + strides[3]) / UnityEngine.Mathf.Max(0.01f, strides[0] + strides[1])).ToString("F2") + "\n");
    }
    float walkAt = (float)typeof(YBR.Gameplay.BeastGait).GetField("m_WalkSpeed", flags).GetValue(gait), runAt = (float)typeof(YBR.Gameplay.BeastGait).GetField("m_RunSpeed", flags).GetValue(gait), stalkAt = (float)typeof(YBR.Gameplay.BeastGait).GetField("m_StalkSpeed", flags).GetValue(gait);
    sb.Append(" clip speeds at 1x: walk " + walkAt.ToString("F2") + ", run " + runAt.ToString("F2") + ", stalk " + stalkAt.ToString("F2") + " m/s\n");
    foreach (var test in tests)
    {
        YBR.Gameplay.BeastFootPlant.Timing timing = null; foreach (var t in timings) if (t.State == test.state) timing = t;
        float clip = test.state == "Walk" ? walkAt : test.state == "Run" ? runAt : stalkAt;
        var f = Measure(who, plant, legs, test.state, timing.Lands, timing.OnGround, clip, test.speed, true);
        var b = Measure(who, plant, legs, test.state, timing.Lands, timing.OnGround, clip, test.speed, false);
        sb.Append("  " + test.state + " at " + test.speed.ToString("F2") + " m/s, rate " + (test.speed / clip).ToString("F2") + ": slide flat " + f[0].ToString("F1") + " bricks " + b[0].ToString("F1") + " cm; paw above surface flat " + f[1].ToString("F1") + " (after landing " + f[2].ToString("F1") + ") bricks " + b[1].ToString("F1") + " (after landing " + b[2].ToString("F1") + "); below flat " + f[3].ToString("F1") + " bricks " + b[3].ToString("F1") + "; body sank flat " + f[4].ToString("F0") + " bricks " + b[4].ToString("F0") + " cm; on bricks off the surface median " + b[6].ToString("F1") + ", 95th " + b[5].ToString("F1") + " cm, over 1.5 cm for " + b[7].ToString("F0") + "% of frames down; flat 95th " + f[5].ToString("F1") + "\n");
    }
    flat.SetActive(false); UnityEngine.Physics.SyncTransforms();
}
Beast(lion, "LION", new[] { ("Walk", 1.56f), ("Walk", 1.75f), ("Walk", 2.4f), ("Run", 3f), ("Run", 5.5f), ("Run", 6.5f) });
Beast(kal, "KALIDAH", new[] { ("Stalk", 0.65f), ("Stalk", 1.2f), ("Stalk", 1.5f), ("Walk", 1.7f), ("Run", 5f), ("Run", 7.5f) });
UnityEngine.Object.DestroyImmediate(flat);
foreach (var c in added) UnityEngine.Object.DestroyImmediate(c);
UnityEngine.Physics.SyncTransforms();
// Sheets: only the beast and a plain floor.
foreach (var who in new[] { lion, kal }) { var fp = who.GetComponent<YBR.Gameplay.BeastFootPlant>(); var t = who.GetComponentInChildren<UnityEngine.Animator>().transform; t.localPosition = (UnityEngine.Vector3)typeof(YBR.Gameplay.BeastFootPlant).GetField("m_ModelRest", flags).GetValue(fp); t.localRotation = (UnityEngine.Quaternion)typeof(YBR.Gameplay.BeastFootPlant).GetField("m_ModelTurn", flags).GetValue(fp); }
var go = new UnityEngine.GameObject("TmpCam") { hideFlags = UnityEngine.HideFlags.HideAndDontSave }; var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 25f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 200f;
cam.cullingMask = 1 << 31; cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.62f, 0.68f, 0.74f);
var rt = new UnityEngine.RenderTexture(360, 360, 24); var tex = new UnityEngine.Texture2D(360, 360, UnityEngine.TextureFormat.RGB24, false);
var at = new UnityEngine.Vector3(1f, Ray(1f, -24f), -24f);
var floor = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Plane); floor.hideFlags = UnityEngine.HideFlags.HideAndDontSave; floor.layer = 31; floor.transform.position = at; floor.transform.localScale = UnityEngine.Vector3.one * 2f; UnityEngine.Object.DestroyImmediate(floor.GetComponent<UnityEngine.Collider>());
void Sheet(UnityEngine.Transform who, string file, (string state, int frames)[] rows, float distance)
{
    foreach (var other in new[] { lion, kal }) other.gameObject.SetActive(other == who);
    foreach (var t in who.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.layer = 31;
    var a = who.GetComponentInChildren<UnityEngine.Animator>(); var plant = who.GetComponent<YBR.Gameplay.BeastFootPlant>();
    int cols = 6; var sheet = new UnityEngine.Texture2D(360 * cols, 360 * rows.Length, UnityEngine.TextureFormat.RGB24, false);
    for (int r = 0; r < rows.Length; r++)
    {
        int hash = UnityEngine.Animator.StringToHash(rows[r].state);
        for (int k = 0; k < cols; k++)
        {
            who.position = at; who.rotation = UnityEngine.Quaternion.identity; a.Rebind(); a.speed = 1f;
            a.Play(hash, 0, k / (float)cols); a.Update(0.0001f);
            cam.transform.position = at + new UnityEngine.Vector3(distance, 1.1f, 0.2f); cam.transform.LookAt(at + UnityEngine.Vector3.up * 0.8f);
            cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 360, 360), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
            sheet.SetPixels(360 * k, 360 * (rows.Length - 1 - r), 360, 360, tex.GetPixels());
        }
    }
    sheet.Apply(); System.IO.File.WriteAllBytes(dir + "/" + file + ".png", UnityEngine.ImageConversion.EncodeToPNG(sheet)); UnityEngine.Object.DestroyImmediate(sheet);
}
Sheet(lion, "round2_lion", new[] { ("Walk", 6), ("Run", 6) }, 8f);
Sheet(kal, "round2_kalidah", new[] { ("Walk", 6), ("Run", 6), ("Stalk", 6), ("Idle", 6) }, 10.5f);
// The Lion's shoulder close to, through a walking cycle.
{
    foreach (var other in new[] { lion, kal }) other.gameObject.SetActive(other == lion);
    var a = lion.GetComponentInChildren<UnityEngine.Animator>(); var sheet = new UnityEngine.Texture2D(360 * 4, 360, UnityEngine.TextureFormat.RGB24, false); int hash = UnityEngine.Animator.StringToHash("Walk");
    for (int k = 0; k < 4; k++) { lion.position = at; lion.rotation = UnityEngine.Quaternion.identity; a.Rebind(); a.speed = 1f; a.Play(hash, 0, 0.1f + k * 0.25f); a.Update(0.0001f); cam.fieldOfView = 25f; cam.transform.position = at + new UnityEngine.Vector3(3.2f, 0.9f, 0.9f); cam.transform.LookAt(at + new UnityEngine.Vector3(0.2f, 0.72f, 0.35f)); cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 360, 360), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null; sheet.SetPixels(360 * k, 0, 360, 360, tex.GetPixels()); }
    sheet.Apply(); System.IO.File.WriteAllBytes(dir + "/round2_lion_shoulder.png", UnityEngine.ImageConversion.EncodeToPNG(sheet)); UnityEngine.Object.DestroyImmediate(sheet);
}
UnityEngine.Object.DestroyImmediate(floor); UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
System.IO.File.WriteAllText("D:/GameDev/_eval/ch4_n34b.txt", sb.ToString());
return "written";
