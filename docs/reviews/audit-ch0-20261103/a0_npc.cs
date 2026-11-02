// Prologue audit: Henry and Em through their real controllers with the skin forced to recalculate (TEAM rule 11), and Toto's clips. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var tag = System.IO.File.ReadAllText("D:/GameDev/_eval/a0_tag.txt").Trim();
var folder = "D:/GameDev/YellowBrickRoad/docs/reviews/audit-ch0-20261103";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch0Director>();
var so = new UnityEditor.SerializedObject(director);
T Get<T>(string n) where T : UnityEngine.Object => (T)so.FindProperty(n).objectReferenceValue;
var main = UnityEngine.Camera.main;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.nearClipPlane = 0.03f; cam.farClipPlane = 1000f; cam.fieldOfView = 40f;
foreach (var sk in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) sk.forceMatrixRecalculationPerRender = true;
const int W = 560, H = 400, Cols = 6, Rows = 4;
var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var sheet = new UnityEngine.Texture2D(W * Cols, H * Rows, UnityEngine.TextureFormat.RGB24, false);
void Grab(int r, int c)
{
    cam.targetTexture = rt; cam.Render(); cam.Render(); UnityEngine.RenderTexture.active = rt;
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    sheet.SetPixels(c * W, (Rows - 1 - r) * H, W, H, tex.GetPixels());
}
void Look(UnityEngine.Vector3 from, UnityEngine.Vector3 to) { go.transform.position = from; go.transform.LookAt(to); }
var henry = Get<UnityEngine.Transform>("m_Henry"); var ha = Get<UnityEngine.Animator>("m_HenryAnimator");
var em = Get<UnityEngine.Transform>("m_Em"); var ea = Get<UnityEngine.Animator>("m_EmAnimator");
var log = new System.Text.StringBuilder();
float standUp = so.FindProperty("m_HenryStandUp").floatValue, rise = so.FindProperty("m_HenryRise").floatValue;
log.AppendLine($"Henry stand-up {standUp:0.00}s rise {rise:0.00}m; Em hatch {so.FindProperty("m_EmOpenHatch").floatValue:0.00}s");
// Row 0: Henry from the chair.
Look(henry.position + henry.forward * 3.2f + henry.right * 1.6f + UnityEngine.Vector3.up * 0.5f, henry.position + henry.forward * 0.3f);
ha.Rebind(); ha.Play("SitIdle", 0, 0f); ha.Update(0.05f); Grab(0, 0);
ha.Play("StandUp", 0, 0f); ha.Update(0f);
for (int c = 1; c < 5; c++) { float d = 0f; while (d < standUp / 4f) { ha.Update(1f / 30f); d += 1f / 30f; } Grab(0, c); }
var hStart = henry.position; ha.CrossFadeInFixedTime("Locomotion", 0.4f); ha.Update(0f);
for (float d = 0f; d < 0.4f; d += 1f / 30f) { ha.Update(1f / 30f); henry.position = UnityEngine.Vector3.Lerp(hStart, hStart + henry.forward * rise, d / 0.4f); }
Grab(0, 5);
// Row 1: Henry walking then running (Speed as HumanoidAnimator sets it), side on: stride against the ground.
henry.position = new UnityEngine.Vector3(-3f, henry.position.y, -9f); henry.rotation = UnityEngine.Quaternion.Euler(0f, 90f, 0f);
Look(henry.position + UnityEngine.Vector3.back * 4.2f + UnityEngine.Vector3.up * 0.2f, henry.position);
int shot = 0;
foreach (var speed in new[] { 1.3f, 1.3f, 1.3f, 3.5f, 3.5f, 3.5f })
{
    ha.SetFloat("Speed", speed);
    for (int i = 0; i < (shot == 0 || shot == 3 ? 40 : 7); i++) ha.Update(1f / 30f);
    Grab(1, shot++);
}
// Row 2: Em kneels and pulls the hatch, then climbs down.
var hole = Get<UnityEngine.Transform>("m_TrapdoorHole"); var lid = Get<UnityEngine.Transform>("m_TrapdoorLid");
var awayE = UnityEngine.Vector3.ProjectOnPlane(hole.position - lid.position, UnityEngine.Vector3.up).normalized;
em.position = new UnityEngine.Vector3(0f, em.position.y, 0f) + new UnityEngine.Vector3(hole.position.x, 0f, hole.position.z) + awayE * 0.7f;
em.rotation = UnityEngine.Quaternion.LookRotation(-awayE);
var cross = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, awayE);
Look(em.position + cross * 2.2f + awayE * 0.4f + UnityEngine.Vector3.up * 0.4f, hole.position + UnityEngine.Vector3.up * 0.6f);
float open = so.FindProperty("m_EmOpenHatch").floatValue, liftT = so.FindProperty("m_EmHatchLift").floatValue;
ea.Rebind(); ea.Play("OpenHatch", 0, 0f); ea.Update(0f);
for (int c = 0; c < 4; c++)
{
    float d = 0f; while (d < open / 4f) { ea.Update(1f / 30f); d += 1f / 30f; }
    float at = open * (c + 1) / 4f;
    lid.localRotation = UnityEngine.Quaternion.Euler(110f * UnityEngine.Mathf.SmoothStep(0f, 1f, UnityEngine.Mathf.InverseLerp(liftT, open, at)), 0f, 0f);
    Grab(2, c);
}
em.position = new UnityEngine.Vector3(hole.position.x, em.position.y, hole.position.z);
ea.CrossFadeInFixedTime("ClimbDown", 0.2f); ea.Update(0f);
for (int c = 4; c < 6; c++) { for (int i = 0; i < 18; i++) ea.Update(1f / 30f); em.position += UnityEngine.Vector3.down * 0.45f; Grab(2, c); }
// Row 3: Toto: run, sit, in the yard.
var toto = UnityEngine.GameObject.Find("Toto").transform; var ta = toto.GetComponentInChildren<UnityEngine.Animator>();
Look(toto.position + toto.right * 1.6f + UnityEngine.Vector3.up * 0.4f, toto.position + UnityEngine.Vector3.up * 0.2f);
if (ta != null)
{
    ta.Rebind(); ta.Update(0f);
    ta.SetFloat("Speed", 3.5f); shot = 0;
    for (int c = 0; c < 4; c++) { for (int i = 0; i < 4 + (c == 0 ? 30 : 0); i++) ta.Update(1f / 30f); Grab(3, c); }
    ta.SetFloat("Speed", 0f); ta.SetBool("Sit", true);
    for (int c = 4; c < 6; c++) { for (int i = 0; i < 25; i++) ta.Update(1f / 30f); Grab(3, c); }
}
System.IO.File.WriteAllBytes($"{folder}/npc_{tag}.png", sheet.EncodeToPNG());
UnityEngine.Object.DestroyImmediate(go);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return log.ToString();
