// N-200: Dorothy in the Golden Cap, front and three-quarter, from a baked still copy (the skinned renderer in edit mode blows out her face), for GPT's ART-325. Edit mode, the scene reopened after.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string path = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
const string folder = "D:/GameDev/YellowBrickRoad/SourceArt/concept/ref/ART-325/";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch7Director>(UnityEngine.FindObjectsInactive.Include);
var hats = (YBR.Gameplay.DorothyCap)new UnityEditor.SerializedObject(d).FindProperty("m_Hats").objectReferenceValue;
var player = hats.transform; player.SetPositionAndRotation(new UnityEngine.Vector3(-140f, 0f, 30f), UnityEngine.Quaternion.Euler(0f, 180f, 0f));
hats.Wear(true);
var anim = player.GetComponentInChildren<UnityEngine.Animator>(true);
foreach (var c in anim.runtimeAnimatorController.animationClips) if (c.name == "Idle") { c.SampleAnimation(anim.gameObject, 0.4f); break; }
var stills = new System.Collections.Generic.List<UnityEngine.GameObject>(); var info = new System.Text.StringBuilder();
foreach (var s in player.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(false))
{
    var bake = new UnityEngine.Mesh(); s.BakeMesh(bake, true);
    var n = bake.normals; for (int i = 0; i < n.Length; i++) n[i] = n[i].normalized; bake.normals = n; bake.RecalculateBounds();
    var still = new UnityEngine.GameObject("Still"); still.transform.SetParent(s.transform, false);
    still.AddComponent<UnityEngine.MeshFilter>().sharedMesh = bake; still.AddComponent<UnityEngine.MeshRenderer>().sharedMaterials = s.sharedMaterials;
    s.enabled = false; stills.Add(still);
    info.Append(s.name + " verts " + bake.vertexCount + " bounds " + bake.bounds + " at " + s.transform.position + " scale " + s.transform.lossyScale + "; ");
}
var head = anim.GetBoneTransform(UnityEngine.HumanBodyBones.Head);
var go = new UnityEngine.GameObject("ShotCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 28f; cam.nearClipPlane = 0.02f; cam.farClipPlane = 300f; cam.enabled = false;
var rt = new UnityEngine.RenderTexture(1024, 1024, 24); var picture = new UnityEngine.Texture2D(1024, 1024, UnityEngine.TextureFormat.RGB24, false);
void Shot(string name, UnityEngine.Vector3 offset, float up)
{
    var look = head.position + UnityEngine.Vector3.up * up;
    cam.transform.position = look + offset; cam.transform.LookAt(look); cam.targetTexture = rt; cam.Render();
    UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 1024, 1024), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(folder + name + ".png", picture.EncodeToPNG());
}
Shot("ART-325_ref_cap_front", new UnityEngine.Vector3(0f, 0.05f, -1.0f), 0.08f);
Shot("ART-325_ref_cap_quarter", new UnityEngine.Vector3(0.65f, 0.15f, -0.75f), 0.08f);
Shot("ART-325_ref_dorothy_cap_full", new UnityEngine.Vector3(0f, -0.2f, -4.2f), -0.55f);
foreach (var s in stills) UnityEngine.Object.DestroyImmediate(s);
UnityEngine.Object.DestroyImmediate(go); rt.Release();
UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return info.ToString();
