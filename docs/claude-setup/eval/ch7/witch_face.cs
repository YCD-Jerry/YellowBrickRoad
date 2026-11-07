// N-234: where is the Witch's one good eye? Her head bone, and close shots of her face from the front and three-quarters. Edit mode; nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string path = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
const string folder = "D:/GameDev/_wip/ch7eval/";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var sb = new System.Text.StringBuilder();
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch7Director>(UnityEngine.FindObjectsInactive.Include);
var so = new UnityEditor.SerializedObject(director);
var witch = (UnityEngine.Transform)so.FindProperty("m_Witch").objectReferenceValue;
witch.gameObject.SetActive(true);
foreach (var s in witch.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true)) s.forceMatrixRecalculationPerRender = true;
var animator = witch.GetComponentInChildren<UnityEngine.Animator>(true);
var head = animator.GetBoneTransform(UnityEngine.HumanBodyBones.Head);
var boss = witch.GetComponent<YBR.Gameplay.WitchBoss>();
var bs = new UnityEditor.SerializedObject(boss);
float eyeHigh = bs.FindProperty("m_EyeHeight").floatValue;
sb.Append($"witch at {witch.position} fwd {witch.forward}, head bone {head.position} fwd {head.forward} up {head.up} right {head.right}, eye height {eyeHigh}\n");
foreach (var name in new[] { "LeftEye", "RightEye" })
{
    var b = animator.GetBoneTransform(name == "LeftEye" ? UnityEngine.HumanBodyBones.LeftEye : UnityEngine.HumanBodyBones.RightEye);
    sb.Append($"{name}: {(b != null ? b.position.ToString("F3") : "none")}\n");
}
var go = new UnityEngine.GameObject("ShotCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.nearClipPlane = 0.01f; cam.farClipPlane = 50f; cam.enabled = false; cam.fieldOfView = 20f;
var rt = new UnityEngine.RenderTexture(1200, 1200, 24); var picture = new UnityEngine.Texture2D(1200, 1200, UnityEngine.TextureFormat.RGB24, false);
var face = head.position + witch.forward * 0.06f + UnityEngine.Vector3.up * 0.07f;
void Shot(string name, UnityEngine.Vector3 from)
{
    cam.transform.position = from; cam.transform.LookAt(face); cam.targetTexture = rt; cam.Render();
    UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 1200, 1200), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(folder + name + ".png", picture.EncodeToPNG());
}
Shot("face_front", face + witch.forward * 1.1f);
Shot("face_left", face + (witch.forward + witch.right * -0.8f).normalized * 1.1f);
// Where the camera's centre lands, as a check: project the head bone and eye-height point.
cam.transform.position = face + witch.forward * 1.1f; cam.transform.LookAt(face);
var p1 = cam.WorldToViewportPoint(head.position); var p2 = cam.WorldToViewportPoint(witch.position + UnityEngine.Vector3.up * eyeHigh);
// Her good eye (the one with a pupil, on her left): measured on face_front.png at (710, 485) of 1200 square, fov 20, 1.1 m off.
{
    float half = UnityEngine.Mathf.Tan(10f * UnityEngine.Mathf.Deg2Rad) * 1.1f;
    var good = face + cam.transform.right * ((710f / 1200f - 0.5f) * 2f * half) + cam.transform.up * ((0.5f - 485f / 1200f) * 2f * half) + witch.forward * 0.02f;
    var local = head.InverseTransformPoint(good);
    sb.Append($"good eye world {good.ToString("F3")}, in the head bone's frame {local.ToString("F4")}, head lossy scale {head.lossyScale.ToString("F3")}\n");
}
sb.Append($"front view: head bone at viewport {p1}, eye-height point at {p2}\n");
UnityEngine.Object.DestroyImmediate(go); rt.Release();
UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
