// Showreel capture library, pasted ahead of each shot by run.py. Local functions only (eval runs as a method body).
if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
if (UnityEngine.Screen.width != 1920 && !UnityEditor.EditorApplication.isPaused || UnityEngine.Screen.height != 1080 && !UnityEditor.EditorApplication.isPaused) return "wrong size " + UnityEngine.Screen.width + "x" + UnityEngine.Screen.height;
var inputSettings = UnityEngine.InputSystem.InputSystem.settings;
inputSettings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
inputSettings.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
var kb = UnityEngine.InputSystem.Keyboard.current;
UnityEngine.InputSystem.InputSystem.EnableDevice(kb);
var host = new UnityEngine.GameObject("ShowreelHost").AddComponent<UnityEngine.UI.LayoutElement>();
UnityEngine.Object.DontDestroyOnLoad(host.gameObject);
var capRt = new UnityEngine.RenderTexture(1920, 1080, 0, UnityEngine.RenderTextureFormat.ARGB32);
var capTex = new UnityEngine.Texture2D(1920, 1080, UnityEngine.TextureFormat.RGB24, false);
var end = new UnityEngine.WaitForEndOfFrame();
var root = @"D:\GameDev\_trailer\frames\";
void Keys(params UnityEngine.InputSystem.Key[] keys) => UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(keys));
// Call right after `yield return end`. The back buffer comes out upside down; assembly flips it.
void Grab(string shot, int f)
{
    var dir = root + shot; System.IO.Directory.CreateDirectory(dir);
    UnityEngine.ScreenCapture.CaptureScreenshotIntoRenderTexture(capRt);
    var prev = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = capRt;
    capTex.ReadPixels(new UnityEngine.Rect(0, 0, 1920, 1080), 0, 0, false);
    UnityEngine.RenderTexture.active = prev;
    System.IO.File.WriteAllBytes(dir + "/" + f.ToString("D5") + ".png", UnityEngine.ImageConversion.EncodeToPNG(capTex));
}
void Halt()
{
    foreach (var b in UnityEngine.Object.FindObjectsByType<UnityEngine.MonoBehaviour>(UnityEngine.FindObjectsSortMode.None))
        if (b.enabled && b.GetType().Name != "AudioDirector" && b.GetType().Name.EndsWith("Director")) { b.StopAllCoroutines(); b.enabled = false; }
}
void HudVisible(bool on)
{
    foreach (var c in UnityEngine.Object.FindObjectsByType<UnityEngine.Canvas>(UnityEngine.FindObjectsSortMode.None)) if (c.isRootCanvas) c.enabled = on;
}
UnityEngine.Camera TakeCamera(float fov)
{
    var cam = UnityEngine.Camera.main;
    var brain = cam.GetComponent<Unity.Cinemachine.CinemachineBrain>(); if (brain != null) brain.enabled = false;
    cam.fieldOfView = fov; return cam;
}
void Finish(string note)
{
    Keys();
    UnityEngine.Time.captureFramerate = 0;
    capRt.Release();
    System.IO.File.WriteAllText(root + "status.txt", note);
    UnityEngine.Object.Destroy(host.gameObject);
}
float Ease(float t) { t = UnityEngine.Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
var plr = UnityEngine.Object.FindAnyObjectByType<YBR.Gameplay.PlayerController>();
var look = UnityEngine.Object.FindAnyObjectByType<YBR.Gameplay.CameraLookDriver>();
var vcam = look != null ? look.GetComponent<Unity.Cinemachine.CinemachineCamera>() : null;
if (vcam == null) vcam = UnityEngine.Object.FindAnyObjectByType<Unity.Cinemachine.CinemachineCamera>();
var grade = UnityEngine.Object.FindAnyObjectByType<YBR.Gameplay.ColorGrade>();
void Dress()
{
    var pl = plr.transform; var ks = pl.Find("Body"); var oz = pl.Find("BodyOz");
    if (oz != null && !oz.gameObject.activeSelf) { ks.gameObject.SetActive(false); oz.gameObject.SetActive(true); pl.GetComponent<YBR.Gameplay.HumanoidAnimator>().Configure(oz.GetComponent<UnityEngine.Animator>()); }
    grade.SetSaturation(YBR.Narrative.Ch1DoorLight.k_OzSaturation);
    plr.InputEnabled = true;
}
void Place(UnityEngine.Transform who, UnityEngine.Vector3 at, float yaw)
{
    var c = who.GetComponent<UnityEngine.CharacterController>(); if (c != null) c.enabled = false;
    var a = who.GetComponent<UnityEngine.AI.NavMeshAgent>();
    if (a != null && a.enabled) a.Warp(at); else who.position = at;
    who.rotation = UnityEngine.Quaternion.Euler(0f, yaw, 0f);
    if (c != null) c.enabled = true;
}
YBR.Gameplay.RoadPath RoadOf(int chapter, float minLen)
{
    foreach (var r in YBR.Gameplay.RoadPath.All) if (r.name == "YellowBrickRoad" && YBR.WorldMap.ChunkRoot.Of(r)?.Chapter == chapter && r.Length >= minLen) return r;
    return null;
}
float Heading(UnityEngine.Vector3 v) => UnityEngine.Mathf.Atan2(v.x, v.z) * UnityEngine.Mathf.Rad2Deg;
void Pitch(float degrees)
{
    var o = vcam.GetComponent<Unity.Cinemachine.CinemachineOrbitalFollow>();
    var v = o.VerticalAxis; v.Value = degrees; o.VerticalAxis = v;
}
// A camera move between two poses, the softest curve, never parked: t runs 0..1 with an eased start and a gentle end.
void Pose(UnityEngine.Camera cam, UnityEngine.Vector3 e0, UnityEngine.Vector3 a0, UnityEngine.Vector3 e1, UnityEngine.Vector3 a1, float t)
{
    cam.transform.position = UnityEngine.Vector3.Lerp(e0, e1, t);
    cam.transform.rotation = UnityEngine.Quaternion.LookRotation(UnityEngine.Vector3.Lerp(a0, a1, t) - cam.transform.position, UnityEngine.Vector3.up);
}
// Yields a shot's still frames: every `every`-th frame while previewing, all of them for real.
bool Keep(int f, int every) => every <= 1 || f % every == 0;
