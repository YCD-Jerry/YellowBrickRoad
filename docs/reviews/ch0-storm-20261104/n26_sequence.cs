// N-26 to N-29: the weather's 40 seconds at fixed times with the brightness of each second; the bottom of the pit read pixel by pixel through the whole post stack;
// the great shot from its fixed place; the ground it leaves. Scene not saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var folder = "D:/GameDev/YellowBrickRoad/docs/reviews/ch0-storm-20261104";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch0Director>();
var so = new UnityEditor.SerializedObject(director);
T Get<T>(string n) where T : UnityEngine.Object => (T)so.FindProperty(n).objectReferenceValue;
foreach (var sk in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) sk.forceMatrixRecalculationPerRender = true;
var main = UnityEngine.Camera.main;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.nearClipPlane = 0.03f; cam.farClipPlane = 1000f; cam.fieldOfView = 50f;
var grade = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.ColorGrade>();
typeof(YBR.Gameplay.ColorGrade).GetMethod("Awake", flags).Invoke(grade, null);
var wind = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.WindController>();
typeof(YBR.Gameplay.WindController).GetMethod("Awake", flags).Invoke(wind, null);
var gloom = typeof(YBR.Gameplay.WindController).GetField("m_Gloom", flags);
var apply = typeof(YBR.Gameplay.WindController).GetMethod("Apply", flags);
const int W = 480, H = 270, Cols = 6, Rows = 5;
var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var sheet = new UnityEngine.Texture2D(W * Cols, H * Rows, UnityEngine.TextureFormat.RGB24, false);
UnityEngine.Color32[] Frame()
{
    cam.targetTexture = rt; cam.Render(); cam.Render(); UnityEngine.RenderTexture.active = rt;
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    return tex.GetPixels32();
}
void Put(int r, int c) { sheet.SetPixels(c * W, (Rows - 1 - r) * H, W, H, tex.GetPixels()); }
void Look(UnityEngine.Vector3 from, UnityEngine.Vector3 to) { go.transform.position = from; go.transform.LookAt(to); }
var log = new System.Text.StringBuilder();

// Rows 0-1: the weather at 0, 8, 16 ... seconds, a yard view and a look at the sun's side. Then its brightness each second for jumps.
void Weather(float seconds) { gloom.SetValue(wind, seconds / 40f); wind.SetImmediate(0.45f); gloom.SetValue(wind, seconds / 40f); apply.Invoke(wind, null); }
var yard = (new UnityEngine.Vector3(-6.5f, 1.5f, -11f), new UnityEngine.Vector3(0.5f, 2.6f, 0f));
var sunDir = -UnityEngine.RenderSettings.sun.transform.forward;
var sunFrom = new UnityEngine.Vector3(-2f, 1.2f, -9f);
for (int c = 0; c < Cols; c++)
{
    float seconds = c * 8f;
    Weather(seconds);
    Look(yard.Item1, yard.Item2); Frame(); Put(0, c);
    Look(sunFrom, sunFrom + sunDir * 50f + UnityEngine.Vector3.up * 3f); Frame(); Put(1, c);
}
var line = new System.Text.StringBuilder();
float previous = -1f, biggest = 0f, biggestAt = 0f;
Look(yard.Item1, yard.Item2);
for (int second = 0; second <= 40; second++)
{
    Weather(second);
    var px = Frame(); float sum = 0f;
    for (int i = 0; i < px.Length; i += 7) sum += (px[i].r + px[i].g + px[i].b) / 3f;
    sum /= px.Length / 7f;
    if (previous >= 0f && System.Math.Abs(sum - previous) > biggest) { biggest = System.Math.Abs(sum - previous); biggestAt = second; }
    previous = sum;
    if (second % 4 == 0) line.Append($"{second}s:{sum:0} ");
}
log.AppendLine($"weather brightness (0-255): {line}; biggest step in one second {biggest:0.0} at {biggestAt}s");
// The full storm's saturation, sky only, to show it is not gray.
Weather(40f);
Look(new UnityEngine.Vector3(-4f, 1.4f, -8f), new UnityEngine.Vector3(-4f, 30f, 14f));
{
    var px = Frame(); float r = 0f, g = 0f, b = 0f, s = 0f;
    foreach (var p in px) { r += p.r; g += p.g; b += p.b; float mx = System.Math.Max(p.r, System.Math.Max(p.g, p.b)), mn = System.Math.Min(p.r, System.Math.Min(p.g, p.b)); s += mx > 0f ? (mx - mn) / mx : 0f; }
    log.AppendLine($"full storm sky mean RGB {r / px.Length:0}/{g / px.Length:0}/{b / px.Length:0}, mean saturation {s / px.Length:0.00}");
}

