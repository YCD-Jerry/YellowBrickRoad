// ART-229's reference pictures from the real scene: the three Munchkins as built, the blue-domed house with its fence and sunflowers, Dorothy in her Oz dress with the basket, Toto, the road. Beside this script. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var folder = "D:/GameDev/YellowBrickRoad/SourceArt/concept/ref/ART-229";
const string Scene = "Assets/_Project/Scenes/Ch1_FirstDay.unity";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch1Director>(UnityEngine.FindObjectsInactive.Include);
object F(string n) { for (var ty = director.GetType(); ty != null; ty = ty.BaseType) { var f = ty.GetField(n, flags); if (f != null) return f.GetValue(director); } return null; }
var log = new System.Text.StringBuilder();
var player = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.PlayerController>().transform;
var munchkins = (UnityEngine.Transform[])F("m_Munchkins");
var toto = ((UnityEngine.Component)F("m_Toto")).transform;
var witch = (UnityEngine.Transform)F("m_Witch"); witch.gameObject.SetActive(false);
foreach (var spot in (System.Collections.IEnumerable)F("m_Villagers")) ((UnityEngine.Component)spot).transform.parent.gameObject.SetActive(false);
// Dorothy as she walks here: her Oz body, the bonnet, the basket in hand if the scene can show it.
var oz = player.Find("BodyOz"); var kansas = player.Find("Body");
if (oz != null) { oz.gameObject.SetActive(true); if (kansas != null) kansas.gameObject.SetActive(false); }
var bonnet = F("m_Bonnet") as UnityEngine.GameObject; bool hasBonnet = (UnityEngine.Object)bonnet != null; if (hasBonnet) bonnet.SetActive(true);
log.AppendLine("bonnet: " + hasBonnet + ", BodyOz: " + (oz != null));
foreach (var sk in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) sk.forceMatrixRecalculationPerRender = true;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.nearClipPlane = 0.08f; cam.farClipPlane = 600f;
const int W = 1400, H = 1000;
var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 at, float fov)
{
    cam.fieldOfView = fov; go.transform.position = from; go.transform.LookAt(at);
    cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes($"{folder}/{name}.jpg", tex.EncodeToJPG(90));
}
float G(float x, float z) => YBR.Gameplay.OzLand.GroundHeight(x, z);
UnityEngine.Vector3 At(float x, float y, float z) => new UnityEngine.Vector3(x, G(x, z) + y, z);
void Idle(UnityEngine.Transform t) { foreach (var a in t.GetComponentsInChildren<UnityEngine.Animator>()) if (a.runtimeAnimatorController != null) { a.Rebind(); a.Update(0f); } }
// Out of the way, then one at a time, on the plain bricks.
foreach (var m in munchkins) { m.gameObject.SetActive(false); }
player.position = At(-40f, -5f, 40f); toto.position = At(-40f, -5f, 42f);
var plinth = At(9.5f, 0f, -12f); // open grass by the blue road
for (int i = 0; i < munchkins.Length; i++)
{
    var m = munchkins[i]; m.gameObject.SetActive(true); Idle(m);
    float lift = m.TryGetComponent<UnityEngine.CapsuleCollider>(out var c) ? c.height * 0.5f : 0.74f;
    m.position = plinth + UnityEngine.Vector3.up * lift; m.rotation = UnityEngine.Quaternion.Euler(0f, 200f, 0f);
    foreach (var a in m.GetComponentsInChildren<UnityEngine.Animator>()) if (a.runtimeAnimatorController != null) { a.SetFloat("Speed", 0f); a.Update(0.1f); }
    Shot($"ref_munchkin_{i + 1}_front", plinth + new UnityEngine.Vector3(-0.85f, 1.05f, -2.5f), plinth + UnityEngine.Vector3.up * 0.82f, 42f);
    m.rotation = UnityEngine.Quaternion.Euler(0f, 110f, 0f);
    Shot($"ref_munchkin_{i + 1}_side", plinth + new UnityEngine.Vector3(-0.85f, 1.05f, -2.5f), plinth + UnityEngine.Vector3.up * 0.82f, 42f);
    m.gameObject.SetActive(false);
}
// All three together, as a group, for proportion against Dorothy.
var group = At(9.5f, 0f, -12f);
for (int i = 0; i < munchkins.Length; i++) { var m = munchkins[i]; m.gameObject.SetActive(true); Idle(m); float lift = m.TryGetComponent<UnityEngine.CapsuleCollider>(out var c) ? c.height * 0.5f : 0.74f; var p = group + new UnityEngine.Vector3(-0.9f + i * 0.9f, 0f, 0f); p.y = G(p.x, p.z); m.position = p + UnityEngine.Vector3.up * lift; m.rotation = UnityEngine.Quaternion.Euler(0f, 180f, 0f); }
{ var p = group + new UnityEngine.Vector3(2f, 0f, -0.2f); p.y = G(p.x, p.z) + 0.02f; player.position = p; player.rotation = UnityEngine.Quaternion.Euler(0f, 195f, 0f); Idle(player); var q = group + new UnityEngine.Vector3(2.9f, 0f, -0.4f); q.y = G(q.x, q.z); toto.position = q; toto.rotation = UnityEngine.Quaternion.Euler(0f, 240f, 0f); Idle(toto); }
Shot("ref_cast_together", group + new UnityEngine.Vector3(0.6f, 1.2f, -5.2f), group + new UnityEngine.Vector3(0.6f, 0.75f, 0f), 42f);
foreach (var m in munchkins) m.gameObject.SetActive(false);
// Dorothy alone, front, side, back; Toto is in the picture above.
player.rotation = UnityEngine.Quaternion.Euler(0f, 180f, 0f); toto.position = At(-40f, -5f, 42f);
var her = player.position;
Shot("ref_dorothy_oz_front", her + new UnityEngine.Vector3(0f, 1.05f, -2.5f), her + UnityEngine.Vector3.up * 0.8f, 40f);
Shot("ref_dorothy_oz_side", her + new UnityEngine.Vector3(2.5f, 1.05f, 0f), her + UnityEngine.Vector3.up * 0.8f, 40f);
Shot("ref_dorothy_oz_back", her + new UnityEngine.Vector3(0f, 1.05f, 2.5f), her + UnityEngine.Vector3.up * 0.8f, 40f);
player.position = At(-40f, -5f, 40f);
// The house with its blue fence and sunflowers: from the path, and from each side.
Shot("ref_house_front", At(-24f, 1.4f, 11.5f), At(-24f, 1.5f, 22f), 45f);
Shot("ref_house_oblique", At(-19.5f, 1.6f, 14.5f), At(-24f, 1.3f, 21f), 50f);
Shot("ref_fence_close", At(-20.5f, 1.1f, 15.2f), At(-21.5f, 0.6f, 17.9f), 45f);
// A farm by the yellow road: house, fence, wheat, sunflowers, the road, what the page shows.
var farm = all_farm();
UnityEngine.Vector3 all_farm() { var t = UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None).Where(x => x.name == "MunchkinHouse" && x.position.z < -40f).OrderByDescending(x => x.position.z).FirstOrDefault(); return t != null ? t.position : At(5f, 0f, -70f); }
log.AppendLine($"farm house at {farm:F1}");
var road = new UnityEngine.Vector2(4f, farm.z);
Shot("ref_farm_from_road", At(road.x, 1.5f, farm.z - 9f), new UnityEngine.Vector3(farm.x, farm.y + 1.2f, farm.z), 55f);
Shot("ref_road_south", At(road.x, 1.5f, farm.z + 6f), At(road.x, 0.8f, farm.z - 22f), 60f);
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
return log.ToString();
