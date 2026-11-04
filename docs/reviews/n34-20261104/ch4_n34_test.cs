// N-34 acceptance: the Lion's walk measured by fixed-time samples, clip alone and with BeastFootPlant carried along a straight line; Kalidah's clip for the record; a sequence sheet. Not play mode.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity");
UnityEngine.Physics.SyncTransforms();
var dir = "D:/GameDev/YellowBrickRoad/docs/reviews/n34-20261104"; System.IO.Directory.CreateDirectory(dir);
var sb = new System.Text.StringBuilder();
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch4Director>();
var ser = new UnityEditor.SerializedObject(director);
var lion = (UnityEngine.Transform)ser.FindProperty("m_Lion").objectReferenceValue;
var kal = (UnityEngine.Transform)ser.FindProperty("m_Kalidahs").GetArrayElementAtIndex(0).objectReferenceValue;
foreach (var smr in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) smr.forceMatrixRecalculationPerRender = true;
float G(float x, float z) { return UnityEngine.Physics.Raycast(new UnityEngine.Vector3(x, 40f, z), UnityEngine.Vector3.down, out var hit, 90f, ~(1 << 2)) ? hit.point.y : 0f; }
UnityEngine.Transform Bone(UnityEngine.Transform r, string n) { foreach (var t in r.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name.EndsWith(n)) return t; return null; }
var names = new[] { "1_Left_Limb_4", "0_Left_Limb_3", "1_Right_Limb_4", "0_Right_Limb_3" };
var labels = new[] { "LH", "LF", "RH", "RF" }; var plantLabels = new[] { "LH", "RH", "LF", "RF" };
void Clip(UnityEngine.Transform who, string title, int hash, float length, float cycles)
{
    who.gameObject.SetActive(true);
    var a = who.GetComponentInChildren<UnityEngine.Animator>(); a.Rebind(); a.speed = 1f;
    var tips = new UnityEngine.Transform[4]; for (int i = 0; i < 4; i++) tips[i] = Bone(who, names[i]);
    if (tips[0] == null) tips[0] = Bone(who, "1_Left_Limb_3");
    if (tips[2] == null) tips[2] = Bone(who, "1_Right_Limb_3");
    int n = 240; var y = new float[4, n]; var z = new float[4, n];
    for (int s = 0; s < n; s++) { a.Play(hash, 0, s / (float)n / cycles); a.Update(0.0001f); for (int i = 0; i < 4; i++) { var l = who.InverseTransformPoint(tips[i].position); y[i, s] = l.y; z[i, s] = l.z; } }
    sb.Append(title + "\n");
    var lands = new float[4]; float[] strides = new float[4];
    for (int i = 0; i < 4; i++)
    {
        float zmin = 9f, zmax = -9f, ymin = 9f, ymax = -9f; int front = 0;
        for (int s = 0; s < n; s++) { if (z[i, s] < zmin) zmin = z[i, s]; if (z[i, s] > zmax) { zmax = z[i, s]; front = s; } if (y[i, s] < ymin) ymin = y[i, s]; if (y[i, s] > ymax) ymax = y[i, s]; }
        lands[i] = front / (float)n; strides[i] = zmax - zmin;
        int low = 0; for (int s = 0; s < n; s++) if (y[i, s] < ymin + 0.015f) low++;
        sb.Append(" " + labels[i] + " lands " + lands[i].ToString("F3") + " stride " + strides[i].ToString("F2") + " m, lift " + ((ymax - ymin) * 100f).ToString("F0") + " cm, within 1.5 cm of lowest for " + (100f * low / n).ToString("F0") + "% of cycle\n");
    }
    var order = new[] { 0, 1, 2, 3 }; System.Array.Sort(order, (p, q) => lands[p].CompareTo(lands[q]));
    sb.Append(" order"); for (int k = 0; k < 4; k++) sb.Append(" " + labels[order[k]]);
    sb.Append(", gaps of the cycle");
    for (int k = 0; k < 4; k++) { float g = lands[order[(k + 1) % 4]] - lands[order[k]]; if (g <= 0f) g += 1f; sb.Append(" " + (g * 100f).ToString("F0") + "%"); }
    sb.Append("\n");
    sb.Append(" left/right stride difference: hind " + (100f * UnityEngine.Mathf.Abs(strides[0] - strides[2]) / strides[0]).ToString("F1") + "%, fore " + (100f * UnityEngine.Mathf.Abs(strides[1] - strides[3]) / strides[1]).ToString("F1") + "%; fore/hind " + ((strides[1] + strides[3]) / (strides[0] + strides[2])).ToString("F2") + "\n");
}
int walk = UnityEngine.Animator.StringToHash("Walk");
var la = lion.GetComponentInChildren<UnityEngine.Animator>();
var walkClip = System.Linq.Enumerable.First(la.runtimeAnimatorController.animationClips, c => c.name.Contains("Walk"));
sb.Append("Lion walk " + walkClip.length.ToString("F2") + " s, controller clips " + la.runtimeAnimatorController.animationClips.Length + "\n");
Clip(lion, "LION, the clip", walk, walkClip.length, 1f);
// With the foot plant, walking along x at a fixed speed on the ground.
var plant = lion.GetComponent<YBR.Gameplay.BeastFootPlant>();
var late = typeof(YBR.Gameplay.BeastFootPlant).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var legs = (YBR.Gameplay.BeastFootPlant.Leg[])typeof(YBR.Gameplay.BeastFootPlant).GetField("m_Legs", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(plant);
var flat = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube); flat.hideFlags = UnityEngine.HideFlags.HideAndDontSave; flat.transform.localScale = new UnityEngine.Vector3(60f, 1f, 400f); flat.transform.position = new UnityEngine.Vector3(0f, 30f, -30f); flat.SetActive(false);
foreach (var onFlat in new[] { true, false })
foreach (var speed in new[] { 1.5625f, 1.75f, 3f, 5.5f })
{
    flat.SetActive(onFlat); UnityEngine.Physics.SyncTransforms();
    sb.Append(onFlat ? " FLAT" : " GROUND");
    float rate = UnityEngine.Mathf.Clamp(speed / 1.5625f, 0.5f, 2.4f);
    float x = 0.5f, z0 = -52f, t = 0f; const float dt = 1f / 60f;
    lion.rotation = UnityEngine.Quaternion.identity;
    lion.position = new UnityEngine.Vector3(x, G(x, z0), z0);
    la.Rebind(); la.speed = 1f; la.Play(walk, 0, 0f); la.Update(0.0001f); la.speed = rate;
    typeof(YBR.Gameplay.BeastFootPlant).GetField("m_Holds", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(plant, null);
    var perH = new float[4]; var perS = new float[4]; var perA = new float[4]; var lastAt = new UnityEngine.Vector3[4]; var slip = new float[4]; var height = new float[4]; var was = new bool[4]; float worstSlip = 0f, worstHeight = 0f, worstBelow = 0f; float reachMiss = 0f;
    for (int s = 0; s < 360; s++)
    {
        t += dt; float zNow = z0 + speed * t; lion.position = new UnityEngine.Vector3(x, G(x, zNow), zNow);
        la.Update(dt);
        float phase = UnityEngine.Mathf.Repeat(la.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f);
        var before = new UnityEngine.Vector3[4]; for (int i = 0; i < 4; i++) before[i] = legs[i].Tip.position;
        plant.Step(dt);
        for (int i = 0; i < 4; i++)
        {
            var leg = legs[i]; var p = leg.Tip.position;
            float since = UnityEngine.Mathf.Repeat(phase - leg.Lands, 1f);
            bool stance = since < 0.65f;
            float above = p.y - (G(p.x, p.z) + leg.StandingHeight);
            if (stance && s > 60)
            {
                if (was[i]) { slip[i] += new UnityEngine.Vector2(p.x - lastAt[i].x, p.z - lastAt[i].z).magnitude; if (slip[i] > worstSlip) worstSlip = slip[i]; }
                else slip[i] = 0f;
                if (UnityEngine.Mathf.Abs(above) > worstHeight) worstHeight = UnityEngine.Mathf.Abs(above); if (UnityEngine.Mathf.Abs(above) > perH[i]) { perH[i] = UnityEngine.Mathf.Abs(above); perS[i] = since; perA[i] = UnityEngine.Vector3.Distance(legs[i].Upper.position, legs[i].Foot.position); }
            }
            if (s > 60 && above < worstBelow) worstBelow = above;
            was[i] = stance && s > 60; lastAt[i] = p;
        }
    }
    for (int i = 0; i < 4; i++) sb.Append("   " + plantLabels[i] + " worst height " + (perH[i] * 100f).ToString("F1") + " cm, " + perS[i].ToString("F2") + " after landing, hip to foot " + perA[i].ToString("F2") + " of " + (UnityEngine.Vector3.Distance(legs[i].Upper.position, legs[i].Lower.position) + UnityEngine.Vector3.Distance(legs[i].Lower.position, legs[i].Foot.position)).ToString("F2") + " m\n");
    sb.Append(" body down " + (((float)typeof(YBR.Gameplay.BeastFootPlant).GetField("m_BodyDown", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(plant)) * 100f).ToString("F0") + " cm"); sb.Append(" planted at " + speed.ToString("F2") + " m/s, rate " + rate.ToString("F2") + ": slide in one stance, worst " + (worstSlip * 100f).ToString("F1") + " cm; paw off the ground while on it, worst " + (worstHeight * 100f).ToString("F1") + " cm; deepest below " + (worstBelow * 100f).ToString("F1") + " cm\n");
}
UnityEngine.Object.DestroyImmediate(flat); UnityEngine.Physics.SyncTransforms();
// Road height against the ground the ray finds (no road colliders in edit mode).
foreach (var road in UnityEngine.Object.FindObjectsByType<YBR.Gameplay.RoadPath>(UnityEngine.FindObjectsSortMode.None)) { float top = float.MinValue, low = float.MaxValue; int cnt = 0; float cz = -30f; float along = road.Locate(new UnityEngine.Vector3(0.5f, 0f, cz), out float off); if (off > 2f) continue; var mid = road.PointAt(along); foreach (var f in road.GetComponentsInChildren<UnityEngine.MeshFilter>()) { var m = f.sharedMesh; if (m == null) continue; var l2w = f.transform.localToWorldMatrix; foreach (var v in m.vertices) { var w = l2w.MultiplyPoint3x4(v); if (UnityEngine.Mathf.Abs(w.z - mid.z) < 0.25f && UnityEngine.Mathf.Abs(w.x - mid.x) < 0.5f) { cnt++; if (w.y > top) top = w.y; if (w.y < low) low = w.y; } } } sb.Append(" road at z -30, x " + mid.x.ToString("F2") + ": verts " + cnt + ", top minus ground " + ((top - G(mid.x, mid.z)) * 100f).ToString("F1") + " cm, lowest minus ground " + ((low - G(mid.x, mid.z)) * 100f).ToString("F1") + " cm\n"); }
// Sequence sheet: side on, 8 phases, with the plant.
var go = new UnityEngine.GameObject("TmpCam") { hideFlags = UnityEngine.HideFlags.HideAndDontSave }; var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 25f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 200f;
foreach (var t in lion.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.layer = 31;
cam.cullingMask = 1 << 31; cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.62f, 0.68f, 0.74f);
var rt = new UnityEngine.RenderTexture(420, 420, 24); var tex = new UnityEngine.Texture2D(420, 420, UnityEngine.TextureFormat.RGB24, false); var sheet = new UnityEngine.Texture2D(420 * 4, 420 * 3, UnityEngine.TextureFormat.RGB24, false);
var lz = -24f; var at = new UnityEngine.Vector3(1f, G(1f, lz), lz);
var floor = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Plane); floor.hideFlags = UnityEngine.HideFlags.HideAndDontSave; floor.layer = 31; floor.transform.position = at; floor.transform.localScale = UnityEngine.Vector3.one * 2f; UnityEngine.Object.DestroyImmediate(floor.GetComponent<UnityEngine.Collider>());
int cell = 0;
void Shot(float phaseOrTime, int hash)
{
    lion.position = at; lion.rotation = UnityEngine.Quaternion.identity;
    la.speed = 1f; la.Play(hash, 0, phaseOrTime); la.Update(0.0001f); typeof(YBR.Gameplay.BeastFootPlant).GetField("m_Holds", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(plant, null);
    cam.transform.position = at + new UnityEngine.Vector3(7.5f, 1.1f, 0.2f); cam.transform.LookAt(at + UnityEngine.Vector3.up * 0.85f);
    cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 420, 420), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    int cx = cell % 4, cy = 2 - cell / 4; sheet.SetPixels(420 * cx, 420 * cy, 420, 420, tex.GetPixels()); cell++;
}
for (int k = 0; k < 8; k++) Shot(k / 8f, walk);
int idle = UnityEngine.Animator.StringToHash("Idle");
for (int k = 0; k < 2; k++) Shot(k / 2f, idle);
cam.transform.position = at + new UnityEngine.Vector3(2.4f, 0.5f, 2.6f);
foreach (var ph in new[] { 0f, 0.5f }) { lion.position = at; la.Play(walk, 0, ph); la.Update(0.0001f); cam.transform.position = at + new UnityEngine.Vector3(2.6f, 0.35f, 3.2f); cam.transform.LookAt(at + UnityEngine.Vector3.up * 0.4f); cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 420, 420), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null; int cx = cell % 4, cy = 2 - cell / 4; sheet.SetPixels(420 * cx, 420 * cy, 420, 420, tex.GetPixels()); cell++; }
sheet.Apply(); System.IO.File.WriteAllBytes(dir + "/lion_sequence.png", UnityEngine.ImageConversion.EncodeToPNG(sheet));
UnityEngine.Object.DestroyImmediate(floor); UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(sheet);
// The Kalidah's Tripo clip: numbers only.
var ka = kal.GetComponentInChildren<UnityEngine.Animator>(); var kc = ka.runtimeAnimatorController.animationClips[0];
kal.gameObject.SetActive(true);
kal.position = at + UnityEngine.Vector3.forward * 8f;
Clip(kal, "KALIDAH, Tripo's clip, " + kc.length.ToString("F2") + " s (several steps in it: lands and gaps below read the furthest forward point only)", walk, kc.length, 1f);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
System.IO.File.WriteAllText("D:/GameDev/_eval/ch4_n34.txt", sb.ToString());
return "written";
