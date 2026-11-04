// Toto measured by the Lion's standard (N-34), read only: the real controller driven as CompanionAnimator drives it, by fixed-time samples. Soles from the baked skin. Nothing saved, not play mode.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity");
UnityEngine.Physics.SyncTransforms();
var dir = "D:/GameDev/YellowBrickRoad/docs/reviews/toto-20261104"; System.IO.Directory.CreateDirectory(dir);
var sb = new System.Text.StringBuilder();
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch4Director>();
var toto = ((UnityEngine.Component)new UnityEditor.SerializedObject(director).FindProperty("m_Toto").objectReferenceValue).transform;
toto.gameObject.SetActive(true);
var a = toto.GetComponentInChildren<UnityEngine.Animator>();
var agent = toto.GetComponent<UnityEngine.AI.NavMeshAgent>();
var comp = new UnityEditor.SerializedObject(toto.GetComponent<YBR.Gameplay.CompanionAnimator>());
float animRun = comp.FindProperty("m_RunSpeed").floatValue, animMax = comp.FindProperty("m_MaxPlaybackRate").floatValue;
sb.Append("Controller " + UnityEditor.AssetDatabase.GetAssetPath(a.runtimeAnimatorController) + "; model scale " + a.transform.lossyScale.x.ToString("F3") + "; CompanionAnimator run " + animRun + " max rate " + animMax + "; agent base offset " + agent.baseOffset.ToString("F3") + "\n");
var smrs = toto.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true);
foreach (var s in smrs) s.forceMatrixRecalculationPerRender = true;
string[] labels = { "LH", "RH", "LF", "RF" };
string[] bonesWanted = { "hindpaw.L", "hindpaw.R", "frontpaw.L", "frontpaw.R" };
var paw = new UnityEngine.Transform[4];
foreach (var t in toto.GetComponentsInChildren<UnityEngine.Transform>(true)) for (int i = 0; i < 4; i++) if (t.name == bonesWanted[i]) paw[i] = t;
for (int i = 0; i < 4; i++) if (paw[i] == null) { var names = new System.Text.StringBuilder(); foreach (var t in toto.GetComponentsInChildren<UnityEngine.Transform>(true)) names.Append(t.name + " "); return "no bone " + bonesWanted[i] + ": " + names; }
// Which skin vertices belong to which paw: dominant weight on the paw bone, or on hindfoot for the hind legs' heel.
var soleVerts = new System.Collections.Generic.List<int>[smrs.Length, 4]; var baked = new UnityEngine.Mesh[smrs.Length];
int totalPawVerts = 0;
for (int m = 0; m < smrs.Length; m++)
{
    baked[m] = new UnityEngine.Mesh { hideFlags = UnityEngine.HideFlags.HideAndDontSave };
    var mesh = smrs[m].sharedMesh; var bw = mesh.boneWeights; var bones = smrs[m].bones;
    for (int i = 0; i < 4; i++) soleVerts[m, i] = new System.Collections.Generic.List<int>();
    for (int v = 0; v < bw.Length; v++) { var b = bones[bw[v].boneIndex0]; for (int i = 0; i < 4; i++) if (b == paw[i]) { soleVerts[m, i].Add(v); totalPawVerts++; } }
    sb.Append("Skin " + smrs[m].name + ": " + mesh.vertexCount + " vertices, paw vertices " + soleVerts[m, 0].Count + " " + soleVerts[m, 1].Count + " " + soleVerts[m, 2].Count + " " + soleVerts[m, 3].Count + "\n");
}
var verts = new System.Collections.Generic.List<UnityEngine.Vector3>();
void Soles(float[] outY)
{
    for (int i = 0; i < 4; i++) outY[i] = float.MaxValue;
    for (int m = 0; m < smrs.Length; m++)
    {
        bool any = false; for (int i = 0; i < 4; i++) if (soleVerts[m, i].Count > 0) any = true; if (!any) continue;
        smrs[m].BakeMesh(baked[m], true); baked[m].GetVertices(verts); var l2w = smrs[m].transform.localToWorldMatrix;
        for (int i = 0; i < 4; i++) foreach (var v in soleVerts[m, i]) { float y = l2w.MultiplyPoint3x4(verts[v]).y; if (y < outY[i]) outY[i] = y; }
    }
}
int hash = UnityEngine.Animator.StringToHash("Locomotion");
int sp = UnityEngine.Animator.StringToHash("Speed"), asp = UnityEngine.Animator.StringToHash("AnimSpeed");
toto.position = new UnityEngine.Vector3(0f, 50f, 0f); toto.rotation = UnityEngine.Quaternion.identity;
void Drive(float v) { a.SetFloat(sp, v); a.SetFloat(asp, UnityEngine.Mathf.Clamp(v / animRun, 1f, animMax)); }
{
    a.Rebind(); Drive(0f); a.Play(hash, 0, 0f); a.Update(0.0001f); var y = new float[4]; Soles(y);
    sb.Append("Standing (Idle): sole above the root's ground LH " + ((y[0] - 50f) * 100f).ToString("F1") + " RH " + ((y[1] - 50f) * 100f).ToString("F1") + " LF " + ((y[2] - 50f) * 100f).ToString("F1") + " RF " + ((y[3] - 50f) * 100f).ToString("F1") + " cm\n");
}
const int N = 120;
void Test(float v, string note)
{
    a.Rebind(); Drive(v); a.Play(hash, 0, 0f); a.Update(0.0001f);
    float n0 = a.GetCurrentAnimatorStateInfo(0).normalizedTime; a.Update(0.5f); float n1 = a.GetCurrentAnimatorStateInfo(0).normalizedTime;
    float T = 0.5f / UnityEngine.Mathf.Max(0.0001f, n1 - n0);
    var z = new float[4, N]; var y = new float[4, N]; var one = new float[4];
    for (int s = 0; s < N; s++)
    {
        a.Play(hash, 0, s / (float)N); a.Update(0.0001f); Soles(one);
        for (int i = 0; i < 4; i++) { z[i, s] = toto.InverseTransformPoint(paw[i].position).z; y[i, s] = one[i] - 50f; }
    }
    var land = new float[4]; var stride = new float[4]; var lift = new float[4]; var low = new float[4]; var share = new float[4]; var backSpeed = new float[4]; var slide = new float[4]; var off = new float[4]; var bodyRate = new float[4]; var sweepShare = new float[4]; var sweepSpeed = new float[4]; var sweepSlide = new float[4]; var sweepTop = new float[4]; var sweepLow = new float[4];
    for (int i = 0; i < 4; i++)
    {
        float z0 = 9f, z1 = -9f, y0 = 9f, y1 = -9f; int front = 0;
        for (int s = 0; s < N; s++) { if (z[i, s] < z0) z0 = z[i, s]; if (z[i, s] > z1) { z1 = z[i, s]; front = s; } if (y[i, s] < y0) y0 = y[i, s]; if (y[i, s] > y1) y1 = y[i, s]; }
        land[i] = front / (float)N; stride[i] = z1 - z0; lift[i] = y1 - y0; low[i] = y0;
        // Down: within 1.5 cm of the lowest, as for the Lion. Slide: how far the sole travels over the ground in one stance, the body carrying it forward at v.
        var down = new bool[N]; int count = 0, start = 0; for (int s = 0; s < N; s++) { down[s] = y[i, s] < y0 + 0.015f; if (down[s]) count++; else start = s; }
        share[i] = count / (float)N;
        float dt = T / N, walked = 0f, back = 0f; int backN = 0; float worst = 0f;
        for (int k = 0; k < N; k++)
        {
            int s = (start + k) % N, n = (s + 1) % N;
            if (down[s] && down[n]) { float dz = z[i, n] - z[i, s]; walked += UnityEngine.Mathf.Abs(v * dt + dz); back += -dz; backN++; if (walked > worst) worst = walked; }
            else walked = 0f;
        }
        slide[i] = worst; backSpeed[i] = backN > 0 ? back / (backN * dt) : 0f; bodyRate[i] = v > 0.01f ? backSpeed[i] / v : 0f;
        // The sole's height over the road while the paw is moving back, so ought to be on the ground (middle 90% of that part).
        float top = -9f; int run = 0; for (int k = 0; k < N; k++) { int s = (start + k) % N, n = (s + 1) % N; if (z[i, n] < z[i, s]) { run++; if (run > N / 40 && y[i, s] > top) top = y[i, s]; } else run = 0; }
        off[i] = top;
        { int fr = 0, re = 0; for (int s = 0; s < N; s++) { if (z[i, s] > z[i, fr]) fr = s; if (z[i, s] < z[i, re]) re = s; }
          int len = (re - fr + N) % N; float d = 0f, hi = -9f, lo = 9f; for (int k = 0; k < len; k++) { int s = (fr + k) % N, n = (s + 1) % N; d += UnityEngine.Mathf.Abs(v * (T / N) + z[i, n] - z[i, s]); if (y[i, s] > hi) hi = y[i, s]; if (y[i, s] < lo) lo = y[i, s]; }
          sweepShare[i] = len / (float)N; sweepSpeed[i] = len > 0 ? stride[i] / (len * T / N) : 0f; sweepSlide[i] = d; sweepTop[i] = hi; sweepLow[i] = lo; }
    }
    var order = new System.Collections.Generic.List<int> { 0, 1, 2, 3 }; order.Sort((p, q) => land[p].CompareTo(land[q]));
    sb.Append("\n" + v.ToString("F2") + " m/s (" + note + "), rate " + UnityEngine.Mathf.Clamp(v / animRun, 1f, animMax).ToString("F2") + ", cycle " + T.ToString("F3") + " s\n");
    for (int i = 0; i < 4; i++) sb.Append("  " + labels[i] + " lands " + land[i].ToString("F2") + " travels " + stride[i].ToString("F3") + " m lifts " + (lift[i] * 100f).ToString("F1") + " cm lowest sole " + (low[i] * 100f).ToString("+0.0;-0.0") + " cm down " + (share[i] * 100f).ToString("F0") + "%; moving back at " + backSpeed[i].ToString("F2") + " m/s (" + (bodyRate[i] * 100f).ToString("F0") + "% of the body); slides " + (slide[i] * 100f).ToString("F1") + " cm a stance; sole height while moving back, highest " + (off[i] * 100f).ToString("+0.0;-0.0") + " cm\n");
    for (int i = 0; i < 4; i++) sb.Append("  " + labels[i] + " rearward sweep " + (sweepShare[i] * 100f).ToString("F0") + "% of the cycle at " + sweepSpeed[i].ToString("F2") + " m/s (" + (v > 0.01f ? 100f * sweepSpeed[i] / v : 0f).ToString("F0") + "% of the body); slides " + (sweepSlide[i] * 100f).ToString("F1") + " cm over it; sole over it " + (sweepLow[i] * 100f).ToString("+0.0;-0.0") + " to " + (sweepTop[i] * 100f).ToString("+0.0;-0.0") + " cm\n");
    sb.Append("  order"); foreach (var i in order) sb.Append(" " + labels[i]); sb.Append(", gaps");
    for (int k = 0; k < 4; k++) sb.Append(" " + (UnityEngine.Mathf.Repeat(land[order[(k + 1) % 4]] - land[order[k]], 1f) * 100f).ToString("F0") + "%");
    sb.Append("; left/right hind " + (100f * UnityEngine.Mathf.Abs(stride[0] - stride[1]) / UnityEngine.Mathf.Max(0.001f, stride[0])).ToString("F1") + "% fore " + (100f * UnityEngine.Mathf.Abs(stride[2] - stride[3]) / UnityEngine.Mathf.Max(0.001f, stride[2])).ToString("F1") + "%; fore/hind " + ((stride[2] + stride[3]) / UnityEngine.Mathf.Max(0.001f, stride[0] + stride[1])).ToString("F2") + "\n");
}
sb.Append("\nEach speed below: Speed and AnimSpeed set as CompanionAnimator sets them, damping left out.\n");
Test(0.5f, "Walk alone");
Test(1f, "Walk and Run blended");
Test(1.5f, "his stroll's walk, Dorothy standing");
Test(1.8f, "Run alone");
Test(2.1f, "walk beside her at 1.75");
Test(2.4f, "jog");
Test(3.5f, "his run");
Test(4.5f, "his catch-up");
// Where the agent puts his root on the road: the NavMesh, the ground and the bricks (given the colliders they get in play).
const int mask = ~(1 << 2);
float Ray(float x, float z) { return UnityEngine.Physics.Raycast(new UnityEngine.Vector3(x, 40f, z), UnityEngine.Vector3.down, out var hit, 90f, mask) ? hit.point.y : -99f; }
toto.position = new UnityEngine.Vector3(0f, 50f, 0f);
YBR.Gameplay.RoadPath road = null; float best = 99f; float along0 = 0f;
foreach (var r in UnityEngine.Object.FindObjectsByType<YBR.Gameplay.RoadPath>(UnityEngine.FindObjectsSortMode.None)) { float l = r.Locate(new UnityEngine.Vector3(0.5f, 0f, -50f), out float o); if (o < best) { best = o; road = r; along0 = l; } }
int pathN = 90; var path = new UnityEngine.Vector3[pathN]; var groundY = new float[pathN];
for (int i = 0; i < pathN; i++) { path[i] = road.PointAt(along0 + i * 0.3f); groundY[i] = Ray(path[i].x, path[i].z); }
var added = new System.Collections.Generic.List<UnityEngine.Component>();
foreach (var f in road.GetComponentsInChildren<UnityEngine.MeshFilter>()) { if (f.gameObject == road.gameObject || f.sharedMesh == null) continue; var c = f.gameObject.AddComponent<UnityEngine.MeshCollider>(); c.sharedMesh = f.sharedMesh; added.Add(c); }
UnityEngine.Physics.SyncTransforms();
{
    var filter = new UnityEngine.AI.NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = -1 };
    var navOverBricks = new System.Collections.Generic.List<float>(); var navOverGround = new System.Collections.Generic.List<float>(); float steep = 0f;
    for (int i = 0; i < pathN; i++)
    {
        float brick = Ray(path[i].x, path[i].z);
        if (UnityEngine.AI.NavMesh.SamplePosition(new UnityEngine.Vector3(path[i].x, brick, path[i].z), out var hit, 1f, filter)) { navOverBricks.Add(hit.position.y - brick); navOverGround.Add(hit.position.y - groundY[i]); }
        if (i >= 1) steep = UnityEngine.Mathf.Max(steep, UnityEngine.Mathf.Abs(groundY[i] - groundY[i - 1]) / 0.3f);
    }
    navOverBricks.Sort(); navOverGround.Sort();
    if (navOverBricks.Count > 0)
        sb.Append("\nOn the road from z -50, 27 m, " + navOverBricks.Count + " of " + pathN + " points on his NavMesh: NavMesh minus bricks lowest " + (navOverBricks[0] * 100f).ToString("F1") + ", median " + (navOverBricks[navOverBricks.Count / 2] * 100f).ToString("F1") + ", highest " + (navOverBricks[navOverBricks.Count - 1] * 100f).ToString("F1") + " cm; NavMesh minus ground median " + (navOverGround[navOverGround.Count / 2] * 100f).ToString("F1") + " cm\n");
    else
    { var tri = UnityEngine.AI.NavMesh.CalculateTriangulation(); sb.Append("\nNo NavMesh answered in edit mode for his agent type on the road. Triangulation holds " + tri.vertices.Length + " vertices; agent type " + agent.agentTypeID + "; surfaces " + UnityEngine.Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>(UnityEngine.FindObjectsSortMode.None).Length + "\n"); }
    sb.Append("Steepest over 30 cm along that stretch " + (steep * 100f).ToString("F1") + "%\n");
}
foreach (var c in added) UnityEngine.Object.DestroyImmediate(c);
UnityEngine.Physics.SyncTransforms();
// Sequence sheet from the side: only him and a plain floor.
{
    var go = new UnityEngine.GameObject("TmpCam") { hideFlags = UnityEngine.HideFlags.HideAndDontSave }; var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 25f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 50f;
    cam.cullingMask = 1 << 31; cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.62f, 0.68f, 0.74f);
    var rt = new UnityEngine.RenderTexture(360, 360, 24); var tex = new UnityEngine.Texture2D(360, 360, UnityEngine.TextureFormat.RGB24, false);
    foreach (var t in toto.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.layer = 31;
    var at = new UnityEngine.Vector3(0f, 50f, 0f); toto.position = at; toto.rotation = UnityEngine.Quaternion.identity;
    var floor = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Plane); floor.hideFlags = UnityEngine.HideFlags.HideAndDontSave; floor.layer = 31; floor.transform.position = at; UnityEngine.Object.DestroyImmediate(floor.GetComponent<UnityEngine.Collider>());
    float[] rows = { 0.5f, 1.8f, 3.5f }; int cols = 6; var sheet = new UnityEngine.Texture2D(360 * cols, 360 * rows.Length, UnityEngine.TextureFormat.RGB24, false);
    for (int r = 0; r < rows.Length; r++)
        for (int k = 0; k < cols; k++)
        {
            a.Rebind(); Drive(rows[r]); a.Play(hash, 0, k / (float)cols); a.Update(0.0001f);
            cam.transform.position = at + new UnityEngine.Vector3(2.4f, 0.3f, 0.05f); cam.transform.LookAt(at + new UnityEngine.Vector3(0f, 0.24f, 0.05f));
            cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 360, 360), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
            sheet.SetPixels(360 * k, 360 * (rows.Length - 1 - r), 360, 360, tex.GetPixels());
        }
    sheet.Apply(); System.IO.File.WriteAllBytes(dir + "/toto_sequence.png", UnityEngine.ImageConversion.EncodeToPNG(sheet)); UnityEngine.Object.DestroyImmediate(sheet);
    UnityEngine.Object.DestroyImmediate(floor); UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
}
foreach (var m in baked) UnityEngine.Object.DestroyImmediate(m);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
System.IO.File.WriteAllText(dir + "/measure.txt", sb.ToString());
return "written, paw vertices " + totalPawVerts;
