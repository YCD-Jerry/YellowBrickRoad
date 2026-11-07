// N-216 / N-217 review shots: the maze raised, the glass walls close and from above; the HUD with the objective at the barrel; the HUD after the Witch melts (no maze line).
// Edit mode; nothing saved, the scene reopened after.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string path = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
const string folder = "D:/GameDev/YellowBrickRoad/docs/reviews/ch7-round11/";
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
maze.Pose(1f);
var dais = maze.Dais;
var db = dais.GetComponentInChildren<UnityEngine.Renderer>().bounds;
foreach (var rr in dais.GetComponentsInChildren<UnityEngine.Renderer>()) db.Encapsulate(rr.bounds);
var top = new UnityEngine.Vector3(db.center.x, db.max.y, db.center.z);
witch.position = top;
witch.rotation = UnityEngine.Quaternion.LookRotation(Flat(maze.Entrance.position - top));
foreach (var s in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Exclude, UnityEngine.FindObjectsSortMode.None)) s.forceMatrixRecalculationPerRender = true;
var panes = new System.Collections.Generic.List<UnityEngine.Transform>();
foreach (var t in maze.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == "MazeGlass") panes.Add(t);
sb.Append($"glass panes {panes.Count}\n");
foreach (var p in panes) sb.Append($"  {p.position} yaw {p.eulerAngles.y:F0}, layer {p.gameObject.layer}, collider {p.GetComponent<UnityEngine.BoxCollider>() != null}\n");
// The beam's own test: from her eye to Dorothy behind the nearest pane, with WitchBoss's mask (all but layer 2).
var go = new UnityEngine.GameObject("ShotCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 400f; cam.enabled = false; cam.fieldOfView = 50f;
var rt = new UnityEngine.RenderTexture(1920, 1080, 24); var picture = new UnityEngine.Texture2D(1920, 1080, UnityEngine.TextureFormat.RGB24, false);
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 look)
{
    cam.transform.position = from; cam.transform.LookAt(look); UnityEngine.Canvas.ForceUpdateCanvases(); cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 1920, 1080), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(folder + name + ".png", picture.EncodeToPNG());
}
if (panes.Count > 0)
{
    // Every pane: Dorothy just behind it (away from the dais); does her eye reach Dorothy's chest past it (WitchBoss's mask, all but layer 2)?
    var eye = top + UnityEngine.Vector3.up * 1.45f;
    UnityEngine.Transform best = null; UnityEngine.Vector3 bestNormal = default;
    foreach (var pane in panes)
    {
        var away = Flat(pane.position - top).normalized;
        var normal = pane.right * UnityEngine.Mathf.Sign(UnityEngine.Vector3.Dot(pane.right, away));
        var chest = pane.position + normal * 0.8f + UnityEngine.Vector3.up * 0.9f;
        var dir = chest - eye;
        bool blocked = UnityEngine.Physics.Raycast(eye, dir.normalized, out var hit, dir.magnitude - 0.3f, ~(1 << 2), UnityEngine.QueryTriggerInteraction.Ignore);
        // And the same line with every layer: does the glass stand in it (so it is the glass she sees through)?
        bool glassInWay = false;
        foreach (var h in UnityEngine.Physics.RaycastAll(eye, dir.normalized, dir.magnitude - 0.3f, ~0, UnityEngine.QueryTriggerInteraction.Ignore)) if (h.collider.transform == pane) glassInWay = true;
        sb.Append($"pane {pane.position}: eye to Dorothy behind it {(blocked ? "blocked by " + hit.collider.name : "reaches her")}, the glass in the line {glassInWay}\n");
        if (!blocked && glassInWay && best == null) { best = pane; bestNormal = normal; }
    }
    if (best == null) { best = panes[0]; bestNormal = best.right; }
    var stand = best.position + bestNormal * 0.8f;
    player.position = stand; player.rotation = UnityEngine.Quaternion.LookRotation(-bestNormal);
    bool walk = UnityEngine.Physics.Raycast(stand + UnityEngine.Vector3.up * 0.9f, -bestNormal, out var wh, 2f, ~0, UnityEngine.QueryTriggerInteraction.Ignore);
    sb.Append($"shot pane {best.position}; walking into it hits {(walk ? wh.collider.name : "nothing")}\n");
    var mid = best.position + UnityEngine.Vector3.up * 1.3f;
    // Close: from the dais side, a little off square, the Witch's side lit; through: from behind Dorothy towards the Witch.
    Shot("glass_close", mid - bestNormal * 2.4f + best.forward * 1.0f + UnityEngine.Vector3.up * 0.4f, mid);
    // The player's view (the maze camera is high and behind her): Dorothy behind the glass, the Witch turned to her, her eye beam through the pane onto Dorothy.
    var boss = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.WitchBoss>(UnityEngine.FindObjectsInactive.Include);
    if (boss != null)
    {
        var bs = new UnityEditor.SerializedObject(boss);
        var beam = (UnityEngine.Transform)bs.FindProperty("m_Beam").objectReferenceValue;
        float eyeHigh = bs.FindProperty("m_EyeHeight").floatValue;
        witch.rotation = UnityEngine.Quaternion.LookRotation(Flat(stand - witch.position));
        var from = witch.position + UnityEngine.Vector3.up * eyeHigh;
        var to = stand + UnityEngine.Vector3.up * 0.9f;
        beam.gameObject.SetActive(true);
        beam.SetPositionAndRotation(from, UnityEngine.Quaternion.LookRotation(to - from));
        beam.localScale = new UnityEngine.Vector3(0.32f, 0.19f, (to - from).magnitude);
        sb.Append($"beam from {from} to {to}\n");
    }
    Shot("glass_player", stand + bestNormal * 2.4f + UnityEngine.Vector3.up * 5.2f, (stand + witch.position) * 0.5f + UnityEngine.Vector3.up * 0.5f);
    Shot("glass_through", stand + bestNormal * 0.45f + UnityEngine.Vector3.up * 1.75f, eye);
}
Shot("glass_top", top + UnityEngine.Vector3.up * 26f + UnityEngine.Vector3.back * 0.01f, top);
Shot("glass_top_near", top + UnityEngine.Vector3.up * 13f + UnityEngine.Vector3.back * 0.01f, top);
// The HUD: on the shot camera, the objective (and the maze line) written in as the director would.
var hud = UnityEngine.Object.FindFirstObjectByType<YBR.UI.Hud>(UnityEngine.FindObjectsInactive.Include);
var hs = new UnityEditor.SerializedObject(hud);
var canvas = hud.GetComponentInParent<UnityEngine.Canvas>();
canvas.renderMode = UnityEngine.RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 0.3f;
foreach (var g in canvas.GetComponentsInChildren<UnityEngine.CanvasGroup>(true)) g.alpha = 0f;
var objective = (UnityEngine.CanvasGroup)hs.FindProperty("m_ObjectiveGroup").objectReferenceValue;
var objectiveText = (YBR.UI.LocalizedTMP)hs.FindProperty("m_ObjectiveText").objectReferenceValue;
var tutorial = (UnityEngine.CanvasGroup)hs.FindProperty("m_TutorialGroup").objectReferenceValue;
var tutorialText = (YBR.UI.LocalizedTMP)hs.FindProperty("m_TutorialText").objectReferenceValue;
void Hud(string objectiveKey, bool mazeLine)
{
    for (var t = objective.transform; t != canvas.transform && t != null; t = t.parent) { var g = t.GetComponent<UnityEngine.CanvasGroup>(); if (g != null) g.alpha = 1f; }
    objective.alpha = 1f;
    objectiveText.Text.text = "◆<indent=1.4em>" + map[objectiveKey] + "</indent>";
    tutorial.alpha = mazeLine ? 1f : 0f;
    tutorialText.Text.text = map["ch7_tut_maze"];
}
// At the barrel, no water yet.
var barrel = maze.Water.position;
var inward = Flat(top - barrel).normalized;
player.position = barrel + inward * 1.1f; player.rotation = UnityEngine.Quaternion.LookRotation(-inward);
Hud("ch7_obj_at_barrel", true);
Shot("hud_at_barrel", barrel + inward * 0.8f + UnityEngine.Vector3.up * 7.5f, barrel);
Hud("ch7_obj_barrel_close", true);
player.position = barrel + inward * 3.6f;
Shot("hud_barrel_close", player.position + inward * 1.2f + UnityEngine.Vector3.up * 6.5f, barrel + UnityEngine.Vector3.up * 0.4f);
// After she melts: the pile on the dais, the shoe to pick up, no maze line.
var clothes = (UnityEngine.GameObject)so.FindProperty("m_WitchClothes").objectReferenceValue;
var shoes = (UnityEngine.GameObject)so.FindProperty("m_WitchShoes").objectReferenceValue;
witch.gameObject.SetActive(false);
clothes.SetActive(true); clothes.transform.position = top; shoes.SetActive(true); shoes.transform.position = top;
maze.Pose(0f);
var toMouth = Flat(maze.Entrance.position - top).normalized;
player.position = top + toMouth * 1.6f; player.rotation = UnityEngine.Quaternion.LookRotation(-toMouth);
Hud("ch7_obj_shoe", false);
Shot("hud_after_witch", top + toMouth * 5.5f + UnityEngine.Vector3.up * 3.4f, top);
UnityEngine.Object.DestroyImmediate(go); rt.Release();
UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
