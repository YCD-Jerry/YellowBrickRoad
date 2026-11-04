// Head of ch4_review_shots.cs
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
// The dead tree (ART-234) in its place: numbers first, then the player's views.
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var fit = new System.Text.StringBuilder();
var z0 = south.z + 2.6f; var x0 = south.x; var stumpT = UnityEngine.GameObject.Find("BridgeStump").transform; var logT = near.transform;
var verts = near.sharedMesh.vertices; var stumpVerts = stumpT.GetComponent<UnityEngine.MeshFilter>().sharedMesh.vertices;
UnityEngine.Bounds Ring(UnityEngine.Vector3[] vs, UnityEngine.Transform t, float yFrom, float yTo) { var b = new UnityEngine.Bounds(); bool any = false; foreach (var v in vs) { var w = t.TransformPoint(v); if (w.y < yFrom || w.y > yTo) continue; if (!any) { b = new UnityEngine.Bounds(w, UnityEngine.Vector3.zero); any = true; } else b.Encapsulate(w); } return b; }
UnityEngine.Physics.SyncTransforms();
var cutY = logT.position.y; var logRing = Ring(verts, logT, cutY - 0.02f, cutY + 0.05f); var stumpTop = Ring(stumpVerts, stumpT, cutY - 0.05f, cutY + 0.02f);
fit.Append("Standing: cut y " + cutY.ToString("F3") + "; log ring centre " + logRing.center.ToString("F3") + " size " + logRing.size.ToString("F2") + "; stump rim centre " + stumpTop.center.ToString("F3") + " size " + stumpTop.size.ToString("F2") + "; offset " + (new UnityEngine.Vector2(logRing.center.x, logRing.center.z) - new UnityEngine.Vector2(stumpTop.center.x, stumpTop.center.z)).magnitude.ToString("F3") + " m\n");
var heightOfLog = logT.TransformPoint(new UnityEngine.Vector3(0f, 19.16f, 0f)).y - stumpT.position.y; fit.Append("Standing tree height " + heightOfLog.ToString("F2") + " m; stump solid at " + stumpT.position.ToString("F2") + "\n");
Shot("tree_a_stump_standing", new UnityEngine.Vector3(stumpT.position.x - 2.4f, stumpT.position.y + 1.7f, stumpT.position.z - 2.6f), stumpT.position + UnityEngine.Vector3.up * 0.9f, 55f);
Shot("tree_b_standing_whole", P(stumpT.position.x - 5f, stumpT.position.z - 14f, 1.7f), stumpT.position + UnityEngine.Vector3.up * 7f, 62f);
// The ground without the deck, then lying.
var groundAt = new System.Collections.Generic.Dictionary<int, float>(); for (int i = 0; i <= 20; i++) groundAt[i] = Y(x0, z0 + i);
tree.SetPositionAndRotation(lands.position, tree.rotation * UnityEngine.Quaternion.Euler(92f, 0f, 0f)); near.sharedMesh = lying; deck.SetActive(true); foreach (var g in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsSortMode.None)) if (g.name.Contains("Gate") && g.parent != null && g.parent.name.Contains("Gulf2")) g.gameObject.SetActive(false);
UnityEngine.Physics.SyncTransforms();
fit.Append("Lying: along, ground, trunk bottom, trunk top in the walk (|x|<0.35), deck, deck minus top (feet sink if negative)\n");
var world = new UnityEngine.Vector3[verts.Length]; for (int i = 0; i < verts.Length; i++) world[i] = logT.TransformPoint(verts[i]);
float zMin = 1e9f, zMax = -1e9f; foreach (var w in world) { if (w.z < zMin) zMin = w.z; if (w.z > zMax) zMax = w.z; }
fit.Append("Log runs z " + zMin.ToString("F2") + " to " + zMax.ToString("F2") + " (walk starts z " + z0.ToString("F2") + ", north marker " + north.ToString("F2") + ")\n");
float worstSink = 0f, worstFloat = 0f;
for (int i = 0; i <= 19; i++)
{
    float top = -1e9f, bottom = 1e9f; foreach (var w in world) { if (w.z < z0 + i || w.z >= z0 + i + 1f || UnityEngine.Mathf.Abs(w.x - x0) > 0.7f) continue; if (w.y < bottom) bottom = w.y; if (UnityEngine.Mathf.Abs(w.x - x0) < 0.35f && w.y > top) top = w.y; }
    float deckY = Y(x0, z0 + i + 0.5f); float diff = deckY - top;
    if (i <= 14) { if (diff < worstSink) worstSink = diff; if (diff > worstFloat) worstFloat = diff; }
    fit.Append("  " + i.ToString("00") + " ground " + groundAt[i].ToString("F2") + " bottom " + bottom.ToString("F2") + " top " + top.ToString("F2") + " deck " + deckY.ToString("F2") + " diff " + diff.ToString("F2") + "\n");
}
fit.Append("Over the walk (0 to 14): deepest into the bark " + worstSink.ToString("F2") + " m, highest above it " + worstFloat.ToString("F2") + " m\n");
for (float f = 0f; f <= 1.01f; f += 0.25f) { var z = north.z - 6f + 3.6f * f; var x = UnityEngine.Mathf.Lerp(x0, north.x, f); fit.Append("  ramp z " + z.ToString("F1") + " x " + x.ToString("F2") + " surface " + Y(x, z).ToString("F2") + "\n"); }
fit.Append("Solid at the stump after the fall (at 0.5 m, its middle): " + UnityEngine.Physics.CheckSphere(stumpT.position + UnityEngine.Vector3.up * 0.4f, 0.3f, ~0) + "\n");
System.IO.File.WriteAllText("D:/GameDev/YellowBrickRoad/docs/reviews/ch4-flow-20261105/tree_fit.txt", fit.ToString());
float eyeY(float z) => Y(x0, z) + 1.45f;
Shot("tree_c_walk_eye", new UnityEngine.Vector3(x0, eyeY(z0 + 3f), z0 + 3f), new UnityEngine.Vector3(x0, Y(x0, z0 + 8f) + 0.2f, z0 + 8f), 60f);
Shot("tree_d_walk_feet", new UnityEngine.Vector3(x0, eyeY(z0 + 6f), z0 + 6f), new UnityEngine.Vector3(x0, Y(x0, z0 + 7.3f), z0 + 7.3f), 60f);
Shot("tree_e_bark_close", new UnityEngine.Vector3(x0 + 0.1f, Y(x0, z0 + 8f) + 0.55f, z0 + 8f), new UnityEngine.Vector3(x0, Y(x0, z0 + 8.9f), z0 + 8.9f), 50f);
Shot("tree_k_stepping_off", new UnityEngine.Vector3(x0, Y(x0, north.z - 7f) + 1.45f, north.z - 7f), new UnityEngine.Vector3(north.x, north.y + 0.6f, north.z), 60f);
Shot("tree_l_ramp_side", P(x0 - 6f, north.z - 4f, 1.7f), new UnityEngine.Vector3(x0 - 1f, -0.4f, north.z - 3.5f), 60f);
Shot("tree_f_side_from_bank", P(x0 + 5.5f, north.z - 2f, 1.7f), new UnityEngine.Vector3(x0, 0f, north.z - 3f), 60f);
Shot("tree_g_across_from_far_bank", P(x0 - 4f, north.z + 3f, 1.7f), new UnityEngine.Vector3(x0, 0.4f, z0 + 4f), 60f);
Shot("tree_h_from_near_bank", P(x0 + 5f, z0 - 1.5f, 1.7f), new UnityEngine.Vector3(x0, 0f, z0 + 12f), 55f);
Shot("tree_i_stump_after", P(stumpT.position.x + 1.6f, stumpT.position.z - 3.2f, 1.7f), new UnityEngine.Vector3(x0 + 1f, Y(x0, z0) - 0.2f, z0), 60f);
// People on it: feet.
dor.position = new UnityEngine.Vector3(x0, Y(x0, z0 + 7f), z0 + 7f); dor.rotation = UnityEngine.Quaternion.identity; lion.position = new UnityEngine.Vector3(x0, Y(x0, z0 + 3f), z0 + 3f); lion.rotation = UnityEngine.Quaternion.identity; k0.gameObject.SetActive(true); k0.SetPositionAndRotation(new UnityEngine.Vector3(x0, Y(x0, z0 + 11.5f), z0 + 11.5f), UnityEngine.Quaternion.Euler(0f, 180f, 0f));
{ var ka = k0.GetComponentInChildren<UnityEngine.Animator>(); ka.Rebind(); ka.Play(UnityEngine.Animator.StringToHash("Stalk"), 0, 0.3f); ka.Update(0.0001f); var la = lion.GetComponentInChildren<UnityEngine.Animator>(); if (la != null) { la.Rebind(); la.Update(0.0001f); } var da = dor.GetComponentInChildren<UnityEngine.Animator>(); if (da != null) { da.Rebind(); da.Update(0.0001f); } }
UnityEngine.Physics.SyncTransforms();
Shot("tree_j_feet_on_it", new UnityEngine.Vector3(x0 + 5.5f, Y(x0, z0 + 7f) + 0.2f, z0 + 7f), new UnityEngine.Vector3(x0, Y(x0, z0 + 7f) + 0.4f, z0 + 7f), 75f);
UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return "shots";
