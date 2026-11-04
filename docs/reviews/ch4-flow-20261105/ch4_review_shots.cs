// Chapter 4 as a player's camera sees it: edit mode, the chapter's own light. For the self-review; nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity");
var dir = "D:/GameDev/YellowBrickRoad/docs/reviews/ch4-flow-20261105/shots"; System.IO.Directory.CreateDirectory(dir);
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch4Director>(); var ser = new UnityEditor.SerializedObject(d);
T Get<T>(string f) where T : class => ser.FindProperty(f).objectReferenceValue as T;
foreach (var s in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) s.forceMatrixRecalculationPerRender = true;
var south = Get<UnityEngine.Transform>("m_BridgeSouth").position; var north = Get<UnityEngine.Transform>("m_BridgeNorth").position; var deck = Get<UnityEngine.GameObject>("m_BridgeDeck"); var tree = Get<UnityEngine.Transform>("m_BridgeTree"); var lands = Get<UnityEngine.Transform>("m_TreeLandsAt"); var near = Get<UnityEngine.MeshFilter>("m_TreeNear"); var lying = Get<UnityEngine.Mesh>("m_TreeLying"); var exit = Get<UnityEngine.Transform>("m_ForestExit"); var lion = Get<UnityEngine.Transform>("m_Lion"); var ditch = Get<UnityEngine.Transform>("m_DitchEdge1"); var growl = Get<UnityEngine.Transform>("m_GrowlSpot"); var roar = Get<UnityEngine.Transform>("m_RoarSpot");
var k0 = (UnityEngine.Transform)ser.FindProperty("m_Kalidahs").GetArrayElementAtIndex(0).objectReferenceValue;
var dor = ((UnityEngine.Component)ser.FindProperty("m_Player").objectReferenceValue).transform;
UnityEngine.Physics.SyncTransforms();
var cam = UnityEngine.Camera.main; var brain = cam.GetComponent<Unity.Cinemachine.CinemachineBrain>(); if (brain != null) brain.enabled = false;
var rt = new UnityEngine.RenderTexture(1280, 720, 24, UnityEngine.RenderTextureFormat.ARGB32); var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false);
float Y(float x, float z) => UnityEngine.Physics.Raycast(new UnityEngine.Vector3(x, 40f, z), UnityEngine.Vector3.down, out var h, 90f, ~(1 << 2)) ? h.point.y : 0f;
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 look, float fov = 50f)
{ cam.transform.position = from; cam.transform.LookAt(look); cam.fieldOfView = fov; cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null; System.IO.File.WriteAllBytes(dir + "/" + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); }
UnityEngine.Vector3 P(float x, float z, float up) => new UnityEngine.Vector3(x, Y(x, z) + up, z);
dor.gameObject.SetActive(true);
Shot("1_dark_road", P(roar.position.x, roar.position.z - 10f, 1.8f), P(roar.position.x, roar.position.z + 6f, 1.2f));
lion.position = P(ditch.position.x + 2f, ditch.position.z + 5f, 0f);
Shot("2_lion_on_road", P(ditch.position.x, ditch.position.z - 3f, 1.7f), lion.position + UnityEngine.Vector3.up * 0.9f);
Shot("3_first_gulf", P(ditch.position.x - 1f, ditch.position.z - 4f, 2f), P(ditch.position.x, ditch.position.z + 14f, 0.5f));
Shot("4_growl_woods", P(growl.position.x, growl.position.z - 4f, 1.7f), P(growl.position.x + 2f, growl.position.z + 10f, 1.5f));
Shot("5_tree_standing", P(south.x - 3f, south.z - 9f, 1.8f), tree.position + UnityEngine.Vector3.up * 5f, 55f);
tree.SetPositionAndRotation(lands.position, tree.rotation * UnityEngine.Quaternion.Euler(92f, 0f, 0f)); near.sharedMesh = lying; deck.SetActive(true); foreach (var g in ser.FindProperty("m_Gates").objectReferenceValue == null ? new UnityEngine.Object[0] : new UnityEngine.Object[0]) { }
UnityEngine.Physics.SyncTransforms();
Shot("6_bridge_from_south", P(south.x, south.z - 4f, 1.9f), P(south.x, north.z, 1f));
k0.gameObject.SetActive(true); k0.SetPositionAndRotation(new UnityEngine.Vector3(south.x, Y(south.x, south.z + 9f), south.z + 9f), UnityEngine.Quaternion.identity); var ka = k0.GetComponentInChildren<UnityEngine.Animator>(); ka.Rebind(); ka.Play(UnityEngine.Animator.StringToHash("Stalk"), 0, 0.3f); ka.Update(0.0001f);
Shot("7_kalidah_on_tree_from_north", P(south.x + 1.6f, north.z - 6f, 1.7f), k0.position + UnityEngine.Vector3.up * 1f);
Shot("8_gulf_from_side", P(south.x + 16f, south.z + 8f, 3f), k0.position + UnityEngine.Vector3.up * 0.5f, 45f);
// The blow: fixed steps of the pose, side on.
{ var pose = k0.GetComponent<YBR.Gameplay.BeastLeapPose>(); var late = typeof(YBR.Gameplay.BeastLeapPose).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); var at = new UnityEngine.Vector3(south.x, Y(south.x, south.z - 6f), south.z - 6f); k0.SetPositionAndRotation(at, UnityEngine.Quaternion.identity); var sheet = new UnityEngine.Texture2D(640 * 5, 360, UnityEngine.TextureFormat.RGB24, false); var small = new UnityEngine.RenderTexture(640, 360, 24); var one = new UnityEngine.Texture2D(640, 360, UnityEngine.TextureFormat.RGB24, false); ka.Play(UnityEngine.Animator.StringToHash("Idle"), 0, 0f); ka.Update(0.0001f); int shotI = 0; foreach (var (rise, paw) in new[] { (0f, 0f), (0.5f, 18f), (1f, 36f), (1f, 0f), (1f, -42f) }) { k0.SetPositionAndRotation(at + UnityEngine.Vector3.up * (0.15f * rise), UnityEngine.Quaternion.Euler(-12f * rise, 0f, 0f)); pose.ForeReach = 30f * rise; pose.HeadNod = 30f * rise; pose.HindReach = 10f * rise; pose.PawStrike = paw; ka.Update(0.0001f); late.Invoke(pose, null); cam.transform.position = at + new UnityEngine.Vector3(7.5f, 1.8f, 1f); cam.transform.LookAt(at + UnityEngine.Vector3.up * 1.6f); cam.fieldOfView = 35f; cam.targetTexture = small; cam.Render(); UnityEngine.RenderTexture.active = small; one.ReadPixels(new UnityEngine.Rect(0, 0, 640, 360), 0, 0); one.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null; sheet.SetPixels(640 * shotI++, 0, 640, 360, one.GetPixels()); } sheet.Apply(); System.IO.File.WriteAllBytes(dir + "/blow_sheet.png", UnityEngine.ImageConversion.EncodeToPNG(sheet)); pose.ForeReach = pose.HeadNod = pose.HindReach = pose.PawStrike = 0f; }
Shot("9_river", P(exit.position.x, exit.position.z - 1f, 1.7f), P(exit.position.x, exit.position.z + 60f, 2f)); Shot("9b_river_bank", P(exit.position.x + 7f, exit.position.z + 0.5f, 1.7f), P(exit.position.x - 2f, exit.position.z + 6f, -0.8f), 60f);
UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return "shots";
