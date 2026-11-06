// N-198, N-200: game screenshots for GPT's Chapter 7 pages: the tinsmiths' repair (three different Winkies round the wrecked Tin Woodman on a table, Dorothy and Toto watching),
// the lost party with Dorothy in the Golden Cap, and two cast sheets of the 3D models as they are. 1536x1024, people in the upper part (faces above y 550, feet above y 670).
// Edit mode; nothing is saved, the scene is reopened after.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var sb = new System.Text.StringBuilder();
const string path = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
const string refs = "D:/GameDev/YellowBrickRoad/SourceArt/concept/ref/";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch7Director>(UnityEngine.FindObjectsInactive.Include); var ser = new UnityEditor.SerializedObject(d);
UnityEngine.Transform T(string field) { var o = ser.FindProperty(field).objectReferenceValue; return o is UnityEngine.Component c ? c.transform : o is UnityEngine.GameObject g ? g.transform : null; }
var hats = (YBR.Gameplay.DorothyCap)ser.FindProperty("m_Hats").objectReferenceValue;
var dorothy = hats.transform; var toto = T("m_Toto"); var scarecrow = T("m_Scarecrow"); var tin = T("m_TinMan"); var lion = T("m_Lion"); var witch = T("m_Witch");
var wrecked = T("m_TinWrecked");
var winkies = new UnityEngine.Transform[3]; var yard = ser.FindProperty("m_YardWinkies"); for (int i = 0; i < 3; i++) winkies[i] = ((UnityEngine.Component)yard.GetArrayElementAtIndex(i).objectReferenceValue).transform;
UnityEngine.AnimationClip idle = null;
foreach (var c in dorothy.GetComponentInChildren<UnityEngine.Animator>(true).runtimeAnimatorController.animationClips) if (c.name == "Idle") { idle = c; break; }
void Ground(UnityEngine.Transform t, float x, float z, float yaw)
{
    float y = 0f;
    if (UnityEngine.Physics.Raycast(new UnityEngine.Vector3(x, 30f, z), UnityEngine.Vector3.down, out var hit, 60f, ~(1 << 2), UnityEngine.QueryTriggerInteraction.Ignore)) y = hit.point.y;
    t.gameObject.SetActive(true);
    t.SetPositionAndRotation(new UnityEngine.Vector3(x, y, z), UnityEngine.Quaternion.Euler(0f, yaw, 0f));
}
void Pose(UnityEngine.Transform t)
{
    foreach (var s in t.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true)) s.forceMatrixRecalculationPerRender = true;
    var a = t.GetComponentInChildren<UnityEngine.Animator>(true);
    if (a == null) return;
    UnityEngine.AnimationClip own = null;
    if (a.runtimeAnimatorController != null) foreach (var c in a.runtimeAnimatorController.animationClips) if (c.name.Contains("Idle")) { own = c; break; }
    var clip = a.isHuman ? idle : own;
    if (clip != null) clip.SampleAnimation(a.gameObject, 0.4f);
}
var go = new UnityEngine.GameObject("ShotCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 400f; cam.enabled = false;
var rt = new UnityEngine.RenderTexture(1536, 1024, 24); var picture = new UnityEngine.Texture2D(1536, 1024, UnityEngine.TextureFormat.RGB24, false);
void Shot(string folder, string name)
{
    System.IO.Directory.CreateDirectory(refs + folder);
    cam.targetTexture = rt; cam.Render();
    UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 1536, 1024), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(refs + folder + "/" + name + ".png", picture.EncodeToPNG());
}
// Out of the way: whoever is not in a shot stands far off.
foreach (var t in new[] { dorothy, toto, scarecrow, tin, lion, witch }) t.position += new UnityEngine.Vector3(0f, 0f, 400f);
foreach (var t in winkies) t.position += new UnityEngine.Vector3(0f, 0f, 400f);

