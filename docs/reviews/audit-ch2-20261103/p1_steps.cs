// The Scarecrow's first steps at fixed times, from about where Dorothy stands; and the corn's answer. docs/reviews/audit-ch2-20261103/first_steps_NAME.png. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var tag = System.IO.File.ReadAllText("D:/GameDev/_eval/p1_tag.txt").Trim();
var folder = "D:/GameDev/YellowBrickRoad/docs/reviews/audit-ch2-20261103";
System.IO.Directory.CreateDirectory(folder);
const string Scene = "Assets/_Project/Scenes/Ch2_Scarecrow.unity";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
var steps = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.ScarecrowFirstSteps>();
var animator = steps.GetComponentInChildren<UnityEngine.Animator>();
var player = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.PlayerController>().transform;
var corn = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.CornField>();
float G(float x, float z) => YBR.Gameplay.OzLand.GroundHeight(x, z);
UnityEngine.Vector3 At(float x, float z, float up = 0f) => new UnityEngine.Vector3(x, G(x, z) + up, z);
var pole = steps.transform.position; var herAt = At(pole.x + 2.4f, pole.z - 0.6f);
player.position = herAt + UnityEngine.Vector3.up * 0.02f;
var land = At(pole.x, pole.z + 1.7f);
var path = new UnityEngine.Vector3[8];
var fromHer = (land - herAt); fromHer.y = 0f; float r0 = fromHer.magnitude; var o = fromHer.normalized;
for (int i = 0; i < 8; i++) { float k = i / 7f; var p = herAt + UnityEngine.Quaternion.Euler(0f, 120f * k, 0f) * o * (UnityEngine.Mathf.Lerp(UnityEngine.Mathf.Max(r0, 1.5f), 1.7f, k) + 0.5f * UnityEngine.Mathf.Sin(UnityEngine.Mathf.PI * k)); path[i] = i == 0 ? land : At(p.x, p.z); }
var face = steps.GetComponentInChildren<YBR.Gameplay.FaceExpression>();
player.rotation = UnityEngine.Quaternion.LookRotation(UnityEngine.Vector3.ProjectOnPlane(land - herAt, UnityEngine.Vector3.up));
foreach (var a in player.GetComponentsInChildren<UnityEngine.Animator>()) if (a.runtimeAnimatorController != null) { a.Rebind(); a.Update(0f); }
animator.Rebind(); animator.Update(0f);
foreach (var sk in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsSortMode.None)) sk.forceMatrixRecalculationPerRender = true;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.fieldOfView = 32f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 600f;
var back = (herAt - pole); back.y = 0f; back = back.normalized;
go.transform.position = herAt + back * 5.2f + UnityEngine.Vector3.up * 2.3f + UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, back) * 0.6f;
go.transform.LookAt(pole + back * 0.8f + UnityEngine.Vector3.up * 0.8f - UnityEngine.Vector3.up * 0.0f);
const int W = 800, H = 450, Cols = 5;
var times = new[] { 0.01f, 0.5f, 0.9f, 1.2f, 2.0f, 2.6f, 3.3f, 3.9f, 4.4f, 5.4f, 6.4f, 7.0f, 7.6f, 8.2f, 9.5f };
var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var sheet = new UnityEngine.Texture2D(W * Cols, H * 3, UnityEngine.TextureFormat.RGB24, false);
UnityEngine.LODGroup.crossFadeAnimationDuration = 0.0001f;
var log = new System.Text.StringBuilder();
float Field(string n) => (float)typeof(YBR.Gameplay.ScarecrowFirstSteps).GetField(n, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(steps);
float wave = -1f;
steps.SureStep += () => { wave = steps.T; corn.Wave(steps.transform.position); log.AppendLine($"sure step at {steps.T:F2} s"); };
steps.Landed += () => log.AppendLine($"landed at {steps.T:F2} s");
try {
typeof(YBR.Gameplay.FaceExpression).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(face, null);
var eyeFar = go.transform.position; go.transform.position = pole + back * 5.5f + UnityEngine.Vector3.up * 1.3f + UnityEngine.Vector3.forward * 5.5f; go.transform.LookAt(pole + UnityEngine.Vector3.forward * 2.6f + back * 1.8f + UnityEngine.Vector3.up * 0.7f);
for (int warm = 0; warm < 60; warm++) corn.Step(1f / 30f, player.position, eyeFar);
steps.Begin(path, face);
float now = 0f; float dt = 1f / 30f; var last = steps.transform.position; int shot = 0;
foreach (var t in times)
{
    while (now < t && !steps.Done)
    {
        steps.Step(dt); corn.Step(dt, player.position, eyeFar); now += dt;
        var moved = steps.transform.position - last; moved.y = 0f; last = steps.transform.position;
        animator.SetFloat("Speed", now < 1f ? 0f : moved.magnitude / dt);
        animator.Update(dt);
    }
    steps.ApplyPose();
    var look = UnityEngine.Vector3.ProjectOnPlane(steps.transform.position - player.position, UnityEngine.Vector3.up);
    player.rotation = UnityEngine.Quaternion.LookRotation(look);
    cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    sheet.SetPixels(W * (shot % Cols), H * (2 - shot / Cols), W, H, tex.GetPixels()); shot++;
    log.Append($"out {Field("m_ArmsOut"):F2} bar {Field("m_Crossbar"):F2} drop {Field("m_Drop"):F2} armdown {UnityEngine.Vector3.Angle(animator.GetBoneTransform(UnityEngine.HumanBodyBones.LeftLowerArm).position - animator.GetBoneTransform(UnityEngine.HumanBodyBones.LeftUpperArm).position, UnityEngine.Vector3.down):F0} speed {animator.GetFloat("Speed"):F2} ");
    log.AppendLine($"t {now:F2}: at ({steps.transform.position.x:F1},{steps.transform.position.y:F2},{steps.transform.position.z:F1}) done {steps.Done}");
}
} catch (System.Exception e) { return "FAIL " + e + " " + log; }
sheet.Apply();
System.IO.File.WriteAllBytes(folder + "/first_steps_" + tag + ".png", sheet.EncodeToPNG());
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(sheet);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
return log.ToString();
