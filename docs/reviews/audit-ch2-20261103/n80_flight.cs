// N-80: fixed-time samples of a crow's flight, as CrowFlight.Sample gives them. n80_close.png: one crow followed close, from the side,
// at set times from the perch on. n80_road.png: all three seen from the road, where she stands when they go. n80_beat.png: one
// wingbeat in eight steps. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string Scene = "Assets/_Project/Scenes/Ch2_Scarecrow.unity";
const string Out = "D:/GameDev/YellowBrickRoad/docs/reviews/audit-ch2-20261103/";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
var flights = UnityEngine.Object.FindObjectsByType<YBR.Gameplay.CrowFlight>(UnityEngine.FindObjectsSortMode.None);
System.Array.Sort(flights, (a, b) => string.CompareOrdinal(a.transform.position.x.ToString("F3"), b.transform.position.x.ToString("F3")));
if (flights.Length != 3) return "crows with CrowFlight: " + flights.Length;
var mark = UnityEngine.GameObject.Find("CrowFlight").transform.position;
var plans = new YBR.Gameplay.CrowFlight.Plan[3];
var said = "";
for (int i = 0; i < 3; i++)
{
    var skin = flights[i].GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>();
    skin.forceMatrixRecalculationPerRender = true;
    flights[i].transform.SetParent(null, true);
    var from = flights[i].transform.position;
    plans[i] = flights[i].PlanTo(from + (mark - from) * 1.7f, 1f - i, i * 0.9f);
    said += "crow " + i + " from " + from.ToString("F2") + " scale " + flights[i].transform.lossyScale.y.ToString("F2") + " seconds " + plans[i].Seconds.ToString("F2") + " length " + (plans[i].To - from).magnitude.ToString("F1") + "\n";
}
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.farClipPlane = 600f;
int W = 480, H = 300; var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
void Sheet(string name, int across, int count, System.Action<int> pose)
{
    int down = (count + across - 1) / across;
    var sheet = new UnityEngine.Texture2D(W * across, H * down, UnityEngine.TextureFormat.RGB24, false);
    for (int n = 0; n < count; n++)
    {
        pose(n);
        cam.targetTexture = rt; cam.Render(); cam.Render();
        UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
        sheet.SetPixels(W * (n % across), H * (down - 1 - n / across), W, H, tex.GetPixels());
    }
    sheet.Apply(); System.IO.File.WriteAllBytes(Out + name, sheet.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(sheet);
}
void Follow(YBR.Gameplay.CrowFlight f, YBR.Gameplay.CrowFlight.Plan p, float t, UnityEngine.Vector3 from)
{
    f.Apply(YBR.Gameplay.CrowFlight.Sample(p, t));
    var at = f.transform.position + UnityEngine.Vector3.up * 0.25f;
    go.transform.position = at + from; go.transform.LookAt(at);
}
// Close, from the side and a little ahead.
cam.fieldOfView = 32f;
var times = new[] { 0f, 0.08f, 0.16f, 0.26f, 0.38f, 0.52f, 0.7f, 0.95f, 1.3f, 1.8f, 2.6f, 4.2f };
var side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, (plans[0].To - plans[0].From).normalized);
Sheet("n80_close.png", 4, times.Length, n => Follow(flights[0], plans[0], times[n], side * 3f + (plans[0].To - plans[0].From).normalized * 1.1f + UnityEngine.Vector3.up * 0.5f));
// One wingbeat, quarter view from behind and above, once under way.
float cycle = 1f / 3.4f;
var behind = -(plans[0].To - plans[0].From).normalized;
Sheet("n80_beat.png", 4, 8, n => Follow(flights[0], plans[0], 2f + n * cycle / 8f, behind * 2.4f + side * 1.3f + UnityEngine.Vector3.up * 0.9f));
// From the road: she has come within 11 m of the Scarecrow; a player's height and a wide lens.
var eye = new UnityEngine.Vector3(1.5f, 3f, -6f);
cam.fieldOfView = 50f;
var road = new[] { 0.2f, 0.7f, 1.3f, 2.2f, 3.5f, 5f, 7f, 9f, 11f };
Sheet("n80_road.png", 3, road.Length, n =>
{
    var centre = UnityEngine.Vector3.zero;
    for (int i = 0; i < 3; i++) { flights[i].Apply(YBR.Gameplay.CrowFlight.Sample(plans[i], UnityEngine.Mathf.Max(road[n] - 0.35f * i, 0f))); centre += flights[i].transform.position / 3f; }
    go.transform.position = eye; go.transform.LookAt(centre);
    said += "t=" + road[n] + " centre " + centre.ToString("F1") + " dist " + UnityEngine.Vector3.Distance(eye, centre).ToString("F1") + "\n";
});
// The numbers: speed never jumps (no hop) and height never falls, whatever the frame rate.
float worst = 0f, drop = 0f, last = 0f, lastY = plans[0].From.y;
for (float t = 0.02f; t < plans[0].Seconds; t += 0.02f)
{
    var a = YBR.Gameplay.CrowFlight.Sample(plans[0], t - 0.02f).Position; var b = YBR.Gameplay.CrowFlight.Sample(plans[0], t).Position;
    float v = (b - a).magnitude / 0.02f;
    if (t > 0.3f) worst = UnityEngine.Mathf.Max(worst, UnityEngine.Mathf.Abs(v - last));
    last = v; drop = UnityEngine.Mathf.Max(drop, lastY - b.y); lastY = b.y;
}
said += "biggest speed change in 0.02 s after take-off " + worst.ToString("F2") + " m/s; biggest fall in 0.02 s " + drop.ToString("F3") + " m";
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
return said;
