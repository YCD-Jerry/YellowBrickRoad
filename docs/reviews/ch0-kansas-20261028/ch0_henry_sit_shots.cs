// Henry seated (SitIdle at t=0, posed through a PlayableGraph in edit mode) on his chair by the door:
// wiring, the chair's seat against his body, and two shots. The scene is reloaded from disk afterwards (pose discarded).
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var sb = new System.Text.StringBuilder();
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch0Director>();
var so = new UnityEditor.SerializedObject(director);
sb.AppendLine($"director: animator={so.FindProperty("m_HenryAnimator").objectReferenceValue} standUp={so.FindProperty("m_HenryStandUp").floatValue:0.00} rise={so.FindProperty("m_HenryRise").floatValue:0.00}");
var henry = UnityEngine.GameObject.Find("Environment/Kansas/Henry").transform;
var chair = UnityEngine.GameObject.Find("Environment/Kansas/HenryChair");
var anim = henry.GetComponentInChildren<UnityEngine.Animator>();
var ctrl = anim.runtimeAnimatorController as UnityEditor.Animations.AnimatorController;
sb.Append("controller " + UnityEditor.AssetDatabase.GetAssetPath(ctrl) + " default=" + ctrl.layers[0].stateMachine.defaultState.name + " states:");
foreach (var s in ctrl.layers[0].stateMachine.states) sb.Append(" " + s.state.name + "=" + (s.state.motion ? s.state.motion.name : "-"));
sb.AppendLine();
var cap = henry.GetComponent<UnityEngine.CapsuleCollider>();
sb.AppendLine($"capsule h{cap.height:0.00} r{cap.radius:0.00} centre {cap.center.ToString("F2")}; chair {(chair ? chair.transform.position.ToString("F2") + " yaw " + chair.transform.eulerAngles.y.ToString("0") + " collider " + (chair.GetComponent<UnityEngine.BoxCollider>() != null) : "missing")}");
UnityEngine.AnimationClip sit = null;
foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Characters/Henry/Animations/A_Henry_SitIdle.fbx")) if (a is UnityEngine.AnimationClip c && !c.name.StartsWith("__preview")) sit = c;
var graph = UnityEngine.Playables.PlayableGraph.Create("sit");
var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "out", anim);
var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, sit);
UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, play);
UnityEngine.Playables.PlayableExtensions.SetTime(play, 0.0); graph.Evaluate(0f);
// His lowest point over the chair seat (within the seat's footprint) against the seat's top.
var chairBounds = chair.GetComponent<UnityEngine.Renderer>().bounds;
float butt = 99, feet = 99;
foreach (var s in henry.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>()) { var m = new UnityEngine.Mesh(); s.BakeMesh(m); var mtx = s.transform.localToWorldMatrix;
    foreach (var v in m.vertices) { var w = s.transform.TransformPoint(v); feet = UnityEngine.Mathf.Min(feet, w.y);
        if (w.x > chairBounds.min.x + 0.05f && w.x < chairBounds.max.x - 0.05f && w.z > chairBounds.min.z + 0.05f && w.z < chairBounds.max.z - 0.05f && w.y > 0.3f) butt = UnityEngine.Mathf.Min(butt, w.y); }
    UnityEngine.Object.DestroyImmediate(m); }
sb.AppendLine($"seated: lowest over the chair {butt:0.00} m (seat top ~0.46), lowest overall {feet:0.00} m, hips {anim.GetBoneTransform(UnityEngine.HumanBodyBones.Hips).position.ToString("F2")}, head {anim.GetBoneTransform(UnityEngine.HumanBodyBones.Head).position.y:0.00}");
var main = UnityEngine.Camera.main;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
if (main) cam.CopyFrom(main);
cam.backgroundColor = UnityEngine.RenderSettings.fogColor; cam.fieldOfView = 40f; cam.nearClipPlane = 0.05f;
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true;
var rt = new UnityEngine.RenderTexture(1280, 720, 24); var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false);
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 at)
{
    cam.transform.position = from; cam.transform.LookAt(at);
    cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes("Temp/claude_shots/ch0_henrysit_" + name + ".png", tex.EncodeToPNG());
}
var feetPos = new UnityEngine.Vector3(henry.position.x, 0f, henry.position.z);
Shot("yard", feetPos + new UnityEngine.Vector3(-2.2f, 1.5f, -5.5f), feetPos + UnityEngine.Vector3.up * 0.8f);
Shot("side", feetPos + new UnityEngine.Vector3(3.2f, 1.0f, -0.6f), feetPos + UnityEngine.Vector3.up * 0.7f);
graph.Destroy();
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
// Discard the pose: reload from disk.
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
if (!string.IsNullOrEmpty(active) && active != "Assets/_Project/Scenes/Ch0_Prologue.unity")
    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(active, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
