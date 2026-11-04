// N-35..N-39: road ends without mortar, the dead tree, the crouching Kalidahs a body apart, the axe in Tin's hand through the chop, the Lion's feet against the road. Into docs/reviews/n37-20261104/.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity");
UnityEngine.Physics.SyncTransforms();
var dir = "D:/GameDev/YellowBrickRoad/docs/reviews/n37-20261104"; System.IO.Directory.CreateDirectory(dir);
var flag = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
float G(float x, float z) { return UnityEngine.Physics.Raycast(new UnityEngine.Vector3(x, 40f, z), UnityEngine.Vector3.down, out var hit, 90f, ~(1 << 2)) ? hit.point.y : 0f; }
UnityEngine.Vector3 At(float x, float z, float up) => new UnityEngine.Vector3(x, G(x, z) + up, z);
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch4Director>();
var ser = new UnityEditor.SerializedObject(director);
UnityEngine.Transform T(string n) => (UnityEngine.Transform)ser.FindProperty(n).objectReferenceValue;
var lion = T("m_Lion"); var tin = T("m_TinMan"); var tree = T("m_BridgeTree"); var lands = T("m_TreeLandsAt"); var south = T("m_BridgeSouth"); var scare = T("m_Scarecrow");
var player = ((UnityEngine.Component)ser.FindProperty("m_Player").objectReferenceValue).transform;
var kal = ser.FindProperty("m_Kalidahs"); var k0 = (UnityEngine.Transform)kal.GetArrayElementAtIndex(0).objectReferenceValue; var k1 = (UnityEngine.Transform)kal.GetArrayElementAtIndex(1).objectReferenceValue;
var sb = new System.Text.StringBuilder();
foreach (var ps in UnityEngine.Object.FindObjectsByType<UnityEngine.ParticleSystem>(UnityEngine.FindObjectsSortMode.None)) if (ps.transform.parent != null && ps.transform.parent.name == "Air") ps.gameObject.SetActive(false);
foreach (var smr in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) smr.forceMatrixRecalculationPerRender = true;
var go = new UnityEngine.GameObject("TmpCam") { hideFlags = UnityEngine.HideFlags.HideAndDontSave }; var cam = go.AddComponent<UnityEngine.Camera>();
cam.fieldOfView = 45f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 800f; cam.clearFlags = UnityEngine.CameraClearFlags.Skybox;
var data = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam); data.renderPostProcessing = true; data.volumeLayerMask = 1 | (1 << 2); data.volumeTrigger = go.transform;
var rt = new UnityEngine.RenderTexture(1000, 600, 24); var tex = new UnityEngine.Texture2D(1000, 600, UnityEngine.TextureFormat.RGB24, false);
void Shoot(string name, UnityEngine.Vector3 eye, UnityEngine.Vector3 at)
{
    cam.transform.position = eye; cam.transform.LookAt(at);
    cam.targetTexture = rt; cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 1000, 600), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(dir + "/" + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex));
}
void Stand(UnityEngine.Transform t, float x, float z, float yaw) { if (t.TryGetComponent<UnityEngine.CharacterController>(out var c)) c.enabled = false; t.gameObject.SetActive(true); t.SetPositionAndRotation(At(x, z, 0f), UnityEngine.Quaternion.Euler(0f, yaw, 0f)); }
// ---- The Lion's paws against the ground (N-34's first numbers).
var la = lion.GetComponentInChildren<UnityEngine.Animator>();
Stand(lion, 1f, -22f, 0f);
UnityEngine.Transform B(UnityEngine.Transform root, string n) { foreach (var t in root.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name.EndsWith(n)) return t; return null; }
var clip = la.runtimeAnimatorController.animationClips[0];
var paws = new[] { "0_Left_Limb_3", "0_Right_Limb_3", "1_Left_Limb_3", "1_Right_Limb_3" };
int hashL = 0; la.speed = 1f; la.Update(0.001f); hashL = la.GetCurrentAnimatorStateInfo(0).fullPathHash;
var mesh = lion.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>();
float groundY = G(1f, -22f);
sb.Append("Lion, road height " + groundY.ToString("F3") + ", root y " + lion.position.y.ToString("F3") + "\n");
foreach (var phase in new[] { 0f, 0.1f, 0.25f, 0.4f, 0.5f, 0.6f, 0.75f, 0.9f })
{
    la.Play(hashL, 0, phase); la.Update(0.0001f);
    sb.Append("phase " + phase.ToString("F2") + ":");
    foreach (var p in paws) { var b = B(lion, p); if (b == null) { sb.Append(" ?"); continue; } float gy = G(b.position.x, b.position.z); sb.Append(" " + ((b.position.y - gy) * 100f).ToString("F0") + "cm"); }
    var baked = new UnityEngine.Mesh(); mesh.BakeMesh(baked, true); float low = float.MaxValue; var m2w = mesh.transform.localToWorldMatrix; foreach (var v in baked.vertices) { var w = m2w.MultiplyPoint3x4(v); if (w.y < low) low = w.y; } UnityEngine.Object.DestroyImmediate(baked);
    sb.Append(" | lowest skin above road " + ((low - groundY) * 100f).ToString("F1") + "cm\n");
}
la.Play(hashL, 0, 0.25f); la.Update(0.0001f);
Shoot("f1_lion_paws", At(4.4f, -21f, 0.5f), At(1f, -22f, 0.3f));
// ---- The Kalidahs crouched at the foot, as the hunt holds them, and on the tree.
var foot = south.position;
void Crouch(UnityEngine.Transform k, float yawTo)
{
    var a = k.GetComponentInChildren<UnityEngine.Animator>(); var pose = k.GetComponent<YBR.Gameplay.BeastLeapPose>();
    a.Rebind(); a.Update(0.0001f); a.speed = 1f;
    k.rotation = UnityEngine.Quaternion.Euler(0f, yawTo, 0f);
    pose.Crouch = 0.75f; pose.ChestDip = 10f; pose.HeadNod = 6f; var vis = k.Find("SM_Kalidah"); vis.localPosition = UnityEngine.Vector3.down * (0.75f * 0.3f); vis.localRotation = UnityEngine.Quaternion.Euler(8f, 0f, 0f);
    typeof(YBR.Gameplay.BeastLeapPose).GetMethod("LateUpdate", flag).Invoke(pose, null);
}
Stand(k0, foot.x - 2.3f, foot.z - 1.6f, 0f); Stand(k1, foot.x + 2.3f, foot.z - 1.6f, 0f); Crouch(k0, 20f); Crouch(k1, -20f);
Stand(player, foot.x, foot.z + 6f, 180f); player.position = new UnityEngine.Vector3(foot.x, lands.position.y + 0.9f, foot.z + 6f);
Stand(lion, foot.x + 5f, foot.z - 8f, 0f);
Stand(tin, foot.x + 1.5f, foot.z + 2f, 0f); Stand(scare, foot.x - 2f, foot.z + 1f, 0f);
Shoot("b1_stalk_from_tree", player.position + UnityEngine.Vector3.up * 1.5f + UnityEngine.Vector3.forward * 1.6f, foot + UnityEngine.Vector3.up * 0.9f);
Shoot("b2_stalk_side", foot + new UnityEngine.Vector3(-7f, 1.4f, 2f), foot + new UnityEngine.Vector3(0f, 0.8f, -1.6f));
Shoot("b3_stalk_profile", foot + new UnityEngine.Vector3(9.5f, 1.1f, -1.2f), foot + new UnityEngine.Vector3(2.3f, 0.7f, -1.6f));
sb.Append("Kalidahs apart " + UnityEngine.Vector3.Distance(k0.position, k1.position).ToString("F2") + " m; bounds k0 " + k0.GetComponentInChildren<UnityEngine.Renderer>().bounds.size.ToString("F2") + "\n");
k0.gameObject.SetActive(false); k1.gameObject.SetActive(false);
// ---- The road's ends.
void Road(string name, float x, float z, float dz) { var eye = At(x - 0.4f, z + dz * 3.6f, 1.6f); Shoot(name, eye, new UnityEngine.Vector3(x, eye.y - 1.6f, z)); }
Road("c1_gulf1_south", 0.9f, -14f, -1f); Road("c2_gulf1_north", 0.7f, -6.2f, 1f); Road("c3_gulf2_south", 0.5f, 12.4f, -1f); Road("c4_gulf2_north", 1f, 23.6f, 1f); Road("c5_river", 0.5f, 43f, -1f);
// ---- The dead tree standing and lying.
Stand(lion, -3f, 2f, 0f); Stand(player, 1f, 6f, 40f); Stand(tin, -2f, 3f, 0f); Stand(scare, -4f, 3f, 0f);
var stand = tree.position; var bx = lands.position.x;
Shoot("d1_standing", stand + new UnityEngine.Vector3(-9f, 2f, -13f), stand + UnityEngine.Vector3.up * 8f);
tree.SetPositionAndRotation(lands.position, tree.rotation * UnityEngine.Quaternion.Euler(92f, 0f, 0f));
var butt = new UnityEngine.Vector3(bx, lands.position.y, lands.position.z + 0.8f);
Shoot("d2_butt_and_stump", butt + new UnityEngine.Vector3(-1.2f, 1.1f, -3.4f), butt + UnityEngine.Vector3.right * 0.8f);
Shoot("d3_stump_cut", stand + new UnityEngine.Vector3(1.6f, 1.7f, -1.4f), stand + UnityEngine.Vector3.up * 0.8f);
Shoot("d5_along_walk", butt + new UnityEngine.Vector3(0f, 2.2f, -1f), butt + new UnityEngine.Vector3(0f, 0.5f, 12f));
Shoot("d6_from_gulf", butt + new UnityEngine.Vector3(-8f, 1.8f, 8f), butt + new UnityEngine.Vector3(0f, 0f, 9f));
Shoot("d7_crown_on_far_bank", butt + new UnityEngine.Vector3(-6f, 3f, 22f), butt + new UnityEngine.Vector3(0f, 0f, 17f));
// Deck against trunk top, along the walk.
var deck = (UnityEngine.GameObject)ser.FindProperty("m_BridgeDeck").objectReferenceValue; deck.SetActive(true); UnityEngine.Physics.SyncTransforms();
var logCol = tree.gameObject; sb.Append("deck y minus log top: ");
var logMesh = tree.Find("BridgeLog").GetComponent<UnityEngine.MeshFilter>().sharedMesh; var logV = logMesh.vertices; var l2w = tree.Find("BridgeLog").localToWorldMatrix; var wv = new UnityEngine.Vector3[logV.Length]; for (int i = 0; i < logV.Length; i++) wv[i] = l2w.MultiplyPoint3x4(logV[i]);
for (float z = 1f; z < 16f; z += 3f) { float top = float.MinValue; float wz = lands.position.z + 0.8f + z; foreach (var w in wv) if (UnityEngine.Mathf.Abs(w.z - wz) < 0.35f && UnityEngine.Mathf.Abs(w.x - bx) < 0.5f && w.y > top) top = w.y; float dy = UnityEngine.Physics.Raycast(new UnityEngine.Vector3(bx, 30f, wz), UnityEngine.Vector3.down, out var dh, 60f, ~(1 << 2)) ? dh.point.y : -99f; sb.Append(z.ToString("F0") + ":" + ((dy - top) * 100f).ToString("F0") + "cm "); }
sb.Append("\n");
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
