// Fixed-time stills of the hold ring and the way-marker, in an empty edit-mode scene (no Play). G-10 / G-12.
var outDir = "D:/GameDev/_wip/uimotion/shots/";
System.IO.Directory.CreateDirectory(outDir);
UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);

var camGo = new UnityEngine.GameObject("_cam");
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
cam.backgroundColor = UnityEngine.Color.black;
cam.fieldOfView = 50f;
cam.nearClipPlane = 0.1f;
cam.farClipPlane = 500f;
cam.transform.position = new UnityEngine.Vector3(0f, 3f, -6f);
cam.transform.rotation = UnityEngine.Quaternion.Euler(14f, 0f, 0f);

const int W = 1920, H = 1080;
var rt = new UnityEngine.RenderTexture(W, H, 24, UnityEngine.RenderTextureFormat.ARGB32);
rt.antiAliasing = 4;
cam.targetTexture = rt;

var canvasGo = new UnityEngine.GameObject("_canvas", typeof(UnityEngine.RectTransform));
var canvas = canvasGo.AddComponent<UnityEngine.Canvas>();
canvas.renderMode = UnityEngine.RenderMode.ScreenSpaceCamera;
canvas.worldCamera = cam;
canvas.planeDistance = 1f;
var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
scaler.referenceResolution = new UnityEngine.Vector2(1920, 1080);
scaler.matchWidthOrHeight = 0.5f;
var hud = canvasGo.AddComponent<YBR.UI.Hud>();
var root = (UnityEngine.RectTransform)canvasGo.transform;
root.sizeDelta = new UnityEngine.Vector2(W, H);

// Background: a painting or a flat colour.
var bgGo = new UnityEngine.GameObject("Bg", typeof(UnityEngine.RectTransform));
bgGo.transform.SetParent(root, false);
var bgRect = (UnityEngine.RectTransform)bgGo.transform;
bgRect.anchorMin = UnityEngine.Vector2.zero; bgRect.anchorMax = UnityEngine.Vector2.one; bgRect.offsetMin = bgRect.offsetMax = UnityEngine.Vector2.zero;
var bg = bgGo.AddComponent<UnityEngine.UI.RawImage>();

// The prompt, as Ch0GrayboxBuilder builds it.
var font = UnityEditor.AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/_Project/Localization/Fonts/LXGWWenKai SDF.asset");
var keys = UnityEditor.AssetDatabase.LoadAssetAtPath<TMPro.TMP_SpriteAsset>("Assets/_Project/Art/UI/KeySprites.asset");
var promptGo = new UnityEngine.GameObject("Prompt", typeof(UnityEngine.RectTransform));
promptGo.transform.SetParent(root, false);
var promptRect = (UnityEngine.RectTransform)promptGo.transform;
promptRect.anchorMin = promptRect.anchorMax = new UnityEngine.Vector2(0.5f, 0f);
promptRect.anchoredPosition = new UnityEngine.Vector2(0f, 200f);
promptRect.sizeDelta = new UnityEngine.Vector2(900f, 56f);
promptGo.AddComponent<UnityEngine.CanvasGroup>();
var textGo = new UnityEngine.GameObject("Text", typeof(UnityEngine.RectTransform));
textGo.transform.SetParent(promptRect, false);
var textRect = (UnityEngine.RectTransform)textGo.transform;
textRect.anchorMin = UnityEngine.Vector2.zero; textRect.anchorMax = UnityEngine.Vector2.one; textRect.offsetMin = textRect.offsetMax = UnityEngine.Vector2.zero;
var text = textGo.AddComponent<TMPro.TextMeshProUGUI>();
text.font = font; text.fontSize = 32f; text.alignment = TMPro.TextAlignmentOptions.Center; text.spriteAsset = keys;
text.color = new UnityEngine.Color(1f, 0.96f, 0.86f);
text.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
text.raycastTarget = false;
var oldRing = new UnityEngine.GameObject("HoldRing", typeof(UnityEngine.RectTransform));
oldRing.transform.SetParent(promptRect, false);
oldRing.AddComponent<UnityEngine.UI.Image>();

var ring = YBR.UI.HoldRing.Install(hud);
if (ring == null) return "no ring installed";

// Marker layer + world.
var markerGo = new UnityEngine.GameObject("Markers", typeof(UnityEngine.RectTransform));
markerGo.transform.SetParent(root, false);
var markerRect = (UnityEngine.RectTransform)markerGo.transform;
markerRect.anchorMin = UnityEngine.Vector2.zero; markerRect.anchorMax = UnityEngine.Vector2.one; markerRect.offsetMin = markerRect.offsetMax = UnityEngine.Vector2.zero;
var markers = markerGo.AddComponent<YBR.UI.ObjectiveMarkers>();
var ground = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube);
ground.transform.position = new UnityEngine.Vector3(0f, -0.5f, 60f);
ground.transform.localScale = new UnityEngine.Vector3(400f, 1f, 400f);
ground.GetComponent<UnityEngine.MeshRenderer>().enabled = false;
UnityEngine.Physics.SyncTransforms();

