// N-192: Dorothy and the Witch standing in the yard as the castle stage puts them: skirts settled, feet against the ground, heights. Edit mode, the scene reopened after.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var sb = new System.Text.StringBuilder();
const string path = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
const string folder = "D:/GameDev/YellowBrickRoad/docs/reviews/ch7-round8/skirt/";
System.IO.Directory.CreateDirectory(folder);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch7Director>(UnityEngine.FindObjectsInactive.Include); var ser = new UnityEditor.SerializedObject(d);
var hats = (YBR.Gameplay.DorothyCap)ser.FindProperty("m_Hats").objectReferenceValue;
var player = hats.transform;
var witch = (UnityEngine.Transform)ser.FindProperty("m_Witch").objectReferenceValue;
witch.gameObject.SetActive(true);
var gate = new UnityEngine.Vector3(-192f, 0f, 0f);
void Ground(UnityEngine.Transform t, UnityEngine.Vector3 at, float yaw)
{
    float y = 0f;
    if (UnityEngine.Physics.Raycast(at + UnityEngine.Vector3.up * 5f, UnityEngine.Vector3.down, out var hit, 20f, ~0, UnityEngine.QueryTriggerInteraction.Ignore)) y = hit.point.y;
    t.SetPositionAndRotation(new UnityEngine.Vector3(at.x, y, at.z), UnityEngine.Quaternion.Euler(0f, yaw, 0f));
}
Ground(player, gate, 270f);
Ground(witch, gate + new UnityEngine.Vector3(-1.6f, 0f, 0.4f), 90f);
YBR.Gameplay.SkirtSpring.InstallAll();
foreach (var who in new[] { player, witch })
{
    var anim = who.GetComponentInChildren<UnityEngine.Animator>(true);
    foreach (var s in who.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true)) s.forceMatrixRecalculationPerRender = true;
    var springs = who.GetComponentsInChildren<YBR.Gameplay.SkirtSpring>(true);
    foreach (var sk in springs) sk.Init();
    foreach (var c in anim.runtimeAnimatorController.animationClips) if (c.name == (System.IO.File.Exists("D:/GameDev/_wip/skirt_walk.flag") ? "Walk" : "Idle")) { c.SampleAnimation(anim.gameObject, System.IO.File.Exists("D:/GameDev/_wip/skirt_walk.flag") ? c.length * 0.25f : 0.5f); break; }
    if (!System.IO.File.Exists("D:/GameDev/_wip/skirt_bind.flag")) foreach (var sk in springs) sk.Settle();
    float top = float.MinValue, bottom = float.MaxValue;
    foreach (var s in who.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(false))
    {
        var m = new UnityEngine.Mesh(); s.BakeMesh(m, true);
        foreach (var v in m.vertices) { var w = s.transform.TransformPoint(v); top = UnityEngine.Mathf.Max(top, w.y); bottom = UnityEngine.Mathf.Min(bottom, w.y); }
        UnityEngine.Object.DestroyImmediate(m);
    }
    var lf = anim.GetBoneTransform(UnityEngine.HumanBodyBones.LeftFoot); var lt = anim.GetBoneTransform(UnityEngine.HumanBodyBones.LeftToes);
    sb.Append($"{who.name}: root y {who.position.y:F3}, mesh top {top - who.position.y:F3}, mesh bottom {bottom - who.position.y:F3}, left foot bone {lf.position.y - who.position.y:F3}, toes {(lt != null ? lt.position.y - who.position.y : float.NaN):F3}, skirt springs {who.GetComponentsInChildren<YBR.Gameplay.SkirtSpring>(true).Length}\n");
}
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.MeshRenderer>(UnityEngine.FindObjectsSortMode.None))
{
    var b = r.bounds; if (b.min.x > gate.x || b.max.x < gate.x || b.min.z > gate.z || b.max.z < gate.z || b.min.y > 0.3f || b.max.y < -0.3f) continue;
    var mf = r.GetComponent<UnityEngine.MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
    var tmp = r.gameObject.AddComponent<UnityEngine.MeshCollider>(); tmp.sharedMesh = mf.sharedMesh;
    float hy = float.NaN; if (tmp.Raycast(new UnityEngine.Ray(gate + UnityEngine.Vector3.up * 3f, UnityEngine.Vector3.down), out var h2, 10f)) hy = h2.point.y;
    UnityEngine.Object.DestroyImmediate(tmp);
    var p = r.transform; string full = p.name; while (p.parent != null) { p = p.parent; full = p.name + "/" + full; }
    sb.Append($"ground mesh {full}: bounds y {b.min.y:F3}..{b.max.y:F3}, surface at gate {hy:F3}, colliders here {r.GetComponentsInParent<UnityEngine.Collider>().Length}\n");
}
foreach (var c in UnityEngine.Physics.RaycastAll(gate + UnityEngine.Vector3.up * 3f, UnityEngine.Vector3.down, 10f, ~0, UnityEngine.QueryTriggerInteraction.Collide)) sb.Append($"collider hit {c.collider.name} y {c.point.y:F3}\n");
var go = new UnityEngine.GameObject("ShotCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 35f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 300f; cam.enabled = false;
var rt = new UnityEngine.RenderTexture(900, 900, 24); var picture = new UnityEngine.Texture2D(900, 900, UnityEngine.TextureFormat.RGB24, false);
void Shot(string name, UnityEngine.Vector3 look, UnityEngine.Vector3 offset)
{
    cam.transform.position = look + offset; cam.transform.LookAt(look); cam.targetTexture = rt; cam.Render();
    UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 900, 900), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(folder + name + ".png", picture.EncodeToPNG());
}
var mid = (player.position + witch.position) * 0.5f + UnityEngine.Vector3.up * 0.75f;
string tag = System.IO.File.Exists("D:/GameDev/_wip/skirt_bind.flag") ? "bind_" : System.IO.File.Exists("D:/GameDev/_wip/skirt_walk.flag") ? "walk_" : "fixed_";
Shot(tag + "pair_side", mid, new UnityEngine.Vector3(0f, 0.1f, 3.6f));
Shot(tag + "dorothy_legs", player.position + UnityEngine.Vector3.up * 0.4f, new UnityEngine.Vector3(0.3f, 0.05f, 1.6f));
Shot(tag + "witch_legs", witch.position + UnityEngine.Vector3.up * 0.4f, new UnityEngine.Vector3(-0.3f, 0.05f, 1.6f));
UnityEngine.Object.DestroyImmediate(go); rt.Release();
UnityEditor.ShaderUtil.allowAsyncCompilation = true;
System.IO.File.WriteAllText(folder + "skirt.txt", sb.ToString());
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
