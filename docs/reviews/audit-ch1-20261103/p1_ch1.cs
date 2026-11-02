// Chapter 1 audit: every beat's view at the player's own camera height, one picture each, into <tag>/ beside this script; and the placeholder list. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var tag = System.IO.File.ReadAllText("D:/GameDev/_eval/p1_ch1_tag.txt").Trim();
var folder = "D:/GameDev/YellowBrickRoad/docs/reviews/audit-ch1-20261103/" + tag;
System.IO.Directory.CreateDirectory(folder);
const string Scene = "Assets/_Project/Scenes/Ch1_FirstDay.unity";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
var log = new System.Text.StringBuilder();
var all = UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
UnityEngine.Transform Named(string n) => all.FirstOrDefault(t => t.name == n);
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch1Director>(UnityEngine.FindObjectsInactive.Include);
object F(string n) { for (var ty = director.GetType(); ty != null; ty = ty.BaseType) { var f = ty.GetField(n, flags); if (f != null) return f.GetValue(director); } return null; }
var player = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.PlayerController>().transform;
var door = Named("HS_Door"); var shell = Named("HouseExterior"); var root = shell.parent;
var swap = root.GetComponent<YBR.Gameplay.HouseShellSwap>();
var apply = typeof(YBR.Gameplay.HouseShellSwap).GetMethod("Apply", flags);
var grade = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.ColorGrade>();
grade.GetComponent<UnityEngine.Rendering.Volume>().profile.TryGet(out UnityEngine.Rendering.Universal.ColorAdjustments adj);
adj.saturation.value = YBR.Narrative.Ch1DoorLight.k_OzSaturation;
door.localRotation = UnityEngine.Quaternion.Euler(0f, 100f, 0f);
foreach (var sk in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) sk.forceMatrixRecalculationPerRender = true;
var stands = (UnityEngine.Transform[])F("m_CastStands"); var witch = (UnityEngine.Transform)F("m_Witch"); var munchkins = (UnityEngine.Transform[])F("m_Munchkins");
var toto = ((UnityEngine.Component)F("m_Toto")).transform;
var corner = ((UnityEngine.Component)F("m_Corner")).transform;
log.AppendLine($"house root {root.position:F2}, door {door.position:F2}, corner {corner.position:F2}");
foreach (var s in (System.Collections.IEnumerable)F("m_LookAround")) { var c = (UnityEngine.Component)s; log.AppendLine($"look {c.name} {c.transform.position:F2}"); }
foreach (var a in UnityEngine.Object.FindObjectsByType<UnityEngine.Animator>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) if (a.runtimeAnimatorController != null && a.gameObject.activeInHierarchy) { a.Rebind(); a.Update(0f); }
float G(float x, float z) => YBR.Gameplay.OzLand.GroundHeight(x, z);
UnityEngine.Vector3 At(float x, float y, float z) => new UnityEngine.Vector3(x, G(x, z) + y, z);
void Her(float x, float z, UnityEngine.Vector3 look) { var p = At(x, 0.02f, z); player.position = p; player.rotation = UnityEngine.Quaternion.LookRotation(UnityEngine.Vector3.ProjectOnPlane(look - p, UnityEngine.Vector3.up)); }
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.nearClipPlane = 0.08f; cam.farClipPlane = 900f; cam.fieldOfView = 60f;
const int W = 1280, H = 720;
var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 at, float fov = 60f)
{
    cam.fieldOfView = fov; go.transform.position = from; go.transform.LookAt(at);
    foreach (var air in UnityEngine.Object.FindObjectsByType<YBR.Narrative.OzAir>(UnityEngine.FindObjectsSortMode.None)) air.SimulateAround(from + go.transform.forward * 4f, 25f);
    cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(folder + "/" + name + ".jpg", tex.EncodeToJPG(88));
    float lum = 0f, sat = 0f; var px = tex.GetPixels(); foreach (var p in px) { lum += p.grayscale; float mx = UnityEngine.Mathf.Max(p.r, p.g, p.b), mn = UnityEngine.Mathf.Min(p.r, p.g, p.b); sat += mx > 0f ? (mx - mn) / mx : 0f; }
    log.AppendLine($"{name}: lum {lum / px.Length:F3} sat {sat / px.Length:F3}");
}
var hide = (UnityEngine.Transform)F("m_Witch"); hide.gameObject.SetActive(false); foreach (var m0 in (UnityEngine.Transform[])F("m_Munchkins")) m0.gameObject.SetActive(false);
foreach (var spot in (System.Collections.IEnumerable)F("m_Villagers")) ((UnityEngine.Component)spot).transform.parent.gameObject.SetActive(false);
// The door: settled from the room, then the first steps out.
apply.Invoke(swap, new object[] { true });
player.position = root.TransformPoint(new UnityEngine.Vector3(-0.15f, 0.25f, -1.35f)); player.rotation = UnityEngine.Quaternion.LookRotation(root.TransformDirection(UnityEngine.Vector3.back));
Shot("01_door_room", root.TransformPoint(new UnityEngine.Vector3(0.45f, 1.6f, 0.75f)), root.TransformPoint(new UnityEngine.Vector3(-0.05f, 1.25f, -3f)));
Shot("02_door_close", root.TransformPoint(new UnityEngine.Vector3(0.05f, 1.55f, -1.0f)), root.TransformPoint(new UnityEngine.Vector3(0f, 1.2f, -5f)));
apply.Invoke(swap, new object[] { false });
Her(0f, -6.5f, new UnityEngine.Vector3(0f, 0f, -12f));
Shot("03_out_south", At(0f, 1.75f, -3.6f), At(0f, 1.0f, -14f));
Shot("04_out_east", At(0f, 1.75f, -3.6f), At(12f, 2.2f, -7f));
Shot("05_out_west", At(0f, 1.75f, -3.6f), At(-12f, 1.2f, -9f));
Her(0f, -8.5f, new UnityEngine.Vector3(0f, 0f, -14f));
Shot("06_yard", At(0.3f, 2.0f, -4.2f), At(0f, 0.8f, -14f));
// The plaza and the three roads.
Her(0f, -11f, new UnityEngine.Vector3(0f, 0f, -20f));
Shot("07_plaza_top", At(0f, 15f, -22f), At(0f, 0f, -10.5f));
Shot("08_plaza_low", At(1.5f, 1.8f, -18.5f), At(0f, 0.4f, -9f));
Shot("09_plaza_n", At(0f, 1.8f, -11f), At(0f, 1f, 5f)); Shot("10_plaza_e", At(0f, 1.8f, -11f), At(16f, 1f, -11f));
Shot("11_plaza_s", At(0f, 1.8f, -11f), At(0f, 1f, -27f)); Shot("12_plaza_w", At(0f, 1.8f, -11f), At(-16f, 1f, -11f));
// Flowers, brook, birds.
var flowers = all.First(t => t.name == "Flowers" && t.GetComponent<YBR.Gameplay.Interactable>() != null).position;
Her(flowers.x + 1.5f, flowers.z - 1.5f, flowers);
Shot("13_flowers", At(flowers.x + 4.3f, 2.1f, flowers.z - 4.3f), flowers + UnityEngine.Vector3.up * 0.5f);
Her(9f, 2f, At(11f, 0f, 4f));
Shot("14_brook_wide", At(5.6f, 2.3f, -1f), At(13.5f, 0f, 6f));
Shot("15_brook_close", At(9.3f, 1.3f, 1.5f), At(12f, -0.4f, 5f));
Shot("16_brook_low", At(11.2f, 0.05f, 0.2f), At(13.5f, -0.3f, -5f));
var watch = At(8f, 0f, -9f); player.position = watch;
var birdBits = (UnityEngine.Transform[])F("m_Birds"); var bc = UnityEngine.Vector3.zero; foreach (var b in birdBits) bc += b.position; bc = bc / birdBits.Length + UnityEngine.Vector3.up * 0.1f;
UnityEngine.Vector3 Flat(UnityEngine.Vector3 v) => UnityEngine.Vector3.ProjectOnPlane(v, UnityEngine.Vector3.up);
player.rotation = UnityEngine.Quaternion.LookRotation(Flat(bc - watch));
var pivot = watch + UnityEngine.Vector3.up * 1.2f; var aim = UnityEngine.Quaternion.Euler(0f, 18f, 0f) * Flat(bc - pivot).normalized + UnityEngine.Vector3.up * UnityEngine.Mathf.Tan(25f * UnityEngine.Mathf.Deg2Rad);
Shot("17_birds", pivot - aim.normalized * 1.8f, pivot + aim);
Shot("18_tree", At(2f, 2f, -13f), At(11f, 3.5f, -3.5f));
// The Witch and the Munchkins.
witch.gameObject.SetActive(true); witch.SetPositionAndRotation(stands[0].position, UnityEngine.Quaternion.LookRotation(Flat(watch - stands[0].position)));
for (int i = 0; i < munchkins.Length; i++) { munchkins[i].gameObject.SetActive(true); munchkins[i].SetPositionAndRotation(stands[i + 1].position, UnityEngine.Quaternion.LookRotation(Flat(watch - stands[i + 1].position))); }
toto.position = stands[munchkins.Length + 1].position;
player.rotation = UnityEngine.Quaternion.LookRotation(Flat(stands[0].position - watch));
foreach (var a in new[] { witch }.Concat(munchkins).SelectMany(m => m.GetComponentsInChildren<UnityEngine.Animator>())) if (a.runtimeAnimatorController != null) { a.Rebind(); a.Update(0f); }
var toThem = UnityEngine.Quaternion.Euler(0f, 30f, 0f) * Flat(stands[0].position - watch).normalized;   // the game's view (k_MeetViewYaw)
Shot("19_meet", watch - toThem * 5.2f + UnityEngine.Vector3.up * 2.2f, stands[0].position + UnityEngine.Vector3.up * 0.3f);
Shot("20_meet_side", At(6.2f, 1.5f, -14.2f), At(6.5f, 1f, -7.5f), 45f);
Shot("21_meet_close", watch - toThem * 1.8f + UnityEngine.Vector3.up * 1.5f, stands[0].position + UnityEngine.Vector3.up * 0.2f, 50f);
// The corner with the feet and the shoes.
var cp = corner.position;
var outward = Flat(cp - root.position).normalized;
Her(cp.x + outward.x * 1.2f, cp.z + outward.z * 1.2f, cp);
foreach (var o in new[] { "m_WitchFeet", "m_CornerShoes" }) { var v = F(o); var g = v as UnityEngine.GameObject; if (g == null && v is UnityEngine.Component cc) g = cc.gameObject; if (g != null) g.SetActive(true); }
Shot("22_corner", cp + outward * 3.2f + UnityEngine.Vector3.up * 1.6f, cp + UnityEngine.Vector3.up * 0.2f);
Shot("23_feet_close", cp + outward * 1.3f + UnityEngine.Vector3.up * 0.7f, cp + UnityEngine.Vector3.up * 0.05f);
witch.gameObject.SetActive(false); foreach (var m in munchkins) m.gameObject.SetActive(false);
// The Munchkin house by the road; the three look cameras.
Her(-22f, 16f, At(-24f, 0f, 22f));
Shot("24_house", At(-20f, 2.0f, 12f), At(-24f, 1.5f, 22f));
Shot("25_house_garden", At(-27f, 1.7f, 17.5f), At(-24f, 1f, 22f));
Her(1.5f, -14f, new UnityEngine.Vector3(10f, 1f, 8f));
Shot("26_far", At(-6f, 5.5f, -24f), At(10f, 1.5f, 8f));
Shot("27_story", At(5.4f, 1.55f, -13.2f), At(1f, 1.6f, -2f));
Shot("28_detail", At(-4.5f, 1.0f, -9f), At(-0.5f, 0.8f, -13f));
Shot("29_front_of_house", At(0.3f, 1.8f, -14f), At(0f, 2.0f, -3f));
// The woods' edge, for light under the crowns.
Shot("30_wood_e", At(20f, 1.8f, -22f), At(38f, 3f, -28f)); Shot("31_wood_w", At(-16f, 1.8f, -20f), At(-34f, 3f, -22f));
// Placeholders: primitive meshes in the scene, by parent; and the sizes.
var prim = new System.Collections.Generic.Dictionary<string, int>();
foreach (var f in UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.MeshFilter>())
{
    if (!f.gameObject.scene.IsValid() || f.sharedMesh == null) continue;
    var m = f.sharedMesh.name; if (m != "Cube" && m != "Sphere" && m != "Cylinder" && m != "Capsule" && m != "Plane" && m != "Quad") continue;
    var rend = f.GetComponent<UnityEngine.Renderer>();
    var key = (f.transform.parent != null ? f.transform.parent.name + "/" : "") + f.name + " [" + m + (rend != null && rend.enabled ? "" : " off") + "]"; prim.TryGetValue(key, out int n); prim[key] = n + 1;
}
log.AppendLine("-- primitives");
foreach (var kv in prim.OrderBy(k => k.Key)) log.AppendLine($"{kv.Key} x{kv.Value}");
log.AppendLine("-- heights");
foreach (var t in new[] { player, witch }.Concat(munchkins).Concat(new[] { toto })) { bool was = t.gameObject.activeSelf; t.gameObject.SetActive(true); var rs = t.GetComponentsInChildren<UnityEngine.Renderer>().Where(r => !(r is UnityEngine.ParticleSystemRenderer)).ToArray(); if (rs.Length > 0) { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); log.AppendLine($"{t.name} {b.size.y:F2} m tall, feet {b.min.y - G(t.position.x, t.position.z):F2} over ground"); } t.gameObject.SetActive(was); }
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
System.IO.File.WriteAllText(folder + "/log.txt", log.ToString());
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
return "written";