System.Func<string, UnityEngine.Texture2D> card = n => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>("Assets/_Project/Art/UI/" + n + ".png");
var paintings = new[] { card("UI_Card_Ch1"), card("UI_Card_Ch3"), card("UI_Card_Ch5") };
var read = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
System.Action<string> shot = name =>
{
    UnityEngine.Canvas.ForceUpdateCanvases();
    cam.Render();
    UnityEngine.RenderTexture.active = rt;
    read.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0);
    read.Apply();
    UnityEngine.RenderTexture.active = null;
    System.IO.File.WriteAllBytes(outDir + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(read));
};
System.Action<UnityEngine.Texture, UnityEngine.Color> setBg = (t, c) => { bg.texture = t; bg.color = c; bg.uvRect = new UnityEngine.Rect(0, 0, 1, 1); };

// ------------------------------------------------ Hold ring, at 60 fps, 1.5 s hold.
var lines = new[] { YBR.UI.Hud.WithHoldKey("按住 F  伸手够托托"), YBR.UI.Hud.WithHoldKey("Hold F  Reach for Toto") };
var log = new System.Text.StringBuilder();
for (int l = 0; l < lines.Length; l++)
{
    text.text = lines[l];
    text.ForceMeshUpdate();
    ring.FindKey();
    setBg(paintings[l], UnityEngine.Color.white);
    const float dt = 1f / 60f, hold = 1.5f;
    float t = 0f, p = 0f; int frame = 0;
    var want = new System.Collections.Generic.Dictionary<int, string>();
    // Press at frame 12; closes after 1.5 s (frame 102); then a second run released at 60%.
    foreach (var f in new[] { 11, 12, 14, 17, 21, 27, 42, 57, 72, 87, 101, 103, 106, 112, 120, 132, 146 })
        want[f] = "hold" + l + "_f" + f.ToString("000");
    for (frame = 0; frame <= 150; frame++)
    {
        bool pressed = frame >= 12 && frame < 102;
        if (pressed) p += dt / hold;
        if (frame == 102) { p = 0f; ring.OnCompleted(); }
        ring.Tick(dt, frame < 102, pressed, p, 1f);
        if (want.ContainsKey(frame)) shot(want[frame]);
    }
    // Release run: settle, press 54 frames (60%), let go.
    ring.Tick(5f, true, false, 0f, 1f);
    p = 0f;
    for (frame = 0; frame <= 96; frame++)
    {
        bool pressed = frame < 54;
        p = pressed ? p + dt / hold : UnityEngine.Mathf.MoveTowards(p, 0f, dt * 2f);
        ring.Tick(dt, true, pressed, p, 1f);
        if (l == 0 && (frame == 53 || frame == 56 || frame == 60 || frame == 66 || frame == 72 || frame == 84))
            shot("release_f" + frame.ToString("000"));
    }
}
ring.Tick(5f, false, false, 0f, 0f);
text.text = "";

var gaps = new System.Text.StringBuilder();
foreach (var raw in new[] { "按住 F  助力稻草人重回地面", "Hold F  Help the Scarecrow back to the ground", "按住 F  上油", "Hold F  Oil it", "按住 F  伸手够托托", "Hold F  Reach for Toto", "按住 F  抓住托托！", "Hold F  Grab Toto!" })
{
    text.text = YBR.UI.Hud.WithHoldKey(raw);
    text.ForceMeshUpdate();
    var info = text.textInfo;
    int key = -1;
    for (int i = 0; i < info.characterCount; i++)
        if (info.characterInfo[i].elementType == TMPro.TMP_TextElementType.Sprite) key = i;
    var k = info.characterInfo[key];
    float cx = (k.bottomLeft.x + k.topRight.x) * 0.5f, size = UnityEngine.Mathf.Abs(k.topRight.y - k.bottomLeft.y);
    float left = float.NegativeInfinity, right = float.PositiveInfinity;
    for (int i = 0; i < info.characterCount; i++)
    {
        var c = info.characterInfo[i];
        if (i == key || !c.isVisible) continue;
        if (i < key) left = UnityEngine.Mathf.Max(left, c.topRight.x);
        else right = UnityEngine.Mathf.Min(right, c.bottomLeft.x);
    }
    // The ring's stroke runs a little outside its radius; 1.24 is its growth as it closes.
    float rest = size * 0.73f * 1.06f, peak = rest * 1.24f;
    gaps.Append($"{raw} | key {size:0.0} rim rest {rest:0.0} peak {peak:0.0} | left {cx - left:0.0} right {right - cx:0.0} | width {text.preferredWidth:0}\n");
}
text.text = "";
return gaps.ToString();

