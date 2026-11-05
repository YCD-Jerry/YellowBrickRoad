// The far Emerald City from where the party stand when they first see it: the bank, at eye height, with the director's own glint list checked. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity");
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch4Director>(); var ser = new UnityEditor.SerializedObject(d);
var glint = ser.FindProperty("m_Glint"); var bounds = new UnityEngine.Bounds(); int tris = 0; int colliders = 0;
for (int i = 0; i < glint.arraySize; i++) { var r = (UnityEngine.Renderer)glint.GetArrayElementAtIndex(i).objectReferenceValue; if (i == 0) bounds = r.bounds; else bounds.Encapsulate(r.bounds); tris += r.GetComponent<UnityEngine.MeshFilter>().sharedMesh.triangles.Length / 3; colliders += r.GetComponentsInChildren<UnityEngine.Collider>().Length; }
var exit = ((UnityEngine.Transform)ser.FindProperty("m_ForestExit").objectReferenceValue).position;
var cam = UnityEngine.Camera.main; if (cam == null) cam = UnityEngine.Object.FindFirstObjectByType<UnityEngine.Camera>();
var brain = cam.GetComponent<Unity.Cinemachine.CinemachineBrain>(); if (brain != null) brain.enabled = false;
var rt = new UnityEngine.RenderTexture(1280, 720, 24, UnityEngine.RenderTextureFormat.ARGB32); var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false);
cam.targetTexture = rt; cam.aspect = 1280f / 720f;
var dir = "D:/GameDev/YellowBrickRoad/docs/reviews/ch4-flow-20261105/shots/";
void Shot(string name, float fov) { cam.fieldOfView = fov; cam.transform.position = exit + UnityEngine.Vector3.up * 1.5f; cam.transform.LookAt(bounds.center); cam.Render(); cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; System.IO.File.WriteAllBytes(dir + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); }
Shot("farcity_bank_as_seen", 60f); Shot("farcity_bank_tele", 18f);
cam.targetTexture = null; UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return "glint renderers " + glint.arraySize + " tris " + tris + " colliders " + colliders + " centre " + bounds.center.ToString("F1") + " size " + bounds.size.ToString("F1") + " from bank " + (bounds.center - exit).magnitude.ToString("F0") + " m";
