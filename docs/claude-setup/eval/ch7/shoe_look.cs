// Why the silver shoes read white (commander): which material, the scene's reflection source, and a close shot as built vs with the metal parts fully metallic. Edit mode; nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string path = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
const string folder = "D:/GameDev/YellowBrickRoad/docs/reviews/witch-melted/";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var sb = new System.Text.StringBuilder();
var rs = typeof(UnityEngine.RenderSettings);
sb.Append($"reflection mode {UnityEngine.RenderSettings.defaultReflectionMode}, custom {UnityEngine.RenderSettings.customReflectionTexture}, intensity {UnityEngine.RenderSettings.reflectionIntensity}, skybox {UnityEngine.RenderSettings.skybox?.name}, ambient {UnityEngine.RenderSettings.ambientMode} {UnityEngine.RenderSettings.ambientSkyColor}\n");
sb.Append($"probes {UnityEngine.Object.FindObjectsByType<UnityEngine.ReflectionProbe>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None).Length}, lighting data {UnityEditor.Lightmapping.lightingDataAsset?.name}\n");
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch7Director>(UnityEngine.FindObjectsInactive.Include);
var so = new UnityEditor.SerializedObject(director);
var clothes = (UnityEngine.GameObject)so.FindProperty("m_WitchClothes").objectReferenceValue;
var shoes = (UnityEngine.GameObject)so.FindProperty("m_WitchShoes").objectReferenceValue;
var dais = UnityEngine.GameObject.Find("WitchDais");
var db = dais.GetComponentInChildren<UnityEngine.Renderer>().bounds;
foreach (var rr in dais.GetComponentsInChildren<UnityEngine.Renderer>()) db.Encapsulate(rr.bounds);
var at = new UnityEngine.Vector3(db.center.x, db.max.y - 0.004f, db.center.z);
clothes.SetActive(true); clothes.transform.position = at;
shoes.SetActive(true); shoes.transform.position = at;
var shoeRenderers = shoes.GetComponentsInChildren<UnityEngine.Renderer>();
foreach (var r in shoeRenderers) sb.Append($"{r.name}: {string.Join(",", System.Array.ConvertAll(r.sharedMaterials, m => m == null ? "null" : m.name + "/" + m.shader.name))}\n");
// Dorothy's own pair, if the scene has one on her.
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
    foreach (var m in r.sharedMaterials) if (m != null && m.name.ToLower().Contains("shoe") && !System.Array.Exists(shoeRenderers, x => x == r)) sb.Append($"also {r.name} ({r.transform.root.name}): {m.name}\n");
foreach (var s in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Exclude, UnityEngine.FindObjectsSortMode.None)) s.enabled = false;
var go = new UnityEngine.GameObject("ShotCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.nearClipPlane = 0.02f; cam.farClipPlane = 300f; cam.enabled = false; cam.fieldOfView = 30f;
var rt = new UnityEngine.RenderTexture(1920, 1080, 24); var picture = new UnityEngine.Texture2D(1920, 1080, UnityEngine.TextureFormat.RGB24, false);
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 look)
{
    cam.transform.position = from; cam.transform.LookAt(look); cam.targetTexture = rt; cam.Render();
    UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 1920, 1080), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(folder + name + ".png", picture.EncodeToPNG());
}
var sbounds = shoeRenderers[0].bounds; foreach (var r in shoeRenderers) sbounds.Encapsulate(r.bounds);
var f = clothes.transform.forward; var right = clothes.transform.right;
var from = sbounds.center + (f + right * 0.6f).normalized * 1.1f + UnityEngine.Vector3.up * 0.75f;
Shot("shoe_now", from, sbounds.center);
// Test: the same textures with the metal parts fully metallic (metallic from the map ×1.8, clamped) — a temporary copy, not saved.
var original = shoeRenderers[0].sharedMaterial;
var test = new UnityEngine.Material(original);
var src = (UnityEngine.Texture2D)original.GetTexture("_MetallicGlossMap");
var tmp = UnityEngine.RenderTexture.GetTemporary(1024, 1024, 0, UnityEngine.RenderTextureFormat.ARGB32, UnityEngine.RenderTextureReadWrite.Linear);
UnityEngine.Graphics.Blit(src, tmp);
var read = new UnityEngine.Texture2D(1024, 1024, UnityEngine.TextureFormat.RGBA32, false, true);
UnityEngine.RenderTexture.active = tmp; read.ReadPixels(new UnityEngine.Rect(0, 0, 1024, 1024), 0, 0); UnityEngine.RenderTexture.active = null; UnityEngine.RenderTexture.ReleaseTemporary(tmp);
var px = read.GetPixels32();
for (int i = 0; i < px.Length; i++) if (px[i].r > 100) { px[i].r = px[i].g = px[i].b = 255; px[i].a = (byte)UnityEngine.Mathf.Min(255, px[i].a + 40); }
read.SetPixels32(px); read.Apply();
test.SetTexture("_MetallicGlossMap", read);
foreach (var r in shoeRenderers) r.sharedMaterial = test;
Shot("shoe_full_metal", from, sbounds.center);
foreach (var r in shoeRenderers) r.sharedMaterial = original;
UnityEngine.Object.DestroyImmediate(go); rt.Release();
UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