// ------------------------------------------------ Marker: over the world, edge, behind, near, on backgrounds.
var targets = new System.Collections.Generic.List<UnityEngine.Transform>();
System.Func<string, UnityEngine.Vector3, UnityEngine.Transform> mk = (n, pos) => { var g = new UnityEngine.GameObject(n); g.transform.position = pos; targets.Add(g.transform); return g.transform; };
var player = new UnityEngine.Vector3(0f, 0f, 0f);

// Appearing (t in s after Show).
var tA = mk("a", new UnityEngine.Vector3(2f, 0f, 14f));
var tB = mk("b", new UnityEngine.Vector3(-16f, 0f, 45f));
var tC = mk("c", new UnityEngine.Vector3(60f, 0f, 20f));    // off the right
var tD = mk("d", new UnityEngine.Vector3(-3f, 0f, -40f));   // behind
float now = 100f, step = 1f / 60f;
markers.Step(now, step, cam, player);
markers.Show(tA); markers.Show(tB); markers.Show(tC); markers.Show(tD);
setBg(paintings[0], UnityEngine.Color.white);
var keyFrames = new System.Collections.Generic.HashSet<int> { 0, 3, 6, 12, 24, 40, 90 };
for (int i = 0; i <= 90; i++)
{
    markers.Step(now, step, cam, player);
    if (keyFrames.Contains(i)) shot("mark_appear_f" + i.ToString("000"));
    now += step;
}
// Hold steady: the same layout on every background.
var bgs = new (UnityEngine.Texture tex, UnityEngine.Color col, string name)[]
{
    (paintings[0], UnityEngine.Color.white, "ch1"), (paintings[1], UnityEngine.Color.white, "ch3"), (paintings[2], UnityEngine.Color.white, "ch5"),
    (null, new UnityEngine.Color(0.98f, 0.97f, 0.93f), "cream"), (null, new UnityEngine.Color(0.06f, 0.07f, 0.1f), "night"),
    (null, new UnityEngine.Color(0.45f, 0.72f, 0.95f), "sky"), (null, new UnityEngine.Color(0.32f, 0.6f, 0.3f), "grass"), (null, new UnityEngine.Color(0.86f, 0.72f, 0.3f), "brick"),
};
foreach (var b in bgs)
{
    setBg(b.tex, b.col);
    markers.Step(now, step, cam, player);
    shot("mark_bg_" + b.name);
}
setBg(paintings[0], UnityEngine.Color.white);
// Walking up to A: distance fold-away.
foreach (var d in new[] { 12f, 8f, 5f, 4f, 3.4f, 2.8f, 2.2f })
{
    var pos = tA.position - new UnityEngine.Vector3(0f, 0f, d);
    var camPos = pos + new UnityEngine.Vector3(0f, 3f, -5.5f);
    cam.transform.position = camPos;
    now += step;
    for (int i = 0; i < 2; i++) { markers.Step(now, step, cam, pos); now += step; }
    shot("mark_near_" + d.ToString("0.0"));
}
// Arrival: Hide while on screen.
cam.transform.position = new UnityEngine.Vector3(0f, 3f, -1f);
for (int i = 0; i < 30; i++) { markers.Step(now, step, cam, tA.position - new UnityEngine.Vector3(0f, 0f, 6f)); now += step; }
markers.Hide(tA);
for (int i = 0; i <= 30; i++)
{
    markers.Step(now, step, cam, tA.position - new UnityEngine.Vector3(0f, 0f, 6f));
    if (i == 0 || i == 4 || i == 10 || i == 18 || i == 27) shot("mark_arrive_f" + i.ToString("000"));
    now += step;
}
// Turning the camera: the edge glide (target C swings from on screen, off the edge, behind).
markers.Clear();
for (int i = 0; i < 40; i++) { markers.Step(now, step, cam, player); now += step; }
var tE = mk("e", new UnityEngine.Vector3(0f, 0f, 30f));
cam.transform.position = new UnityEngine.Vector3(0f, 3f, -6f);
cam.transform.rotation = UnityEngine.Quaternion.Euler(14f, 0f, 0f);
markers.Show(tE);
for (int i = 0; i < 30; i++) { markers.Step(now, step, cam, player); now += step; }
for (int i = 0; i <= 120; i++)
{
    cam.transform.rotation = UnityEngine.Quaternion.Euler(14f, i * 1.5f, 0f);
    markers.Step(now, step, cam, player);
    if (i % 15 == 0) shot("mark_turn_y" + (i * 3 / 2).ToString("000"));
    now += step;
}

UnityEngine.Object.DestroyImmediate(rt);
cam.targetTexture = null;
UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
return "shots done";
