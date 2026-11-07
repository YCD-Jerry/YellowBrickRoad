// N-234 beam review: the source on her pupil, from close and from behind Dorothy. Edit mode; nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string path = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
const string folder = "D:/GameDev/YellowBrickRoad/docs/reviews/ch7-n234/";
System.IO.Directory.CreateDirectory(folder);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var sb = new System.Text.StringBuilder();
UnityEngine.Vector3 Flat(UnityEngine.Vector3 v) => new UnityEngine.Vector3(v.x, 0f, v.z);
var map = new System.Collections.Generic.Dictionary<string, string>();
foreach (var l in System.IO.File.ReadAllLines("Assets/_Project/Localization/Source/Ch7.tsv")) { var c = l.Split('\t'); if (c.Length >= 3) map[c[0]] = c[1]; }
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch7Director>(UnityEngine.FindObjectsInactive.Include);
var so = new UnityEditor.SerializedObject(director);
var maze = (YBR.Narrative.Ch7Maze)so.FindProperty("m_Maze").objectReferenceValue;
var witch = (UnityEngine.Transform)so.FindProperty("m_Witch").objectReferenceValue;
var player = ((UnityEngine.Component)so.FindProperty("m_Player").objectReferenceValue).transform;
foreach (var s in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) s.forceMatrixRecalculationPerRender = true;
var go = new UnityEngine.GameObject("ShotCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 400f; cam.enabled = false; cam.fieldOfView = 50f;
var rt = new UnityEngine.RenderTexture(1920, 1080, 24); var picture = new UnityEngine.Texture2D(1920, 1080, UnityEngine.TextureFormat.RGB24, false);
void Render(string name)
{
    UnityEngine.Canvas.ForceUpdateCanvases(); cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 1920, 1080), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(folder + name + ".png", picture.EncodeToPNG());
}
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 look) { cam.transform.position = from; cam.transform.LookAt(look); Render(name); }

