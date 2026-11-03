// The farmhouse door against its real opening, Chapter 1 and the prologue: the opening measured by rays through the shell and the room's walls, the leaf's real box, pictures shut and open from both sides. door_<scene>_<tag>.jpg beside this script; numbers in the result. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var tag = System.IO.File.ReadAllText("D:/GameDev/_eval/p_door_tag.txt").Trim();
var folder = "D:/GameDev/YellowBrickRoad/docs/reviews/door-fit-20261103";
var log = new System.Text.StringBuilder();
foreach (var (shortName, scene) in new[] { ("ch1", "Assets/_Project/Scenes/Ch1_FirstDay.unity"), ("ch0", "Assets/_Project/Scenes/Ch0_Prologue.unity") })
{
    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
    var all = UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
    var shell = all.Where(t => t.name == "HouseExterior").OrderByDescending(t => t.position.y).First();     // the prologue's shut one is the house in the air
    var root = shell.parent;
    var door = root.GetComponentsInChildren<UnityEngine.Transform>(true).First(t => t.name == "HS_Door");
    log.AppendLine($"== {shortName}: {root.name}");
    var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
    var swap = root.GetComponent<YBR.Gameplay.HouseShellSwap>() ?? root.GetComponentInParent<YBR.Gameplay.HouseShellSwap>();
    log.AppendLine($"root {root.name} at {root.position:F2} rot {root.eulerAngles:F0}; door local pos {door.localPosition:F3} scale {door.localScale:F3} rot {door.localEulerAngles:F0}, parent {door.parent.name}; swap {swap != null}");
    foreach (var r in door.GetComponentsInChildren<UnityEngine.Renderer>(true)) log.AppendLine($"  leaf part {r.name} enabled {r.enabled} shut?");
    UnityEngine.Vector3 W(float x, float y, float z) => root.TransformPoint(new UnityEngine.Vector3(x, y, z));
    // The leaf, shut.
    var open0 = door.localRotation;
    door.localRotation = UnityEngine.Quaternion.identity;
    var parts = door.GetComponentsInChildren<UnityEngine.Renderer>(true).Where(r => r.enabled && r.name != "HS_Door" && !r.name.Contains("Collider")).ToArray();
    if (parts.Length > 0) { var b = parts[0].bounds; foreach (var r in parts) b.Encapsulate(r.bounds); var a = root.InverseTransformPoint(b.min); var e = root.InverseTransformPoint(b.max); log.AppendLine($"  leaf shut, room space: x {UnityEngine.Mathf.Min(a.x, e.x):F3}..{UnityEngine.Mathf.Max(a.x, e.x):F3}, y {a.y:F3}..{e.y:F3}, z {UnityEngine.Mathf.Min(a.z, e.z):F3}..{UnityEngine.Mathf.Max(a.z, e.z):F3}"); }
    foreach (var n in new[] { "DoorHeader", "DoorstepTop", "DoorShut" }) { var t = all.FirstOrDefault(x => x.name == n); if (t != null && t.TryGetComponent<UnityEngine.Renderer>(out var rr)) { var a = root.InverseTransformPoint(rr.bounds.min); var e = root.InverseTransformPoint(rr.bounds.max); log.AppendLine($"  {n}: x {a.x:F3}..{e.x:F3}, y {a.y:F3}..{e.y:F3}, z {a.z:F3}..{e.z:F3}, enabled {rr.enabled}"); } }
    // Pictures.
    var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
    var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main);
    var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
    data.renderPostProcessing = true; cam.nearClipPlane = 0.03f; cam.farClipPlane = 300f; cam.cullingMask = ~0;
    var player = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.PlayerController>(); if (player != null) player.transform.position = W(30f, -5f, 30f);
    var apply = swap != null ? typeof(YBR.Gameplay.HouseShellSwap).GetMethod("Apply", flags) : null;
    const int SW = 720, SH = 480, Cols = 4;
    var rt = new UnityEngine.RenderTexture(SW, SH, 24); var tex = new UnityEngine.Texture2D(SW, SH, UnityEngine.TextureFormat.RGB24, false);
    var shots = new (bool inside, bool open, UnityEngine.Vector3 from, UnityEngine.Vector3 at, float fov)[]
    {
        (false, false, new UnityEngine.Vector3(0f, 1.4f, -6.2f), new UnityEngine.Vector3(0f, 1.25f, -3f), 38f),
        (false, false, new UnityEngine.Vector3(-1.9f, 1.3f, -4.6f), new UnityEngine.Vector3(0.45f, 1.3f, -3f), 34f),
        (false, false, new UnityEngine.Vector3(1.9f, 1.3f, -4.6f), new UnityEngine.Vector3(-0.45f, 1.3f, -3f), 34f),
        (false, false, new UnityEngine.Vector3(0.2f, 1.5f, -3.9f), new UnityEngine.Vector3(0f, 2.1f, -3f), 42f),
        (false, true, new UnityEngine.Vector3(0.4f, 1.4f, -6.2f), new UnityEngine.Vector3(-0.1f, 1.25f, -3f), 38f),
        (false, true, new UnityEngine.Vector3(-2.3f, 1.3f, -5f), new UnityEngine.Vector3(-0.4f, 1.2f, -3.2f), 38f),
        (true, false, new UnityEngine.Vector3(0f, 1.5f, 0.2f), new UnityEngine.Vector3(0f, 1.4f, -3f), 38f),
        (true, false, new UnityEngine.Vector3(-1.5f, 1.45f, -1.6f), new UnityEngine.Vector3(0.5f, 1.3f, -3f), 36f),
        (true, false, new UnityEngine.Vector3(1.5f, 1.45f, -1.6f), new UnityEngine.Vector3(-0.5f, 1.3f, -3f), 36f),
        (true, false, new UnityEngine.Vector3(0.1f, 1.4f, -1.7f), new UnityEngine.Vector3(0.1f, 2.2f, -3f), 44f),
        (true, false, new UnityEngine.Vector3(0.1f, 1.2f, -1.7f), new UnityEngine.Vector3(0.1f, 0.3f, -3f), 44f),
        (true, true, new UnityEngine.Vector3(0.3f, 1.5f, 0.2f), new UnityEngine.Vector3(0f, 1.4f, -3f), 38f),
    };
    var sheet = new UnityEngine.Texture2D(SW * Cols, SH * 3, UnityEngine.TextureFormat.RGB24, false);
    for (int i = 0; i < shots.Length; i++)
    {
        var s = shots[i];
        if (apply != null) apply.Invoke(swap, new object[] { s.inside });
        door.localRotation = s.open ? UnityEngine.Quaternion.Euler(0f, 100f, 0f) : UnityEngine.Quaternion.identity;
        cam.fieldOfView = s.fov; go.transform.position = W(s.from.x, s.from.y, s.from.z); go.transform.LookAt(W(s.at.x, s.at.y, s.at.z));
        cam.targetTexture = rt; cam.Render(); cam.Render();
        UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, SW, SH), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
        sheet.SetPixels(SW * (i % Cols), SH * (2 - i / Cols), SW, SH, tex.GetPixels());
    }
    sheet.Apply();
    System.IO.File.WriteAllBytes($"{folder}/door_{shortName}_{tag}.jpg", sheet.EncodeToJPG(90));
    door.localRotation = open0;
    UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(sheet);
}
System.IO.File.WriteAllText(folder + "/door_" + tag + ".txt", log.ToString());
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch1_FirstDay.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return "written";