// Row 2: the pit on the ground, the lid up, and in the air, with Toto on the ladder; read the black.
foreach (var shell in UnityEngine.Object.FindObjectsByType<UnityEngine.MeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) if (shell.name == "HouseExterior") shell.enabled = false;
var hole = Get<UnityEngine.Transform>("m_TrapdoorHole"); var lid = Get<UnityEngine.Transform>("m_TrapdoorLid"); var ladder = Get<UnityEngine.Transform>("m_CellarLadder");
lid.localRotation = UnityEngine.Quaternion.Euler(so.FindProperty("m_LidOpenAngle").floatValue, 0f, 0f);
ladder.position += ladder.up * YBR.Narrative.Ch0Director.LadderTuck;
Get<UnityEngine.Transform>("m_Em").gameObject.SetActive(false);
void ReadPit(string label)
{
    // The pixels inside the opening, darkest half: the ladder is in there too.
    var px = Frame(); var all = new System.Collections.Generic.List<int>();
    int worst = 0; long sumR = 0, sumG = 0, sumB = 0, count = 0;
    for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
    {
        var p = px[y * W + x];
        all.Add(p.r + p.g + p.b);
    }
    all.Sort();
    int cutoff = all[all.Count / 12];
    for (int i = 0; i < px.Length; i++) if (px[i].r + px[i].g + px[i].b <= cutoff) { sumR += px[i].r; sumG += px[i].g; sumB += px[i].b; count++; worst = System.Math.Max(worst, System.Math.Max(px[i].r, System.Math.Max(px[i].g, px[i].b))); }
    var mid = px[(H / 2 - 12) * W + W / 2];
    log.AppendLine($"{label}: pixel below the middle {mid.r}/{mid.g}/{mid.b}");
    log.AppendLine($"{label}: darkest 1/12 of the frame ({count} px) mean RGB {(float)sumR / count:0.00}/{(float)sumG / count:0.00}/{(float)sumB / count:0.00}, max channel {worst}");
}
Weather(40f);
Look(hole.position + new UnityEngine.Vector3(-1.0f, 1.4f, -1.25f), hole.position + UnityEngine.Vector3.down * 0.4f);
Frame(); Put(2, 0);
Look(hole.position + new UnityEngine.Vector3(0.05f, 2.1f, -0.45f), hole.position + UnityEngine.Vector3.down * 2f);
ReadPit("pit on the ground, from above"); Put(2, 1);
var kansas = Get<UnityEngine.GameObject>("m_KansasRoot"); var flight = Get<UnityEngine.GameObject>("m_FlightRoot");
kansas.SetActive(false); flight.SetActive(true);
wind.SetCloudBase(300f); wind.SetImmediate(0.9f);
var fl = Get<UnityEngine.Transform>("m_FlightLadder"); var fhole = Get<UnityEngine.Transform>("m_FlightTrapdoorHole");
var ca = Get<YBR.Gameplay.CompanionAnimator>("m_TotoAnim"); var ta = (UnityEngine.Animator)new UnityEditor.SerializedObject(ca).FindProperty("m_Animator").objectReferenceValue;
var cling = Get<YBR.Gameplay.LadderCling>("m_TotoCling"); var toto = ca.transform;
var agent = toto.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (agent != null) agent.enabled = false;
Look(fhole.position + new UnityEngine.Vector3(0.05f, 2.1f, -0.45f), fhole.position + UnityEngine.Vector3.down * 2f);
ReadPit("pit in the air, no Toto"); Put(2, 2);
YBR.Narrative.Ch0Director.TotoOnLadder(fl, out var rung, out var root, out var hanging);
toto.SetPositionAndRotation(root, hanging);
cling.Grip(rung, fl.right, -fl.up, 0f);
ta.Rebind(); ta.Update(0f); ta.SetFloat("Speed", 5.6f); ta.SetFloat("AnimSpeed", 2.6f);
for (int i = 0; i < 20; i++) ta.Update(1f / 30f);
cling.Apply();
Look(fhole.position + new UnityEngine.Vector3(-0.95f, 0.85f, -0.75f), rung + UnityEngine.Vector3.down * 0.25f);
Frame(); Put(2, 3);
Look(fhole.position + new UnityEngine.Vector3(0.4f, 1.1f, -1.1f), fhole.position + UnityEngine.Vector3.down * 0.5f);
Frame(); Put(2, 4);
Look(fhole.position + new UnityEngine.Vector3(0.05f, 1.2f, -0.35f), fhole.position + UnityEngine.Vector3.down * 2f);
Frame(); Put(2, 5);