// ---- The repair (ART-324): in the yard by the wood pile, the wrecked Tin Woodman on a copy of the kitchen table ----
UnityEngine.GameObject table = null;
foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) if (t.name == "SM_KitchenTable" && t.GetComponentInChildren<UnityEngine.MeshRenderer>() != null) { table = t.gameObject; break; }
var bench = UnityEngine.Object.Instantiate(table);
float bx = -200f, bz = -4f;
bench.transform.rotation = UnityEngine.Quaternion.Euler(0f, 90f, 0f) * table.transform.rotation;
var tb = new UnityEngine.Bounds(bench.transform.position, UnityEngine.Vector3.zero); bool first = true;
foreach (var r in bench.GetComponentsInChildren<UnityEngine.Renderer>()) { if (first) { tb = r.bounds; first = false; } else tb.Encapsulate(r.bounds); }
bench.transform.position += new UnityEngine.Vector3(bx - tb.center.x, 0.048f - tb.min.y, bz - tb.center.z);
var wreckWas = wrecked.gameObject.activeSelf; var wreckAt = wrecked.position; var wreckTurn = wrecked.rotation;
wrecked.gameObject.SetActive(true);
float top = 0f, widest = 0f;
foreach (var r in bench.GetComponentsInChildren<UnityEngine.Renderer>()) { float area = r.bounds.size.x * r.bounds.size.z; if (area > widest) { widest = area; top = r.bounds.max.y; } }
wrecked.SetPositionAndRotation(new UnityEngine.Vector3(bx, top, bz), UnityEngine.Quaternion.Euler(0f, 0f, 0f));
sb.Append($"table top {top:F2}\n");
Ground(winkies[0], bx - 0.2f, bz + 1.1f, 180f);
Ground(winkies[1], bx + 1.1f, bz + 0.3f, 250f);
Ground(winkies[2], bx - 1.2f, bz - 0.5f, 70f);
Ground(dorothy, bx - 2.9f, bz + 0.2f, 80f);
Ground(toto, bx - 2.5f, bz - 0.6f, 80f);
foreach (var t in new[] { winkies[0], winkies[1], winkies[2], dorothy, toto }) Pose(t);
cam.fieldOfView = 36f;
cam.transform.position = new UnityEngine.Vector3(bx - 2.4f, 2.3f, bz - 6.4f); cam.transform.LookAt(new UnityEngine.Vector3(bx - 0.6f, 0.62f, bz));
Shot("ART-324", "ART-324_ref_base");
UnityEngine.Object.DestroyImmediate(bench);
wrecked.SetPositionAndRotation(wreckAt, wreckTurn); wrecked.gameObject.SetActive(wreckWas);
foreach (var t in winkies) t.position += new UnityEngine.Vector3(0f, 0f, 400f);
dorothy.position += new UnityEngine.Vector3(0f, 0f, 400f); toto.position += new UnityEngine.Vector3(0f, 0f, 400f);

// ---- Lost (ART-325): on the open ground east of the castle, Dorothy in the Golden Cap, the others looking about ----
hats.Wear(true);
float lx = -150f, lz = 6f;
Ground(dorothy, lx, lz, 200f); Ground(toto, lx + 0.8f, lz - 0.6f, 230f);
Ground(scarecrow, lx + 2.2f, lz + 0.8f, 150f); Ground(tin, lx - 1.8f, lz + 1.2f, 250f); Ground(lion, lx - 3.8f, lz - 0.8f, 120f);
foreach (var t in new[] { dorothy, toto, scarecrow, tin, lion }) Pose(t);
cam.fieldOfView = 38f;
cam.transform.position = new UnityEngine.Vector3(lx - 0.6f, 2.0f, lz - 8.5f); cam.transform.LookAt(new UnityEngine.Vector3(lx - 0.6f, 0.75f, lz));
Shot("ART-325", "ART-325_ref_base");
foreach (var t in new[] { dorothy, toto, scarecrow, tin, lion }) t.position += new UnityEngine.Vector3(0f, 0f, 400f);

// ---- The cast as the 3D models are, front on, in the yard's light: one sheet for the party, one for the castle's people and the soldier ----
float cz = 30f;
UnityEngine.GameObject soldier = null;
var soldierModel = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Characters/Soldier/SK_Soldier.fbx");
if (soldierModel != null)
{
    soldier = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(soldierModel);
    // figure_build made him 1.8 m already (Chapter 6 places him at that).
}
void Sheet(string folder, string name, UnityEngine.Transform[] who, float[] gap)
{
    float x = -140f;
    for (int i = 0; i < who.Length; i++)
    {
        if (who[i] == null) continue;
        Ground(who[i], x, cz, 180f);
        Pose(who[i]);
        x -= gap[i];
    }
    float mid = (-140f + x + gap[who.Length - 1]) * 0.5f;
    cam.fieldOfView = 30f;
    cam.transform.position = new UnityEngine.Vector3(mid, 1.25f, cz - 11.5f); cam.transform.LookAt(new UnityEngine.Vector3(mid, 0.95f, cz));
    Shot(folder, name);
    foreach (var t in who) if (t != null) t.position += new UnityEngine.Vector3(0f, 0f, 400f);
}
// Dorothy twice, the bonnet and the Cap: a copy of her, so both stand at once.
hats.Wear(false);
var capped = UnityEngine.Object.Instantiate(dorothy.gameObject).transform;
capped.GetComponent<YBR.Gameplay.DorothyCap>().Wear(true);
Sheet("ART-325", "ART-325_ref_cast", new[] { dorothy, capped, toto, scarecrow, tin, lion }, new[] { 1.4f, 1.4f, 1.3f, 1.6f, 1.8f, 1.8f });
UnityEngine.Object.DestroyImmediate(capped.gameObject);
Sheet("ART-324", "ART-324_ref_cast", new[] { winkies[0], winkies[1], winkies[2], dorothy, toto, soldier != null ? soldier.transform : null }, new[] { 1.3f, 1.3f, 1.5f, 1.3f, 1.3f, 1.3f });
if (soldier != null) UnityEngine.Object.DestroyImmediate(soldier);
sb.Append($"table {tb.size}, soldier {(soldierModel != null)}, idle {(idle != null)}\n");
UnityEngine.Object.DestroyImmediate(go); rt.Release();
UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
