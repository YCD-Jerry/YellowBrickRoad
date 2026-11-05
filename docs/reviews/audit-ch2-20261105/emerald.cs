// N-90: Chapter 2's hidden emerald in both built scenes: the data, then what it looks like from the player's height (Ch2_Scarecrow only), emerald.png. The stone's mesh is made at
// run time, so it is put on by reflection here. Nothing saved: the scene is reloaded at the end.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string Out = "D:/GameDev/YellowBrickRoad/docs/reviews/audit-ch2-20261105/";
var said = new System.Text.StringBuilder();
bool wasAsync = UnityEditor.EditorSettings.asyncShaderCompilation;
UnityEditor.EditorSettings.asyncShaderCompilation = false;      // flat cyan otherwise
foreach (var scene in new[] { "Assets/_Project/Scenes/World/Ch2_Tile.unity", "Assets/_Project/Scenes/Ch2_Scarecrow.unity" })
{
    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
    var all = UnityEngine.Object.FindObjectsByType<YBR.Gameplay.WorldEmerald>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
    said.AppendLine(scene + ": emeralds " + all.Length);
    if (all.Length == 0) continue;
    var e = all[0];
    var at = e.transform.position;
    said.AppendLine(" id " + e.Id + " at " + at.ToString("F2") + " parent " + e.transform.parent.name + " layer " + e.gameObject.layer + " colliders " + e.GetComponentsInChildren<UnityEngine.Collider>(true).Length);
    var so = new UnityEditor.SerializedObject(e.GetComponent<YBR.Gameplay.Interactable>());
    var it = so.GetIterator(); it.Next(true);
    while (it.NextVisible(false)) if (it.propertyType == UnityEditor.SerializedPropertyType.Float) said.AppendLine(" interactable " + it.name + " " + it.floatValue.ToString("F2"));
    var cf = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.CornField>(UnityEngine.FindObjectsInactive.Include);
    float near = 99f; int within = 0, total = 0;
    foreach (UnityEngine.Transform s in cf.transform)
    {
        if (s.name == "Dust") continue;
        total++;
        var d = new UnityEngine.Vector2(s.position.x - at.x, s.position.z - at.z).magnitude;
        if (d < near) near = d;
        if (d < 1.3f) within++;
    }
    said.AppendLine(" stalks " + total + ", nearest " + near.ToString("F2") + " m, within 1.3 m " + within);
    UnityEngine.RaycastHit hit;
    said.AppendLine(" ground under it (physics): " + (UnityEngine.Physics.Raycast(at + UnityEngine.Vector3.up * 3f, UnityEngine.Vector3.down, out hit, 8f, ~(1 << 2)) ? (at.y - hit.point.y).ToString("F2") + " m below, " + hit.collider.name : "no hit"));
    int others = 0; string closest = ""; float cd = 99f;
    foreach (var i in UnityEngine.Object.FindObjectsByType<YBR.Gameplay.Interactable>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
    {
        if (i.gameObject == e.gameObject) continue;
        others++; var d = UnityEngine.Vector3.Distance(i.transform.position, at); if (d < cd) { cd = d; closest = i.name; }
    }
    said.AppendLine(" nearest other F of " + others + ": " + closest + " " + cd.ToString("F1") + " m");
    if (!scene.Contains("Ch2_Scarecrow")) continue;
    var make = typeof(YBR.Gameplay.WorldEmerald).GetMethod("StoneMesh", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
    e.GetComponent<UnityEngine.MeshFilter>().sharedMesh = (UnityEngine.Mesh)make.Invoke(null, null);
    var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
    var main = UnityEngine.Camera.main; if (main != null && main != cam) cam.CopyFrom(main);
    var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
    data.renderPostProcessing = true; cam.fieldOfView = 50f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 300f;
    int W = 480, H = 320; var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
    var eyes = new[] { new UnityEngine.Vector3(1.0f, 1.3f, 0.6f), new UnityEngine.Vector3(-1.1f, 1.3f, -0.5f), new UnityEngine.Vector3(2.4f, 1.3f, 1.8f), new UnityEngine.Vector3(4.0f, 1.3f, 3.0f), new UnityEngine.Vector3(2.5f, 2.2f, 0f), new UnityEngine.Vector3(0.35f, 0.4f, 0.3f) };
    var sheet = new UnityEngine.Texture2D(W * 3, H * 2, UnityEngine.TextureFormat.RGB24, false);
    for (int i = 0; i < eyes.Length; i++)
    {
        go.transform.position = at + eyes[i]; go.transform.LookAt(at);
        cam.targetTexture = rt; cam.Render(); cam.Render();
        UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
        sheet.SetPixels(W * (i % 3), H * (1 - i / 3), W, H, tex.GetPixels());
    }
    sheet.Apply(); System.IO.File.WriteAllBytes(Out + "emerald.png", sheet.EncodeToPNG());
    cam.targetTexture = null;
    UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(sheet);
}
UnityEditor.EditorSettings.asyncShaderCompilation = wasAsync;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch2_Scarecrow.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return said.ToString();
