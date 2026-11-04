// Chapter 1 review, edit mode: the silver shoes hanging from Dorothy's hand and the Witch's, standing and walking (skins forced to recalculate), Toto's place at the door, and the numbers behind them. Pictures beside this script. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var folder = "D:/GameDev/YellowBrickRoad/docs/reviews/ch1-review-20261105";
const string Scene = "Assets/_Project/Scenes/Ch1_FirstDay.unity";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
var log = new System.Text.StringBuilder();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
bool async = UnityEditor.ShaderUtil.allowAsyncCompilation; UnityEditor.ShaderUtil.allowAsyncCompilation = false;   // or a shader still compiling comes out flat cyan
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch1Director>(UnityEngine.FindObjectsInactive.Include);
object F(string n) { for (var ty = director.GetType(); ty != null; ty = ty.BaseType) { var f = ty.GetField(n, flags); if (f != null) return f.GetValue(director); } return null; }
var player = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.PlayerController>().transform;
var witch = (UnityEngine.Transform)F("m_Witch"); var munchkins = (UnityEngine.Transform[])F("m_Munchkins");
var toto = ((UnityEngine.Component)F("m_Toto")).transform; var house = (UnityEngine.Transform)F("m_House"); var hand = (UnityEngine.Transform)F("m_Hand");
var shoes = (UnityEngine.GameObject)F("m_ShoesOnTable");
witch.gameObject.SetActive(true); foreach (var m in munchkins) m.gameObject.SetActive(true);
log.AppendLine($"Dorothy's hand {(hand != null ? hand.name : "NULL")}, scale {hand?.lossyScale.x:F3}");
var wa = witch.GetComponentInChildren<UnityEngine.Animator>();
log.AppendLine($"Witch animator human {wa != null && wa.isHuman}, right hand {(wa != null && wa.isHuman ? wa.GetBoneTransform(UnityEngine.HumanBodyBones.RightHand)?.name : "none")}");
shoes.SetActive(true);
var sb = shoes.GetComponentInChildren<UnityEngine.Renderer>().bounds; log.AppendLine($"shoes size {sb.size:F3}, origin to centre {(sb.center - shoes.transform.position):F3}");
foreach (var who in new[] { player, witch, munchkins[0], munchkins[1], munchkins[2] })
{
    UnityEngine.Bounds? b = null;
    foreach (var r in who.GetComponentsInChildren<UnityEngine.Renderer>()) if (r.enabled && r.gameObject.activeInHierarchy) { if (b == null) b = r.bounds; else { var e = b.Value; e.Encapsulate(r.bounds); b = e; } }
    log.AppendLine($"{who.name}: height {b?.size.y:F2} m");
}
const int solid = ~(1 << 2);
var sniff = house.TransformPoint(new UnityEngine.Vector3(1.2f, 0f, -1.5f));
bool ground = UnityEngine.Physics.Raycast(sniff + UnityEngine.Vector3.up * 1f, UnityEngine.Vector3.down, out var hit, 3f, solid, UnityEngine.QueryTriggerInteraction.Ignore);
bool clear = ground && !UnityEngine.Physics.CheckCapsule(hit.point + UnityEngine.Vector3.up * 0.25f, hit.point + UnityEngine.Vector3.up * 0.4f, 0.2f, solid, UnityEngine.QueryTriggerInteraction.Ignore);
var inside = (YBR.Gameplay.Interactable)F("m_DoorInside");
log.AppendLine($"Toto's place at the door: floor {ground}, room {clear}, {UnityEngine.Vector3.Distance(sniff, inside.transform.position):F2} m from the door's spot");
var line = (UnityEngine.Transform)F("m_TreeLine");
foreach (var stand in (UnityEngine.Transform[])F("m_CastStands"))
    log.AppendLine($"  tree line to {stand.name}: {UnityEngine.Vector3.Distance(line.position, stand.position):F1} m, {UnityEngine.Vector3.Distance(line.position, stand.position) / 1.5f:F1} s; over ground {stand.position.y - YBR.Gameplay.OzLand.GroundHeight(stand.position.x, stand.position.z):F2}");
