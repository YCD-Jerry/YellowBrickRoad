// Chapter 1 audit: how the cast move, at fixed times, on the plaza so the feet show: Dorothy, the Witch and a Munchkin walking at their real speeds, the Witch's bow, Toto. motion_<tag>.jpg beside this script. Skins forced to recalculate per render (TEAM rule). Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var tag = System.IO.File.ReadAllText("D:/GameDev/_eval/p1_ch1_tag.txt").Trim();
var folder = "D:/GameDev/YellowBrickRoad/docs/reviews/audit-ch1-20261103";
const string Scene = "Assets/_Project/Scenes/Ch1_FirstDay.unity";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
var log = new System.Text.StringBuilder();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch1Director>(UnityEngine.FindObjectsInactive.Include);
object F(string n) { for (var ty = director.GetType(); ty != null; ty = ty.BaseType) { var f = ty.GetField(n, flags); if (f != null) return f.GetValue(director); } return null; }
var player = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.PlayerController>().transform;
var witch = (UnityEngine.Transform)F("m_Witch"); var munchkin = ((UnityEngine.Transform[])F("m_Munchkins"))[0];
var toto = ((UnityEngine.Component)F("m_Toto")).transform;
witch.gameObject.SetActive(true); munchkin.gameObject.SetActive(true);
foreach (var sk in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) sk.forceMatrixRecalculationPerRender = true;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.fieldOfView = 30f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 500f;
const int W = 420, H = 420, Cols = 7;
var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var sheet = new UnityEngine.Texture2D(W * Cols, H * 5, UnityEngine.TextureFormat.RGB24, false);
float G(float x, float z) => YBR.Gameplay.OzLand.GroundHeight(x, z);
var spot = new UnityEngine.Vector3(0f, 0f, -11f); spot.y = G(spot.x, spot.z) + 0.06f;
var everyone = new[] { player, witch, munchkin, toto };
void Shot(int row, int col, UnityEngine.Vector3 at, float reach)
{
    var look = at + UnityEngine.Vector3.up * reach * 0.45f;
    go.transform.position = look + new UnityEngine.Vector3(reach * 2.3f, 0.25f, -reach * 1.1f); go.transform.LookAt(look);
    cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    sheet.SetPixels(W * col, H * (4 - row), W, H, tex.GetPixels());
}
void Walk(int row, UnityEngine.Transform who, float speed, float reach, float stride)
{
    foreach (var e in everyone) e.position = new UnityEngine.Vector3(40f, -30f, 40f);
    var a = who.GetComponentInChildren<UnityEngine.Animator>();
    float lift = 0f; if (who.TryGetComponent<UnityEngine.CapsuleCollider>(out var capsule)) lift = capsule.height * 0.5f;
    who.position = spot + UnityEngine.Vector3.up * lift; who.rotation = UnityEngine.Quaternion.identity;
    a.Rebind(); a.Update(0f);
    bool has = a.parameters.Any(p => p.name == "Speed");
    log.AppendLine($"{who.name}: animator {a.runtimeAnimatorController?.name}, Speed param {has}, speed {speed}, params {string.Join(",", a.parameters.Select(p => p.name))}");
    const float dt = 1f / 30f;
    var steps = who.GetComponent<YBR.Gameplay.ShortSteps>();
    if (steps != null) { typeof(YBR.Gameplay.ShortSteps).GetMethod("Start", flags).Invoke(steps, null); a.SetFloat("Speed", 0f); a.Update(dt); typeof(YBR.Gameplay.ShortSteps).GetMethod("LateUpdate", flags).Invoke(steps, null); }
    for (int k = 0; k < 60; k++) { if (has) a.SetFloat("Speed", speed); a.Update(dt); }
    var lf = a.isHuman ? a.GetBoneTransform(UnityEngine.HumanBodyBones.LeftFoot) : null; var rf = a.isHuman ? a.GetBoneTransform(UnityEngine.HumanBodyBones.RightFoot) : null;
    float maxGap = 0f, minY = 9f, maxY = -9f;
    for (int c = 0; c < Cols; c++)
    {
        for (int k = 0; k < 4; k++) { if (has) a.SetFloat("Speed", speed); a.Update(dt); }
        if (steps != null) typeof(YBR.Gameplay.ShortSteps).GetMethod("LateUpdate", flags).Invoke(steps, null);
        if (lf != null && rf != null) { maxGap = UnityEngine.Mathf.Max(maxGap, UnityEngine.Vector3.Distance(lf.position, rf.position)); float low = UnityEngine.Mathf.Min(lf.position.y, rf.position.y) - spot.y; minY = UnityEngine.Mathf.Min(minY, low); maxY = UnityEngine.Mathf.Max(maxY, low); }
        Shot(row, c, who.position - UnityEngine.Vector3.up * lift, reach);
    }
    log.AppendLine($"  widest stride {maxGap:F2} m (ideal near {stride:F2}); lowest foot bone {minY:F3}..{maxY:F3} m over the bricks");
}
Walk(0, player, 1.4f, 1.1f, 0.62f);
Walk(1, witch, 1.1f, 1.2f, 0.6f);
Walk(2, munchkin, 1.3f, 1.15f, 0.6f);
// The bow: Bow's own curve, 35 degrees over 1.2 s, from the side.
{
    foreach (var e in everyone) e.position = new UnityEngine.Vector3(40f, -30f, 40f);
    float lift = witch.GetComponent<UnityEngine.CapsuleCollider>().height * 0.5f;
    witch.position = spot + UnityEngine.Vector3.up * lift; witch.rotation = UnityEngine.Quaternion.identity;
    var a = witch.GetComponentInChildren<UnityEngine.Animator>(); a.Rebind(); a.Update(0f);
    var lean = witch.GetComponentInChildren<YBR.Gameplay.BodyLean>();
    log.AppendLine($"witch BodyLean {lean != null}");
    if (lean != null) typeof(YBR.Gameplay.BodyLean).GetMethod("Start", flags).Invoke(lean, null);
    for (int c = 0; c < Cols; c++)
    {
        float t = 1.2f * c / (Cols - 1);
        a.SetFloat("Speed", 0f); a.Update(1f / 30f);
        if (lean != null) { lean.Forward = 35f * UnityEngine.Mathf.Sin(UnityEngine.Mathf.PI * t / 1.2f); typeof(YBR.Gameplay.BodyLean).GetMethod("LateUpdate", flags).Invoke(lean, null); }
        Shot(3, c, witch.position - UnityEngine.Vector3.up * lift, 1.2f);
    }
    if (lean != null) lean.Forward = 0f;
}
Walk(4, toto, 1.6f, 0.45f, 0.3f);
sheet.Apply();
System.IO.File.WriteAllBytes(folder + "/motion_" + tag + ".jpg", sheet.EncodeToJPG(88));
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(sheet);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
return log.ToString();
