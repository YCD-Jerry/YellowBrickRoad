// N-24: Em going down the ladder, Toto on it in the air, and the great shot, sampled at fixed times with skins forced to recalculate. Scene not saved.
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
data.renderPostProcessing = true; cam.nearClipPlane = 0.03f; cam.farClipPlane = 1000f; cam.fieldOfView = 42f;
var grade = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.ColorGrade>();
typeof(YBR.Gameplay.ColorGrade).GetMethod("Awake", flags).Invoke(grade, null);
var wind = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.WindController>();
typeof(YBR.Gameplay.WindController).GetMethod("Awake", flags).Invoke(wind, null);
const int W = 560, H = 400, Cols = 6, Rows = 5;
var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var sheet = new UnityEngine.Texture2D(W * Cols, H * Rows, UnityEngine.TextureFormat.RGB24, false);
void Grab(int r, int c)
{
    cam.targetTexture = rt; cam.Render(); cam.Render(); UnityEngine.RenderTexture.active = rt;
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    sheet.SetPixels(c * W, (Rows - 1 - r) * H, W, H, tex.GetPixels());
}
void Look(UnityEngine.Vector3 from, UnityEngine.Vector3 to) { go.transform.position = from; go.transform.LookAt(to); }
var log = new System.Text.StringBuilder();

foreach (var shell in UnityEngine.Object.FindObjectsByType<UnityEngine.MeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) if (shell.name == "HouseExterior") shell.enabled = false;
// Row 0-1: Em. The house's walls and roof hidden so the camera can stand anywhere; a look across the hole and one from inside the shaft.
wind.SetImmediate(0.7f);
var em = Get<UnityEngine.Transform>("m_Em"); var ea = Get<UnityEngine.Animator>("m_EmAnimator");
var hole = Get<UnityEngine.Transform>("m_TrapdoorHole"); var lid = Get<UnityEngine.Transform>("m_TrapdoorLid"); var ladder = Get<UnityEngine.Transform>("m_CellarLadder");
lid.localRotation = UnityEngine.Quaternion.Euler(so.FindProperty("m_LidOpenAngle").floatValue, 0f, 0f);
ladder.position += ladder.up * YBR.Narrative.Ch0Director.LadderTuck;
var away = UnityEngine.Vector3.ProjectOnPlane(hole.position - lid.position, UnityEngine.Vector3.up).normalized;
var top = YBR.Narrative.Ch0Director.EmOnLadder(hole.position, away);
em.rotation = UnityEngine.Quaternion.LookRotation(-away) * UnityEngine.Quaternion.Euler(-YBR.Narrative.Ch0Director.EmClimbLean, 0f, 0f);
var work = go.AddComponent<UnityEngine.Light>(); work.type = UnityEngine.LightType.Point; work.range = 6f; work.intensity = 3f; work.color = new UnityEngine.Color(1f, 0.95f, 0.85f);
ea.Rebind(); ea.Play("ClimbDown", 0, 0f);
var phases = new[] { 0f, 0.3f, 0.6f, 1.0f, 1.5f, 2.2f };
var side = new UnityEngine.Vector3(0.55f, -0.8f, -0.5f);
cam.fieldOfView = 75f;
for (int c = 0; c < phases.Length; c++)
{
    float p = phases[c];
    ea.SetFloat("ClimbTime", 1f - UnityEngine.Mathf.Repeat(p, 1f));
    ea.Update(0.02f);
    em.position = top + UnityEngine.Vector3.down * (YBR.Narrative.Ch0Director.EmClimbStep * UnityEngine.Mathf.Floor(p));
    Look(hole.position + side, hole.position + new UnityEngine.Vector3(-0.1f, -0.45f, 0.3f));
    Grab(0, c);
    // Through a cut-away: a low camera in the room, looking across at her hands on the rungs.
    var lh = ea.GetBoneTransform(UnityEngine.HumanBodyBones.LeftHand); var rh = ea.GetBoneTransform(UnityEngine.HumanBodyBones.RightHand);
    var lf = ea.GetBoneTransform(UnityEngine.HumanBodyBones.LeftFoot); var rf = ea.GetBoneTransform(UnityEngine.HumanBodyBones.RightFoot);
    var l = ladder.InverseTransformPoint(lh.position); var r = ladder.InverseTransformPoint(rh.position); var fl = ladder.InverseTransformPoint(lf.position); var fr = ladder.InverseTransformPoint(rf.position);
    log.AppendLine($"em p{p:0.0} ladder-space: LH x{l.x:0.00} y{l.y:0.00} z{l.z:0.00} RH x{r.x:0.00} y{r.y:0.00} z{r.z:0.00} LF y{fl.y:0.00} z{fl.z:0.00} RF y{fr.y:0.00} z{fr.z:0.00}");
    foreach (var ren in UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.TornadoCutscene>() != null ? new UnityEngine.Renderer[0] : new UnityEngine.Renderer[0]) { }
}
// Row 1: the same from straight above the free edge, down into the shaft, walls on.
for (int c = 0; c < phases.Length; c++)
{
    float p = phases[c] * 2.2f;
    ea.SetFloat("ClimbTime", 1f - UnityEngine.Mathf.Repeat(p, 1f));
    ea.Update(0.02f);
    em.position = top + UnityEngine.Vector3.down * (YBR.Narrative.Ch0Director.EmClimbStep * UnityEngine.Mathf.Floor(p));
    cam.fieldOfView = 42f;
    Look(hole.position + new UnityEngine.Vector3(0.1f, 1.7f, -1.25f), hole.position + UnityEngine.Vector3.down * 0.6f);
    Grab(1, c);
}
em.gameObject.SetActive(false);