foreach (var sk in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) sk.forceMatrixRecalculationPerRender = true;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.fieldOfView = 30f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 500f;
const int W = 420, H = 420, Cols = 6, Rows = 2;
var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var sheet = new UnityEngine.Texture2D(W * Cols, H * Rows, UnityEngine.TextureFormat.RGB24, false);
var spot = new UnityEngine.Vector3(0f, 0f, -11f); spot.y = YBR.Gameplay.OzLand.GroundHeight(spot.x, spot.z) + 0.06f;
var everyone = new System.Collections.Generic.List<UnityEngine.Transform> { player, witch, toto }; everyone.AddRange(munchkins);
void Render() { cam.targetTexture = rt; cam.Render(); cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null; }
var carried = shoes.AddComponent<YBR.Gameplay.CarriedBasket>();
void Row(int row, UnityEngine.Transform who, UnityEngine.Transform grip, float speed, float feetBelow, float wider)
{
    foreach (var e in everyone) e.position = new UnityEngine.Vector3(40f, -30f, 40f);
    var a = who.GetComponentInChildren<UnityEngine.Animator>();
    float lift = who.TryGetComponent<UnityEngine.CapsuleCollider>(out var capsule) ? capsule.height * 0.5f : 0f;
    who.position = spot + UnityEngine.Vector3.up * lift; who.rotation = UnityEngine.Quaternion.identity;
    a.Rebind(); a.Update(0f);
    bool has = a.parameters.Any(p => p.name == "Speed");
    const float dt = 1f / 30f;
    for (int c = 0; c < Cols; c++)
    {
        float v = c == 0 ? 0f : speed;
        for (int k = 0; k < (c <= 1 ? 40 : 5); k++) { if (has) a.SetFloat("Speed", v); a.Update(dt); }
        carried.Hold(grip, who, 0.13f, feetBelow, wider);
        var look = spot + UnityEngine.Vector3.up * 0.85f;
        go.transform.position = look + new UnityEngine.Vector3(c % 2 == 0 ? 3.6f : 3.0f, 0.2f, c % 2 == 0 ? -2.4f : 2.8f); go.transform.LookAt(look);
        Render();
        sheet.SetPixels(W * c, H * (Rows - 1 - row), W, H, tex.GetPixels());
        log.AppendLine($"{who.name} col {c}: shoes {shoes.transform.position - spot:F2}, hand {grip.position - spot:F2}, apart {UnityEngine.Vector3.Distance(shoes.transform.position, grip.position):F2}");
    }
}
Row(0, player, player.GetComponentInChildren<UnityEngine.Animator>().GetBoneTransform(UnityEngine.HumanBodyBones.RightHand), 1.4f, 0f, 0f);
Row(1, witch, wa.GetBoneTransform(UnityEngine.HumanBodyBones.RightHand), 1.1f, witch.GetComponent<UnityEngine.CapsuleCollider>().height * 0.5f, 0.04f);
System.IO.File.WriteAllBytes(folder + "/shoes_in_hand.jpg", sheet.EncodeToJPG(88));
UnityEngine.Object.DestroyImmediate(carried); shoes.SetActive(false);
// Toto at the door, as she first sees the room.
foreach (var e in everyone) e.position = new UnityEngine.Vector3(40f, -30f, 40f);
toto.position = hit.point; toto.rotation = UnityEngine.Quaternion.LookRotation(house.TransformDirection(new UnityEngine.Vector3(-1.2f, 0f, -1.1f)));
var sw = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.HouseShellSwap>(UnityEngine.FindObjectsInactive.Include);
if (sw != null) typeof(YBR.Gameplay.HouseShellSwap).GetMethod("Apply", flags).Invoke(sw, new object[] { true });
cam.fieldOfView = 55f; cam.nearClipPlane = 0.03f;
go.transform.position = house.TransformPoint(new UnityEngine.Vector3(0.2f, 1.5f, 1.4f)); go.transform.LookAt(house.TransformPoint(new UnityEngine.Vector3(0.6f, 0.5f, -2f)));
Render(); System.IO.File.WriteAllBytes(folder + "/toto_at_door.jpg", tex.EncodeToJPG(90));
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(sheet);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
UnityEditor.ShaderUtil.allowAsyncCompilation = async;
System.IO.File.WriteAllText(folder + "/result.txt", log.ToString());
return log.ToString();
