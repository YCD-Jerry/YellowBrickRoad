// The two lights in the dark (the user asked again, 2026-11-05): what colour is the eyes' material, where are they, and what colour do they come out through the chapter's own camera, post-processing and all?
// Each pair is rendered close up with the eyes on and off; the pixels that change round the middle are the eyes (the motes elsewhere change too). Edit mode, nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity");
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch4Director>(); var ser = new UnityEditor.SerializedObject(d);
var eyes = (UnityEngine.Transform)ser.FindProperty("m_EyesInTheDark").objectReferenceValue; eyes.gameObject.SetActive(true);
var mat = eyes.GetChild(0).GetComponent<UnityEngine.MeshRenderer>().sharedMaterial;
var c = mat.GetColor("_BaseColor"); var result = mat.name + " _BaseColor " + c.r.ToString("F2") + "," + c.g.ToString("F2") + "," + c.b.ToString("F2") + " | ";
var cam = UnityEngine.Camera.main; if (cam == null) cam = UnityEngine.Object.FindFirstObjectByType<UnityEngine.Camera>();
var brain = cam.GetComponent<Unity.Cinemachine.CinemachineBrain>(); if (brain != null) brain.enabled = false;
var spot = ((UnityEngine.Transform)ser.FindProperty("m_GrowlSpot").objectReferenceValue).position;
var from = new UnityEngine.Vector3(spot.x, spot.y + 1.5f, spot.z);
var rt = new UnityEngine.RenderTexture(960, 540, 24, UnityEngine.RenderTextureFormat.ARGB32); var on = new UnityEngine.Texture2D(960, 540, UnityEngine.TextureFormat.RGB24, false); var off = new UnityEngine.Texture2D(960, 540, UnityEngine.TextureFormat.RGB24, false);
cam.targetTexture = rt; cam.aspect = 960f / 540f;
foreach (UnityEngine.Transform e in eyes) e.rotation = UnityEngine.Quaternion.LookRotation(e.position - from);
var dir = "D:/GameDev/YellowBrickRoad/docs/reviews/ch4-playtest-20261105/";
void Shoot(UnityEngine.Texture2D into) { cam.Render(); cam.Render(); UnityEngine.RenderTexture.active = rt; into.ReadPixels(new UnityEngine.Rect(0, 0, 960, 540), 0, 0); into.Apply(); UnityEngine.RenderTexture.active = null; }
for (int pair = 0; pair < eyes.childCount / 2; pair++)
{
    var eye = eyes.GetChild(pair * 2); var middle = (eye.position + eyes.GetChild(pair * 2 + 1).position) / 2f;
    bool seen = !UnityEngine.Physics.Linecast(from, middle, ~(1 << 2));
    result += "pair " + pair + " at " + middle.ToString("F1") + " line of sight " + seen + ": ";
    foreach (var (name, fov) in new[] { ("seen", 60f), ("near", 4f) })
    {
        cam.transform.SetPositionAndRotation(from, UnityEngine.Quaternion.LookRotation(middle - from)); cam.fieldOfView = fov;
        eyes.gameObject.SetActive(true); Shoot(on); eyes.gameObject.SetActive(false); Shoot(off); eyes.gameObject.SetActive(true);
        System.IO.File.WriteAllBytes(dir + "eyes" + pair + "_" + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(on));
        int changed = 0, w = fov < 10f ? 200 : 16; UnityEngine.Color top = UnityEngine.Color.black; float bright = -1f;
        for (int y = 270 - w; y < 270 + w; y++) for (int x = 480 - w; x < 480 + w; x++) { var a = on.GetPixel(x, y); var b = off.GetPixel(x, y); if (UnityEngine.Mathf.Abs(a.r - b.r) + UnityEngine.Mathf.Abs(a.g - b.g) + UnityEngine.Mathf.Abs(a.b - b.b) < 0.04f) continue; changed++; float s = a.r + a.g + a.b; if (s > bright) { bright = s; top = a; } }
        result += name + " " + changed + " px, brightest " + (top.r * 255f).ToString("F0") + "," + (top.g * 255f).ToString("F0") + "," + (top.b * 255f).ToString("F0") + "; ";
    }
    result += "| ";
}
cam.targetTexture = null; UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEngine.Object.DestroyImmediate(on); UnityEngine.Object.DestroyImmediate(off); UnityEngine.Object.DestroyImmediate(rt);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return result;
