// ART-241, 242, 243: references for Chapter 4's narration pages, posed in edit mode. The night is made here for the shot only (no night exists in the chapter); nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity");
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var refRoot = "D:/GameDev/YellowBrickRoad/SourceArt/concept/ref/";
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch4Director>(); var ser = new UnityEditor.SerializedObject(d);
UnityEngine.Transform T(string f) { var v = ser.FindProperty(f).objectReferenceValue; return v is UnityEngine.Component c ? c.transform : v as UnityEngine.Transform; }
var dor = T("m_Player"); var toto = T("m_Toto"); var sc = T("m_Scarecrow"); var tin = T("m_TinMan"); var lion = T("m_Lion");
for (int i = 0; i < ser.FindProperty("m_Kalidahs").arraySize; i++) ((UnityEngine.Transform)ser.FindProperty("m_Kalidahs").GetArrayElementAtIndex(i).objectReferenceValue).gameObject.SetActive(false);
foreach (var s in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) s.forceMatrixRecalculationPerRender = true;
foreach (var n in UnityEngine.Object.FindObjectsByType<UnityEngine.AI.NavMeshAgent>(UnityEngine.FindObjectsSortMode.None)) n.enabled = false;
var cam = UnityEngine.Camera.main; if (cam == null) cam = UnityEngine.Object.FindFirstObjectByType<UnityEngine.Camera>();
var brain = cam.GetComponent<Unity.Cinemachine.CinemachineBrain>(); if (brain != null) brain.enabled = false;
var rt = new UnityEngine.RenderTexture(1536, 1024, 24, UnityEngine.RenderTextureFormat.ARGB32); var tex = new UnityEngine.Texture2D(1536, 1024, UnityEngine.TextureFormat.RGB24, false);
cam.targetTexture = rt; cam.aspect = 1.5f;
var report = new System.Text.StringBuilder();
float Ground(float x, float z) => UnityEngine.Physics.Raycast(new UnityEngine.Vector3(x, 40f, z), UnityEngine.Vector3.down, out var hit, 90f, ~(1 << 2)) ? hit.point.y : 0f;
UnityEngine.Vector3 G(float x, float z) => new UnityEngine.Vector3(x, Ground(x, z), z);
void Place(UnityEngine.Transform who, UnityEngine.Vector3 at, UnityEngine.Vector3 lookAt) { var f = lookAt - at; f.y = 0f; who.SetPositionAndRotation(at, UnityEngine.Quaternion.LookRotation(f)); who.gameObject.SetActive(true); }
void Pose(UnityEngine.Transform who, float speed, float time, string state = null) { var a = who.GetComponentInChildren<UnityEngine.Animator>(true); if (a == null) return; a.enabled = true; a.Rebind(); foreach (var p in a.parameters) if (p.name == "Speed") a.SetFloat("Speed", speed); if (state != null) a.Play(UnityEngine.Animator.StringToHash(state), 0, 0.2f); a.Update(0f); a.Update(time); }
float Px(UnityEngine.Vector3 w) => (1f - cam.WorldToViewportPoint(w).y) * 1024f;
UnityEngine.Vector3 Head(UnityEngine.Transform who) { var a = who.GetComponentInChildren<UnityEngine.Animator>(true); var h = a != null && a.isHuman ? a.GetBoneTransform(UnityEngine.HumanBodyBones.Head) : null; if (h != null) return h.position; var b = new UnityEngine.Bounds(who.position, UnityEngine.Vector3.zero); foreach (var r in who.GetComponentsInChildren<UnityEngine.Renderer>()) b.Encapsulate(r.bounds); return new UnityEngine.Vector3(b.center.x, b.max.y - 0.25f, b.center.z); }
void Shoot(string art, string name)
{
    System.IO.Directory.CreateDirectory(refRoot + art); UnityEngine.Physics.SyncTransforms();
    cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 1536, 1024), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
    System.IO.File.WriteAllBytes(refRoot + art + "/" + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex));
}
// The camera at from, turned toward look, tilted so the lowest foot lands at the page's line.
void Frame(string art, string name, UnityEngine.Vector3 from, UnityEngine.Vector3 look, float fov, params UnityEngine.Transform[] people)
{
    cam.fieldOfView = fov; cam.transform.position = from;
    float lo = -6f, hi = 10f;
    for (int i = 0; i < 26; i++) { float m = (lo + hi) * 0.5f; cam.transform.LookAt(look + UnityEngine.Vector3.up * m); float worst = -9999f; foreach (var p in people) worst = UnityEngine.Mathf.Max(worst, Px(p.position)); if (worst > 655f) hi = m; else lo = m; }
    report.Append(name + ": "); foreach (var p in people) report.Append(p.name + " face y " + Px(Head(p)).ToString("F0") + " foot y " + Px(p.position).ToString("F0") + " x " + (cam.WorldToViewportPoint(p.position).x * 1536f).ToString("F0") + "; "); report.Append("\n");
    Shoot(art, name);
}
// ---- ART-241: deep on the road, the chapter's own dark, no Lion.
lion.gameObject.SetActive(false);
YBR.Gameplay.RoadPath road = null; float best = 99f; float along = 0f; var want = new UnityEngine.Vector3(1f, 0f, -26f); foreach (var r in UnityEngine.Object.FindObjectsByType<YBR.Gameplay.RoadPath>(UnityEngine.FindObjectsSortMode.None)) { float l = r.Locate(want, out float o); if (o < best) { best = o; road = r; along = l; } }
UnityEngine.Vector3 RoadAt(float l, float side) { var p = road.PointAt(l); var q = road.PointAt(l + 0.5f); var f = (q - p).normalized; var right = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, f).normalized; var v = p + right * side; v.y = Ground(v.x, v.z); return v; }
var ahead = road.PointAt(along + 30f);
Place(dor, RoadAt(along, 0f), ahead); Place(toto, RoadAt(along - 0.1f, 0.55f), ahead); Place(sc, RoadAt(along - 1.5f, -1.05f), ahead); Place(tin, RoadAt(along - 1.9f, 1.05f), ahead);
Pose(dor, 1.3f, 0.3f); Pose(toto, 1.0f, 0.2f); Pose(sc, 1.3f, 0.75f); Pose(tin, 1.3f, 0.5f);
var fill = new UnityEngine.GameObject("ShotFill").AddComponent<UnityEngine.Light>(); fill.type = UnityEngine.LightType.Point; fill.color = new UnityEngine.Color(1f, 0.93f, 0.8f); fill.range = 12f; fill.intensity = 5f; fill.shadows = UnityEngine.LightShadows.None; fill.transform.position = RoadAt(along + 2.5f, 0f) + UnityEngine.Vector3.up * 2.2f;
var mid241 = RoadAt(along - 0.6f, 0f) + UnityEngine.Vector3.up * 1f;
Frame("ART-241", "ART-241_ref_composition", RoadAt(along + 5f, 0.4f) + UnityEngine.Vector3.up * 1.3f, mid241, 46f, dor, toto, sc, tin);
Frame("ART-241", "ART-241_ref_wide", RoadAt(along + 8f, -0.8f) + UnityEngine.Vector3.up * 1.6f, mid241, 56f, dor, toto, sc, tin);
// Close views of each, on this road.
void Close(UnityEngine.Transform who, float dist, float h) { var f = who.forward; var head = Head(who); cam.fieldOfView = 34f; cam.transform.position = who.position + f * dist + UnityEngine.Vector3.up * h + who.right * 0.5f; cam.transform.LookAt((head + who.position) * 0.5f); Shoot("ART-241", "close_" + who.name); }
Pose(dor, 0f, 0.1f); Pose(toto, 0f, 0.1f); Pose(sc, 0f, 0.1f); Pose(tin, 0f, 0.1f);
var four = new[] { dor, toto, sc, tin }; void Alone(UnityEngine.Transform who) { foreach (var w in four) w.gameObject.SetActive(w == who); }
Alone(dor); Close(dor, 3.2f, 1.0f); Alone(toto); Close(toto, 2.3f, 0.5f); Alone(sc); Close(sc, 4.2f, 1.2f); Alone(tin); Close(tin, 3.8f, 1.2f); foreach (var w in four) w.gameObject.SetActive(true);
Place(sc, RoadAt(along + 40f, 3f), ahead); Place(tin, RoadAt(along + 40f, -3f), ahead); Place(dor, RoadAt(along + 44f, 3f), ahead); Place(toto, RoadAt(along + 44f, -3f), ahead);
Place(lion, RoadAt(along, 0f), ahead); { var a = lion.GetComponentInChildren<UnityEngine.Animator>(true); a.Rebind(); a.Play("Idle", 0, 0f); a.Update(0.01f); } Close(lion, 5.5f, 1.3f);
// ---- The night: moon for sun, the sky and the fill brought down. Trees and ground keep their own materials.
UnityEngine.Object.DestroyImmediate(fill.gameObject);
var sun = UnityEngine.GameObject.Find("Sun").GetComponent<UnityEngine.Light>(); sun.color = new UnityEngine.Color(0.55f, 0.66f, 0.95f); sun.intensity = 1.5f; sun.transform.rotation = UnityEngine.Quaternion.Euler(38f, 80f, 0f);     // the moon behind the camera's shoulder: at the sun's bearing they were all in their own shadow
// The small plants in front of them hide her and Toto, in the picture only.
foreach (var m in UnityEngine.Object.FindObjectsByType<UnityEngine.MeshRenderer>(UnityEngine.FindObjectsSortMode.None)) { var b = m.bounds; if (b.size.y < 2.5f && b.center.x > 0f && b.center.x < 9f && b.center.z > 36.5f && b.center.z < 43.5f) m.enabled = false; }
var sky = new UnityEngine.Material(UnityEngine.RenderSettings.skybox); sky.SetFloat("_Exposure", 0.1f); sky.SetColor("_Tint", new UnityEngine.Color(0.42f, 0.5f, 0.8f)); UnityEngine.RenderSettings.skybox = sky;
UnityEngine.RenderSettings.ambientSkyColor = new UnityEngine.Color(0.09f, 0.13f, 0.24f); UnityEngine.RenderSettings.ambientEquatorColor = new UnityEngine.Color(0.05f, 0.08f, 0.13f); UnityEngine.RenderSettings.ambientGroundColor = new UnityEngine.Color(0.03f, 0.04f, 0.07f);
UnityEngine.RenderSettings.fogColor = new UnityEngine.Color(0.06f, 0.09f, 0.17f); UnityEngine.RenderSettings.fogDensity = 0.012f;
var moonFill = new UnityEngine.GameObject("ShotMoonFill").AddComponent<UnityEngine.Light>(); moonFill.type = UnityEngine.LightType.Point; moonFill.color = new UnityEngine.Color(0.6f, 0.7f, 1f); moonFill.range = 9f; moonFill.intensity = 4f; moonFill.shadows = UnityEngine.LightShadows.None; moonFill.transform.position = new UnityEngine.Vector3(4.2f, 2.6f, 38.6f);
// ---- ART-242: under the great tree by the river. No lying Lion and no sitting Dorothy exist: he stands, she is a body laid down against his chest.
Place(lion, G(6.9f, 40.3f), G(1f, 41f)); { var a = lion.GetComponentInChildren<UnityEngine.Animator>(true); a.Rebind(); a.Play("Idle", 0, 0f); a.Update(0.01f); }
Place(dor, G(6.2f, 41.5f), G(1f, 41f)); Pose(dor, 0f, 0.1f);     // laid down she was a blue heap in the grass: standing at his shoulder, so her look is in the picture and the words give the pose
Place(toto, G(5.3f, 41.1f), G(1f, 41f)); Pose(toto, 0f, 0.1f, "Sit");
Place(sc, G(7.2f, 38.2f), G(1f, 41f)); Place(tin, G(5.5f, 37.9f), G(1f, 41f)); Pose(sc, 0f, 0.1f); Pose(tin, 0f, 0.1f);
Frame("ART-242", "ART-242_ref_composition", new UnityEngine.Vector3(0.9f, Ground(0.9f, 40.6f) + 1.7f, 40.6f), new UnityEngine.Vector3(6f, 0.6f, 39.9f), 50f, lion, sc, tin, toto, dor);
Frame("ART-242", "ART-242_ref_wide", new UnityEngine.Vector3(-3f, Ground(-3f, 42.5f) + 2.2f, 42.5f), new UnityEngine.Vector3(6f, 1.5f, 39.6f), 56f, lion, sc, tin, toto, dor);
// ---- ART-243: from where Dorothy lies, the three on watch under the tree.
dor.gameObject.SetActive(false); toto.gameObject.SetActive(false);
Place(sc, G(5.9f, 37.3f), G(4.2f, 41.2f)); Place(lion, G(7.1f, 38.9f), G(4.2f, 41.2f)); Place(tin, G(8.3f, 40.6f), G(4.2f, 41.2f));
Frame("ART-243", "ART-243_ref_composition", new UnityEngine.Vector3(2.6f, Ground(2.6f, 42.4f) + 0.85f, 42.4f), new UnityEngine.Vector3(7.2f, 1.6f, 38.8f), 50f, sc, lion, tin);
System.IO.File.WriteAllText("D:/GameDev/_eval/ch4_241_report.txt", report.ToString());
cam.targetTexture = null; UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEngine.Object.DestroyImmediate(moonFill.gameObject); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(sky);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return "shots";
