// N-5: the plain way-marker and the jewel-less hold ring, fixed-time stills in an empty edit-mode scene (no Play). About 34 synchronous ReadPixels.
for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
{
    var open = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
    if (open.isDirty) return "stopped: unsaved " + open.path;
}
var outDir = "D:/GameDev/_wip/uimotion/shots2/";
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

var bgGo = new UnityEngine.GameObject("Bg", typeof(UnityEngine.RectTransform));
bgGo.transform.SetParent(root, false);
var bgRect = (UnityEngine.RectTransform)bgGo.transform;
bgRect.anchorMin = UnityEngine.Vector2.zero; bgRect.anchorMax = UnityEngine.Vector2.one; bgRect.offsetMin = bgRect.offsetMax = UnityEngine.Vector2.zero;
var bg = bgGo.AddComponent<UnityEngine.UI.RawImage>();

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

var markerGo = new UnityEngine.GameObject("Markers", typeof(UnityEngine.RectTransform));
markerGo.transform.SetParent(root, false);
var markerRect = (UnityEngine.RectTransform)markerGo.transform;
markerRect.anchorMin = UnityEngine.Vector2.zero; markerRect.anchorMax = UnityEngine.Vector2.one; markerRect.offsetMin = markerRect.offsetMax = UnityEngine.Vector2.zero;
var markers = markerGo.AddComponent<YBR.UI.ObjectiveMarkers>();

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
System.Action<UnityEngine.Texture, UnityEngine.Color> setBg = (t, c) => { bg.texture = t; bg.color = c; };

// ---- Hold ring: idle, press, mid, late, closing.
text.text = "按住<space=0.7em><sprite name=\"KeyF\"><space=0.7em>伸手够托托";
text.ForceMeshUpdate();
ring.FindKey();
setBg(paintings[0], UnityEngine.Color.white);
{
    const float dt = 1f / 60f, hold = 1.5f;
    float p = 0f;
    var want = new System.Collections.Generic.HashSet<int> { 11, 13, 27, 72, 101, 106, 118 };
    for (int frame = 0; frame <= 120; frame++)
    {
        bool pressed = frame >= 12 && frame < 102;
        if (pressed) p += dt / hold;
        if (frame == 102) { p = 0f; ring.OnCompleted(); }
        ring.Tick(dt, frame < 102, pressed, p, 1f);
        if (want.Contains(frame)) shot("hold_f" + frame.ToString("000"));
    }
}
ring.Tick(5f, false, false, 0f, 0f);
text.text = "";

// ---- Marker. Player at the origin; on screen near, on screen far, off to the right, behind.
System.Func<string, UnityEngine.Vector3, UnityEngine.Transform> mk = (n, pos) => { var g = new UnityEngine.GameObject(n); g.transform.position = pos; return g.transform; };
var tA = mk("a", new UnityEngine.Vector3(2f, 0f, 14f));
var tB = mk("b", new UnityEngine.Vector3(-16f, 0f, 45f));
var tC = mk("c", new UnityEngine.Vector3(60f, 0f, 20f));
var tD = mk("d", new UnityEngine.Vector3(-3f, 0f, -40f));
var player = UnityEngine.Vector3.zero;
float now = 100f, step = 1f / 60f;
markers.Step(now, step, cam, player);
markers.Show(tA); markers.Show(tB); markers.Show(tC); markers.Show(tD);
for (int i = 0; i <= 30; i++)
{
    markers.Step(now, step, cam, player);
    if (i == 0 || i == 6 || i == 15) { setBg(paintings[0], UnityEngine.Color.white); shot("fadein_f" + i.ToString("000")); }
    now += step;
}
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
    shot("bg_" + b.name);
}
// Walking up: fades out from 4.5 m to 2.5 m.
setBg(paintings[0], UnityEngine.Color.white);
foreach (var d in new[] { 8f, 4.5f, 3.5f, 3f, 2.5f })
{
    var pos = tA.position - new UnityEngine.Vector3(0f, 0f, d);
    cam.transform.position = pos + new UnityEngine.Vector3(0f, 3f, -5.5f);
    for (int i = 0; i < 2; i++) { markers.Step(now, step, cam, pos); now += step; }
    shot("near_" + d.ToString("0.0"));
}
// Finished: fades out.
cam.transform.position = new UnityEngine.Vector3(0f, 3f, -6f);
for (int i = 0; i < 12; i++) { markers.Step(now, step, cam, player); now += step; }
markers.Hide(tA);
for (int i = 0; i <= 12; i++)
{
    markers.Step(now, step, cam, player);
    if (i == 0 || i == 6) shot("fadeout_f" + i.ToString("000"));
    now += step;
}
// Turning right: on screen, along the edge, behind.
markers.Clear();
for (int i = 0; i < 30; i++) { markers.Step(now, step, cam, player); now += step; }
var tE = mk("e", new UnityEngine.Vector3(0f, 0f, 30f));
markers.Show(tE);
for (int i = 0; i < 30; i++) { markers.Step(now, step, cam, player); now += step; }
for (int i = 0; i <= 120; i++)
{
    cam.transform.rotation = UnityEngine.Quaternion.Euler(14f, i * 1.5f, 0f);
    markers.Step(now, step, cam, player);
    if (i % 30 == 0) shot("turn_y" + (i * 3 / 2).ToString("000"));
    now += step;
}

cam.targetTexture = null;
UnityEngine.Object.DestroyImmediate(rt);
UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
return "shots done";