// ---- N-236: the maze rising far first (seen from the mouth, high), sinking from the dais out ----
var dais = maze.Dais;
var db = dais.GetComponentInChildren<UnityEngine.Renderer>().bounds;
foreach (var rr in dais.GetComponentsInChildren<UnityEngine.Renderer>()) db.Encapsulate(rr.bounds);
var top = new UnityEngine.Vector3(db.center.x, db.max.y, db.center.z);
var mouth = maze.Entrance.position;
var high = mouth + Flat(mouth - top).normalized * 4f + UnityEngine.Vector3.up * 9f;
// ---- N-234: the beam from her good eye onto Dorothy ----
var boss = witch.GetComponent<YBR.Gameplay.WitchBoss>();
witch.position = top;
// Dorothy just behind a glass wall her eye can reach through (the first such pane).
var aimAt = top + new UnityEngine.Vector3(-1f, 0f, 6.2f);
maze.Pose(1f);
foreach (var t in maze.GetComponentsInChildren<UnityEngine.Transform>(true))
{
    if (t.name != "MazeGlass") continue;
    var away = Flat(t.position - top).normalized;
    var n = t.right * UnityEngine.Mathf.Sign(UnityEngine.Vector3.Dot(t.right, away));
    var stand = t.position + n * 0.8f;
    var from = top + UnityEngine.Vector3.up * 1.4f;
    var to = stand + UnityEngine.Vector3.up * 0.4f;
    if (!UnityEngine.Physics.Raycast(from, (to - from).normalized, (to - from).magnitude - 0.2f, ~(1 << 2), UnityEngine.QueryTriggerInteraction.Ignore)) { aimAt = stand; break; }
}
player.position = new UnityEngine.Vector3(aimAt.x, 0.05f, aimAt.z);
witch.rotation = UnityEngine.Quaternion.LookRotation(Flat(player.position - witch.position));
var eye = boss.Eye;
var way = (player.position + UnityEngine.Vector3.up * 0.2f - eye).normalized;
sb.Append($"eye at {eye.ToString("F3")} (good eye on the head bone)\n");
var bs = new UnityEditor.SerializedObject(boss);
var beam = (UnityEngine.Transform)bs.FindProperty("m_Beam").objectReferenceValue;
foreach (var ps in beam.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) { }
// The player's view, as the maze camera has it: high behind Dorothy.
var behind = player.position + Flat(player.position - witch.position).normalized * 2.4f + UnityEngine.Vector3.up * 5.2f;
cam.transform.position = behind; cam.transform.LookAt((player.position + witch.position) * 0.5f + UnityEngine.Vector3.up * 0.6f);
float length = boss.ShowBeam(eye, way, 0.32f, cam);
foreach (var ps in beam.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) ps.Simulate(1.5f, true, true);
sb.Append($"beam length {length:F2}\n");
Render("beam_player");
// Close on her face, three quarters from the front on the beam's side: the beam must leave the pupil itself.
var side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, Flat(way)).normalized;
foreach (var (name, off, fov) in new[] { ("eye_close", side * 0.45f + Flat(way).normalized * 0.35f + UnityEngine.Vector3.up * 0.05f, 30f), ("eye_side", side * 1.3f + Flat(way).normalized * 0.4f + UnityEngine.Vector3.up * 0.15f, 35f), ("eye_front", Flat(way).normalized * 0.7f - side * 0.2f + UnityEngine.Vector3.up * 0.08f, 30f), ("eye_proof", Flat(way).normalized * 0.5f - side * 0.3f + UnityEngine.Vector3.up * 0.06f, 18f) })
{
    cam.transform.position = eye + off; cam.transform.LookAt(name == "eye_proof" ? eye : eye + Flat(way).normalized * 0.12f);
    cam.fieldOfView = fov;
    boss.ShowBeam(eye, way, 0.32f, cam);
    foreach (var ps in beam.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) ps.Simulate(1.5f, true, true);
    Render(name);
}
cam.fieldOfView = 50f;
var land = eye + way * length;
cam.transform.position = land + Flat(-way).normalized * 2.2f + side * 1.2f + UnityEngine.Vector3.up * 1.6f; cam.transform.LookAt(land);
boss.ShowBeam(eye, way, 0.32f, cam);
foreach (var ps in beam.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) ps.Simulate(1.5f, true, true);
Render("beam_spot");
// In the open (walls down), as in the fight: the beam to the floor a step past Dorothy, seen from the maze camera behind her, and the spot from near.
maze.Pose(0f);
var dir = Flat(player.position - witch.position).normalized;
player.position = new UnityEngine.Vector3(top.x, 0.05f, top.z) + dir * 5f;
var floorAt = player.position + dir * 1f;
way = (floorAt - eye).normalized;
var back2 = player.position + dir * 2.4f + UnityEngine.Vector3.up * 5.2f;
cam.transform.position = back2; cam.transform.LookAt((player.position + witch.position) * 0.5f + UnityEngine.Vector3.up * 0.6f);
length = boss.ShowBeam(eye, way, 0.32f, cam);
foreach (var ps in beam.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) ps.Simulate(1.5f, true, true);
sb.Append($"open beam length {length:F2}\n");
Render("open_player");
land = eye + way * length;
cam.transform.position = land + dir * 2.5f + side * 1.5f + UnityEngine.Vector3.up * 1.8f; cam.transform.LookAt(land + (witch.position - land) * 0.3f);
boss.ShowBeam(eye, way, 0.32f, cam);
foreach (var ps in beam.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) ps.Simulate(1.5f, true, true);
Render("open_spot");
{ var spotT = (UnityEngine.Transform)bs.FindProperty("m_BeamSpot").objectReferenceValue; var mr = spotT.GetComponent<UnityEngine.MeshRenderer>(); sb.Append($"spot active {spotT.gameObject.activeInHierarchy} at {spotT.position.ToString("F2")} land {land.ToString("F2")} scale {spotT.lossyScale.ToString("F2")} mat {mr.sharedMaterial?.name} shader {mr.sharedMaterial?.shader.name} tex {mr.sharedMaterial?.mainTexture?.name} color {mr.sharedMaterial?.GetColor("_BaseColor")} fwd {spotT.forward.ToString("F2")}\n"); }
beam.gameObject.SetActive(false);
UnityEngine.Object.DestroyImmediate(go); rt.Release();
UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