// Rows 3-4: the great shot, from its fixed place; then from under the house, and the ground it left.
foreach (var shell in UnityEngine.Object.FindObjectsByType<UnityEngine.MeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) if (shell.name == "HouseExterior") shell.enabled = true;
kansas.SetActive(true); flight.SetActive(false);
wind.SetCloudBase(0f); wind.SetImmediate(1f);
foreach (var h in new UnityEngine.GameObject[] { toto.gameObject, ((UnityEngine.Component)so.FindProperty("m_Player").objectReferenceValue).gameObject }) h.SetActive(false);
var cut = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.TornadoCutscene>();
var cs = new UnityEditor.SerializedObject(cut);
var funnel = (UnityEngine.ParticleSystem)cs.FindProperty("m_Funnel").objectReferenceValue;
var vcamGo = (UnityEngine.GameObject)cs.FindProperty("m_Camera").objectReferenceValue;
var hide = cs.FindProperty("m_HideDuring"); for (int i = 0; i < hide.arraySize; i++) if (hide.GetArrayElementAtIndex(i).objectReferenceValue is UnityEngine.GameObject g) g.SetActive(false);
vcamGo.SetActive(true);
cut.Prepare();
var times = new[] { 1f, 3.5f, 5f, 7f, 9f, 11f, 12.5f, 14f, 15.5f, 17f };
float now = 0f; const float dt = 1f / 15f; var none = UnityEngine.Vector2.zero;
for (int c = 0; c < times.Length; c++)
{
    while (now < times[c]) { now += dt; cut.Pose(now, none); funnel.Simulate(dt, true, false, false); }
    cut.Pose(times[c], none);
    go.transform.SetPositionAndRotation(vcamGo.transform.position, vcamGo.transform.rotation);
    cam.fieldOfView = cut.FieldOfView;
    Frame(); Put(3 + c / 6, c % 6);
    if (c == 0 || c == times.Length - 1) log.AppendLine($"shot t{times[c]:0.0}: camera {go.transform.position} fov {cam.fieldOfView:0}");
}
// Close under the house at about 7 s, and the place it stood.
var house = (UnityEngine.Transform)cs.FindProperty("m_House").objectReferenceValue;
cut.Pose(7f, none);
Look(house.position + new UnityEngine.Vector3(-6f, -3f, -6f), house.position + UnityEngine.Vector3.up * 0.3f); cam.fieldOfView = 50f;
Frame(); Put(4, 4);
Look(new UnityEngine.Vector3(-8f, 3f, -9f), new UnityEngine.Vector3(0.3f, 0f, 0f));
Frame(); Put(4, 5);
System.IO.File.WriteAllBytes($"{folder}/n26_29.jpg", UnityEngine.ImageConversion.EncodeToJPG(sheet, 88));
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return log.ToString();