// Row 2-3: Toto in the air, from Dorothy's height at the hole, and close.
var kansas = Get<UnityEngine.GameObject>("m_KansasRoot"); var flight = Get<UnityEngine.GameObject>("m_FlightRoot");
kansas.SetActive(false); flight.SetActive(true);
wind.SetCloudBase(300f); wind.SetImmediate(0.9f);
var fl2 = Get<UnityEngine.Transform>("m_FlightLadder"); var fhole = Get<UnityEngine.Transform>("m_FlightTrapdoorHole");
var ca = Get<YBR.Gameplay.CompanionAnimator>("m_TotoAnim"); var ta = (UnityEngine.Animator)new UnityEditor.SerializedObject(ca).FindProperty("m_Animator").objectReferenceValue;
var cling = Get<YBR.Gameplay.LadderCling>("m_TotoCling");
var toto = ca.transform;
var agent = toto.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (agent != null) agent.enabled = false;
YBR.Narrative.Ch0Director.TotoOnLadder(fl2, out var rung, out var root, out var hanging);
toto.SetPositionAndRotation(root, hanging);
cling.Grip(rung, fl2.right, -fl2.up, 0f);
ta.Rebind(); ta.Update(0f); ta.SetFloat("Speed", 5.6f); ta.SetFloat("AnimSpeed", 2.6f);
for (int i = 0; i < 20; i++) ta.Update(1f / 30f);
for (int c = 0; c < Cols; c++)
{
    for (int i = 0; i < 2; i++) ta.Update(1f / 30f);
    cling.Apply();
    Look(fhole.position + new UnityEngine.Vector3(-0.95f, 0.85f, -0.75f), rung + UnityEngine.Vector3.down * 0.1f);
    Grab(2, c);
    var pl = cling.GetType().GetField("m_PawL", flags).GetValue(cling) as UnityEngine.Transform;
    if (c == 0) log.AppendLine($"toto root {toto.position} rung {rung} pawL dist {UnityEngine.Vector3.Distance(pl.position, rung - fl2.right * 0.075f):0.000}");
}
work.intensity = 0.8f;
var close = new[] { new UnityEngine.Vector3(-0.55f, 0.05f, -0.1f), new UnityEngine.Vector3(0.55f, 0.15f, 0.0f), new UnityEngine.Vector3(0.05f, 0.75f, -0.55f), new UnityEngine.Vector3(-0.3f, -0.55f, -0.35f), new UnityEngine.Vector3(0.45f, -0.4f, -0.45f), new UnityEngine.Vector3(0.1f, 2.1f, -0.75f) };
for (int c = 0; c < close.Length; c++)
{
    cling.Apply();
    Look(rung + close[c], c == 5 ? fhole.position + UnityEngine.Vector3.down * 2.5f : rung + UnityEngine.Vector3.down * 0.15f + UnityEngine.Vector3.back * 0.12f);
    Grab(3, c);
}

foreach (var shell in UnityEngine.Object.FindObjectsByType<UnityEngine.MeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) if (shell.name == "HouseExterior") shell.enabled = true;
// Row 4: the great shot.
work.enabled = false;
kansas.SetActive(true); flight.SetActive(false); em.gameObject.SetActive(false);
wind.SetCloudBase(0f); wind.SetImmediate(1f);
foreach (var h in new UnityEngine.GameObject[] { Get<YBR.Gameplay.CompanionFollower>("m_Toto").gameObject, ((UnityEngine.Component)so.FindProperty("m_Player").objectReferenceValue).gameObject }) h.SetActive(false);
var cut = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.TornadoCutscene>();
var cs = new UnityEditor.SerializedObject(cut);
var funnel = (UnityEngine.ParticleSystem)cs.FindProperty("m_Funnel").objectReferenceValue;
var vcamGo = (UnityEngine.GameObject)cs.FindProperty("m_Camera").objectReferenceValue;
var hide = cs.FindProperty("m_HideDuring"); for (int i = 0; i < hide.arraySize; i++) if (hide.GetArrayElementAtIndex(i).objectReferenceValue is UnityEngine.GameObject g) g.SetActive(false);
vcamGo.SetActive(true);
cut.Prepare();
var times = new[] { 2.5f, 5f, 8f, 11f, 14f, 17f };
float now = 0f; const float dt = 1f / 15f; var none = UnityEngine.Vector2.zero;
for (int c = 0; c < times.Length; c++)
{
    while (now < times[c]) { now += dt; cut.Pose(now, none); funnel.Simulate(dt, true, false, false); }
    cut.Pose(times[c], none);
    wind.SetImmediate(1f);
    go.transform.SetPositionAndRotation(vcamGo.transform.position, vcamGo.transform.rotation);
    cam.fieldOfView = cut.FieldOfView;
    Grab(4, c);
}
System.IO.File.WriteAllBytes($"{folder}/motion.jpg", UnityEngine.ImageConversion.EncodeToJPG(sheet, 88));
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return log.ToString();
