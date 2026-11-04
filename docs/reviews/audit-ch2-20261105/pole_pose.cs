// His pose on the pole as it is at run time (PivotPose holds the arms along the crossbar; edit mode does not run it) against the modelled pole: heights, gaps, and pole_pose.png.
// Also where the signpost can lie between the two roads: how much room each spot has. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string Scene = "Assets/_Project/Scenes/Ch2_Scarecrow.unity";
const string Out = "D:/GameDev/YellowBrickRoad/docs/reviews/audit-ch2-20261105/";
bool wasAsync = UnityEditor.EditorSettings.asyncShaderCompilation;
UnityEditor.EditorSettings.asyncShaderCompilation = false;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
var said = new System.Text.StringBuilder();
var man = UnityEngine.GameObject.Find("Scarecrow").transform;
var a = man.GetComponentInChildren<UnityEngine.Animator>(true);
var pose = man.GetComponentInChildren<YBR.Gameplay.PivotPose>(true);
foreach (var r in man.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true)) r.forceMatrixRecalculationPerRender = true;
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
a.Rebind(); a.Update(0f);
typeof(YBR.Gameplay.PivotPose).GetMethod("Awake", flags)?.Invoke(pose, null);
typeof(YBR.Gameplay.PivotPose).GetMethod("Start", flags)?.Invoke(pose, null);
typeof(YBR.Gameplay.PivotPose).GetMethod("LateUpdate", flags)?.Invoke(pose, null);
var bones = new[] { UnityEngine.HumanBodyBones.LeftUpperArm, UnityEngine.HumanBodyBones.RightUpperArm, UnityEngine.HumanBodyBones.LeftHand, UnityEngine.HumanBodyBones.RightHand, UnityEngine.HumanBodyBones.Neck, UnityEngine.HumanBodyBones.Hips, UnityEngine.HumanBodyBones.LeftFoot };
var poleModel = UnityEngine.GameObject.Find("SM_ScarecrowPole").transform;
float ground = poleModel.position.y;
said.AppendLine("root y above the ground " + (man.position.y - ground).ToString("F2") + "; pole model at " + poleModel.position.ToString("F2") + " man at " + man.position.ToString("F2") + " forward " + man.forward.ToString("F2"));
foreach (var b in bones)
{
    var t = a.GetBoneTransform(b);
    var rel = man.InverseTransformPoint(t.position);
    var fromPole = poleModel.InverseTransformPoint(t.position);
    said.AppendLine(b + " above the ground " + (t.position.y - ground).ToString("F2") + ", in his frame x " + rel.x.ToString("F2") + " z " + rel.z.ToString("F2") + "; from the pole, along his forward " + UnityEngine.Vector3.Dot(t.position - poleModel.position, man.forward).ToString("F2"));
}
said.AppendLine("the bar: 2.45 above the ground, +0.06 from the pole's axis");
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null && main != cam) cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.farClipPlane = 600f;
int W = 700, H = 500; var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var sheet = new UnityEngine.Texture2D(W * 3, H, UnityEngine.TextureFormat.RGB24, false);
int shot = 0; var chest = man.position + UnityEngine.Vector3.up * 1.2f;
void Shoot(UnityEngine.Vector3 from)
{
    a.Rebind(); a.Update(0f); typeof(YBR.Gameplay.PivotPose).GetMethod("LateUpdate", flags)?.Invoke(pose, null);
    cam.fieldOfView = 40f; go.transform.position = chest + from; go.transform.LookAt(chest);
    cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
    sheet.SetPixels(W * shot++, 0, W, H, tex.GetPixels());
}
Shoot(man.forward * 3.4f + UnityEngine.Vector3.up * 0.1f);
Shoot(man.forward * 2.4f + man.right * 2.2f - UnityEngine.Vector3.up * 0.8f);
Shoot(man.right * 3.2f);
sheet.Apply(); System.IO.File.WriteAllBytes(Out + "pole_pose.png", sheet.EncodeToPNG());
// Room between the roads.
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch2Director>();
var so = new UnityEditor.SerializedObject(director);
var right = (YBR.Gameplay.RoadPath)so.FindProperty("m_RightRoad").objectReferenceValue;
var wrongProp = so.FindProperty("m_WrongRoadLine");
var wrong = new UnityEngine.Vector2[wrongProp.arraySize];
for (int i = 0; i < wrong.Length; i++) wrong[i] = wrongProp.GetArrayElementAtIndex(i).vector2Value;
for (float z = 18f; z <= 26f; z += 1f)
{
    var line = "z " + z + ":";
    for (float x = -4f; x <= 2f; x += 1f)
    {
        var f = new UnityEngine.Vector2(x, z);
        float d = UnityEngine.Mathf.Min(YBR.Gameplay.OzLand.DistanceToPolyline(f, right.Points, out _), YBR.Gameplay.OzLand.DistanceToPolyline(f, wrong, out _));
        line += " " + x + "=" + d.ToString("F1") + "/" + YBR.Gameplay.OzLand.GroundHeight(x, z).ToString("F2");
    }
    said.AppendLine(line);
}
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(sheet);
UnityEditor.EditorSettings.asyncShaderCompilation = wasAsync;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
return said.ToString();
