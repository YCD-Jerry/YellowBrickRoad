// The doorway measured for real: an orthographic camera straight at the door, 2.5 mm a pixel, clipped to the wall's depth, drawing one thing at a time against magenta (the Tripo shell, the room's front wall, the leaf shut, the header). Prints each opening's edges in room space, and saves a tick-marked picture of the shell. Nothing saved in the scene.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var tag = System.IO.File.ReadAllText("D:/GameDev/_eval/p_door_tag.txt").Trim();
var folder = "D:/GameDev/YellowBrickRoad/docs/reviews/door-fit-20261103";
var log = new System.Text.StringBuilder();
foreach (var (shortName, scene) in new[] { ("ch1", "Assets/_Project/Scenes/Ch1_FirstDay.unity"), ("ch0", "Assets/_Project/Scenes/Ch0_Prologue.unity") })
{
    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
    var all = UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
    foreach (var shell in all.Where(t => t.name == "HouseExterior"))
    {
        var root = shell.parent;
        var door = root.GetComponentsInChildren<UnityEngine.Transform>(true).FirstOrDefault(t => t.name == "HS_Door");
        var wall = root.GetComponentsInChildren<UnityEngine.Transform>(true).FirstOrDefault(t => t.name == "HS_Wall_Front");
        var header = root.GetComponentsInChildren<UnityEngine.Transform>(true).FirstOrDefault(t => t.name == "DoorHeader");
        log.AppendLine($"== {shortName} {root.name} at {root.position:F1}: door scale {door?.localScale:F3} rot {door?.localEulerAngles:F0} pos {door?.localPosition:F3}");
        var renderers = UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
        var was = renderers.ToDictionary(r => r, r => r.enabled);
        void Only(params UnityEngine.Transform[] keep) { foreach (var r in renderers) r.enabled = keep.Any(k => k != null && (r.transform == k || r.transform.IsChildOf(k))) && r.name != "HS_Door"; }
        var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
        var data = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); data.renderPostProcessing = false;
        cam.orthographic = true; cam.orthographicSize = 1.5f; cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = UnityEngine.Color.magenta;
        go.transform.rotation = root.rotation; go.transform.position = root.TransformPoint(new UnityEngine.Vector3(0f, 1.3f, -8f));
        cam.nearClipPlane = 4.3f; cam.farClipPlane = 6.0f;     // room-space z from -3.7 to -2.0: the wall only
        const int S = 1200; float mm = 3f / S;
        var rt = new UnityEngine.RenderTexture(S, S, 24); var tex = new UnityEngine.Texture2D(S, S, UnityEngine.TextureFormat.RGB24, false);
        UnityEngine.Color32[] Draw() { cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, S, S), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null; return tex.GetPixels32(); }
        bool Empty(UnityEngine.Color32 c) => c.r > 240 && c.g < 16 && c.b > 240;
        float X(int px) => (px + 0.5f - S / 2f) * mm;              // room x (the camera looks along +z, so x runs left to right)
        float Y(int py) => 1.3f + (py + 0.5f - S / 2f) * mm;
        int Px(float x) => UnityEngine.Mathf.RoundToInt(x / mm + S / 2f);
        int Py(float y) => UnityEngine.Mathf.RoundToInt((y - 1.3f) / mm + S / 2f);
        void Hole(string what, UnityEngine.Color32[] p)
        {
            foreach (var y in new[] { 0.32f, 0.6f, 1.2f, 1.8f, 2.05f })
            {
                int row = Py(y), mid = S / 2;
                if (!Empty(p[row * S + mid])) { log.AppendLine($"  {what} y={y:F2}: solid at centre"); continue; }
                int a = mid, b = mid; while (a > 0 && Empty(p[row * S + a - 1])) a--; while (b < S - 1 && Empty(p[row * S + b + 1])) b++;
                log.AppendLine($"  {what} y={y:F2}: open x {X(a):F3} .. {X(b):F3}");
            }
            foreach (var x in new[] { -0.5f, 0f, 0.5f })
            {
                int col = Px(x), mid = Py(1.2f);
                if (!Empty(p[mid * S + col])) { log.AppendLine($"  {what} x={x:F2}: solid at y=1.2"); continue; }
                int a = mid, b = mid; while (a > 0 && Empty(p[(a - 1) * S + col])) a--; while (b < S - 1 && Empty(p[(b + 1) * S + col])) b++;
                log.AppendLine($"  {what} x={x:F2}: open y {Y(a):F3} .. {Y(b):F3}");
            }
        }
        void Solid(string what, UnityEngine.Color32[] p)
        {
            int minX = S, maxX = -1, minY = S, maxY = -1;
            for (int j = 0; j < S; j++) for (int i = 0; i < S; i++) if (!Empty(p[j * S + i])) { if (i < minX) minX = i; if (i > maxX) maxX = i; if (j < minY) minY = j; if (j > maxY) maxY = j; }
            log.AppendLine(maxX < 0 ? $"  {what}: nothing drawn" : $"  {what}: x {X(minX):F3} .. {X(maxX):F3}, y {Y(minY):F3} .. {Y(maxY):F3}");
        }
        var shut = door.localRotation; door.localRotation = UnityEngine.Quaternion.identity;
        Only(shell); Hole("shell", Draw());
        // The shell in colour, door out, with a tick every 10 cm: where its own painted posts really stand.
        var picture = (UnityEngine.Color32[])Draw().Clone();
        for (float t = -1.2f; t <= 1.21f; t += 0.1f) { int c = Px(t); bool major = UnityEngine.Mathf.Abs(t - UnityEngine.Mathf.Round(t * 2f) / 2f) < 0.01f; for (int j = major ? 0 : 0; j < (major ? 60 : 30); j++) picture[j * S + c] = new UnityEngine.Color32(255, 255, 255, 255); }
        for (float t = 0f; t <= 2.8f; t += 0.1f) { int r = Py(t); if (r < 0 || r >= S) continue; bool major = UnityEngine.Mathf.Abs(t - UnityEngine.Mathf.Round(t * 2f) / 2f) < 0.01f; for (int i = 0; i < (major ? 60 : 30); i++) picture[r * S + i] = new UnityEngine.Color32(255, 255, 255, 255); }
        var pic = new UnityEngine.Texture2D(S, S, UnityEngine.TextureFormat.RGB24, false); pic.SetPixels32(picture); pic.Apply();
        System.IO.File.WriteAllBytes($"{folder}/shell_{shortName}_{root.name}_{tag}.jpg", pic.EncodeToJPG(92)); UnityEngine.Object.DestroyImmediate(pic);
        if (wall != null) { Only(wall); Hole("room wall", Draw()); }
        Only(door); Solid("leaf shut", Draw());
        if (header != null) { Only(header); Solid("header", Draw()); }
        var jambs = root.GetComponentsInChildren<UnityEngine.Transform>(true).Where(t => t.name.StartsWith("DoorJamb")).ToArray();
        if (jambs.Length > 0)
        {
            Only(new[] { shell, door }.Concat(jambs).Concat(header != null ? new[] { header } : new UnityEngine.Transform[0]).ToArray());
            var sealedView = Draw();
            int holes = 0; for (int j = Py(0.26f); j < Py(2.2f); j++) for (int i = Px(-0.8f); i < Px(0.8f); i++) if (Empty(sealedView[j * S + i])) holes++;
            log.AppendLine($"  shut, everything drawn: {holes} see-through pixels in the doorway");
        }
        foreach (var r in renderers) r.enabled = was[r];
        door.localRotation = shut;
        UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
    }
}
System.IO.File.WriteAllText(folder + "/gap_" + tag + ".txt", log.ToString());
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch1_FirstDay.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return "written";
