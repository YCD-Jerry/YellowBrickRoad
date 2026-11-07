// Round 12 review shots (N-229, N-234, N-235, N-236, N-237) into docs/reviews/ch7-round12/. Edit mode; nothing saved, the scene reopened after.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string path = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
const string folder = "D:/GameDev/YellowBrickRoad/docs/reviews/ch7-round12/";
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
foreach (var (k, name) in new[] { (0.25f, "maze_rise_25"), (0.5f, "maze_rise_50"), (0.75f, "maze_rise_75") }) { maze.Pose(k); Shot(name, high, top); }
// Sinking runs the same pose backwards: at 0.75 of the way down the walls round her are already gone.
foreach (var (k, name) in new[] { (0.7f, "maze_sink_30"), (0.4f, "maze_sink_60") }) { maze.Pose(k); Shot(name, high, top); }
maze.Pose(1f);

// ---- N-235: the glass, from above ----
int glass = 0; foreach (var t in maze.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == "MazeGlass") glass++;
sb.Append($"glass walls {glass}\n");
Shot("glass_top", top + UnityEngine.Vector3.up * 22f + UnityEngine.Vector3.back * 0.01f, top);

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
// Close on her face from the side: the beam leaves the eye itself.
var side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, Flat(way)).normalized;
var close = eye + side * 1.3f + Flat(way).normalized * 0.4f + UnityEngine.Vector3.up * 0.15f;
cam.transform.position = close; cam.transform.LookAt(eye + Flat(way).normalized * 0.35f);
cam.fieldOfView = 35f;
boss.ShowBeam(eye, way, 0.32f, cam);
foreach (var ps in beam.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) ps.Simulate(1.5f, true, true);
Render("beam_eye");
cam.fieldOfView = 50f;
// Where it lands: the warm spot on the stones by her feet.
var land = eye + way * length;
cam.transform.position = land + Flat(-way).normalized * 2.2f + side * 1.2f + UnityEngine.Vector3.up * 1.6f; cam.transform.LookAt(land);
boss.ShowBeam(eye, way, 0.32f, cam);
Render("beam_spot");
beam.gameObject.SetActive(false);

// ---- N-237: the tree in the yard, in its pit ----
var treeAt = YBR.Narrative.Ch7Director.k_TreeAt;
maze.Pose(0f);
Shot("tree_yard", treeAt + new UnityEngine.Vector3(6f, 4f, -9f), treeAt + UnityEngine.Vector3.up * 3f);
Shot("tree_pit", treeAt + new UnityEngine.Vector3(2.2f, 1.6f, -2.6f), treeAt + UnityEngine.Vector3.up * 0.2f);

// ---- N-229: a job screen with the skip hint in the bottom-left, Leave in the bottom-right ----
var font = UnityEngine.Object.FindFirstObjectByType<TMPro.TMP_Text>(UnityEngine.FindObjectsInactive.Include).font;
var art = so.FindProperty("m_ScrubArt");
if (art.arraySize == 3)
{
    YBR.Narrative.Ch7ChorePanel.ScrubDirty = (UnityEngine.Texture2D)art.GetArrayElementAtIndex(0).objectReferenceValue;
    YBR.Narrative.Ch7ChorePanel.ScrubClean = (UnityEngine.Texture2D)art.GetArrayElementAtIndex(1).objectReferenceValue;
    YBR.Narrative.Ch7ChorePanel.ScrubRag = (UnityEngine.Texture2D)art.GetArrayElementAtIndex(2).objectReferenceValue;
}
var bg = so.FindProperty("m_ChoreBackdrops");
var backdrops = new UnityEngine.Texture2D[bg.arraySize];
for (int i = 0; i < backdrops.Length; i++) backdrops[i] = (UnityEngine.Texture2D)bg.GetArrayElementAtIndex(i).objectReferenceValue;
YBR.Narrative.Ch7ChorePanel.Backdrops = backdrops;
var ui = new UnityEngine.GameObject("UiCam"); var uiCam = ui.AddComponent<UnityEngine.Camera>(); uiCam.enabled = false; uiCam.transform.position = new UnityEngine.Vector3(0f, -500f, 0f);
uiCam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; uiCam.backgroundColor = UnityEngine.Color.black;
var panel = YBR.Narrative.Ch7ChorePanel.Create(font, 0);
var pc = panel.GetComponent<UnityEngine.Canvas>(); pc.renderMode = UnityEngine.RenderMode.ScreenSpaceCamera; pc.worldCamera = uiCam; pc.planeDistance = 1f;
UnityEngine.Localization.LocalizedString L(string key) => new UnityEngine.Localization.LocalizedString("Ch7", key);
var scrub = new YBR.Narrative.Ch7Scrub(YBR.Narrative.Ch7ChorePanel.HaveScrubArt ? YBR.Narrative.Ch7ChorePanel.PotAt : null);
panel.Show(YBR.Narrative.Ch7ChorePanel.Kind.Scrub, scrub, L("ch7_chore_scrub"), L("ch7_chore_scrub_how"), L("ch7_chore_leave"), L("ch7_chore_done"));
var hint = YBR.Narrative.Ch7SkipHint.Create(font, 5, L("ch7_skip_hint"));
var hc = hint.GetComponent<UnityEngine.Canvas>(); hc.renderMode = UnityEngine.RenderMode.ScreenSpaceCamera; hc.worldCamera = uiCam; hc.planeDistance = 0.5f;
hint.Corner(true);
hint.GetComponent<UnityEngine.CanvasGroup>().alpha = 1f;
panel.GetComponent<UnityEngine.CanvasGroup>().alpha = 1f;
panel.SendMessage("Draw", 0.5f, UnityEngine.SendMessageOptions.DontRequireReceiver);
foreach (var t in new[] { panel.gameObject, hint.gameObject })
    foreach (var lt in t.GetComponentsInChildren<YBR.UI.LocalizedTMP>(true))
    {
        var field = typeof(YBR.UI.LocalizedTMP).GetField("m_String", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        var ls = field?.GetValue(lt) as UnityEngine.Localization.LocalizedString;
        var key = ls != null ? ls.TableEntryReference.Key : null;
        if (key != null && map.TryGetValue(key, out var zh)) lt.Text.text = zh;
    }
UnityEngine.Canvas.ForceUpdateCanvases();
uiCam.targetTexture = rt; uiCam.Render(); uiCam.Render();
UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 1920, 1080), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; uiCam.targetTexture = null;
System.IO.File.WriteAllBytes(folder + "job_skip_corner.png", picture.EncodeToPNG());

UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(ui); rt.Release();
UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
