// The job panels' backdrops (commander, after N-194): the kitchen itself, close, at a child's height: the table top for the scrubbing, the hearth for the
// stoking, the floor by the wall for the rubbish. Raw shots, blurred and darkened afterwards outside Unity. Edit mode; nothing saved, the scene reopened after.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string path = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
const string folder = "D:/GameDev/YellowBrickRoad/SourceArt/concept/ref/chores/";
System.IO.Directory.CreateDirectory(folder);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var sb = new System.Text.StringBuilder();
UnityEngine.Transform Find(string name)
{
    foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Exclude, UnityEngine.FindObjectsSortMode.None))
        if (t.name == name && t.GetComponentInChildren<UnityEngine.Renderer>() != null) return t;
    return null;
}
UnityEngine.Bounds Box(UnityEngine.Transform t)
{
    var rs = t.GetComponentsInChildren<UnityEngine.Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
}
// Nobody in the way: every skinned figure off.
foreach (var s in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Exclude, UnityEngine.FindObjectsSortMode.None)) s.enabled = false;
var table = Find("SM_KitchenTable"); var hearth = Find("SM_HearthLogs"); var pot = Find("SM_KitchenPot"); var kettle = Find("SM_KitchenKettle"); var broom = Find("SM_Broom");
sb.Append($"table {(table != null ? Box(table).center.ToString() : "none")}, hearth {(hearth != null ? Box(hearth).center.ToString() : "none")}, broom {(broom != null ? Box(broom).center.ToString() : "none")}\n");
if (pot != null) pot.gameObject.SetActive(false);
if (kettle != null) kettle.gameObject.SetActive(false);
var go = new UnityEngine.GameObject("ShotCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 200f; cam.enabled = false; cam.fieldOfView = 50f;
var rt = new UnityEngine.RenderTexture(1920, 1080, 24); var picture = new UnityEngine.Texture2D(1920, 1080, UnityEngine.TextureFormat.RGB24, false);
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 look)
{
    cam.transform.position = from; cam.transform.LookAt(look); cam.targetTexture = rt; cam.Render();
    UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 1920, 1080), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(folder + name + ".png", picture.EncodeToPNG());
}
var door = new UnityEngine.Vector3(-205f, 0f, 3.2f);
if (table != null)
{
    var b = Box(table);
    // Over the table top, looking down at it from a child's side, the top filling the frame.
    var side = (door - b.center); side.y = 0f; side = side.normalized;
    Shot("bg_scrub", b.center + side * 0.9f + UnityEngine.Vector3.up * (b.max.y - b.center.y + 0.75f), new UnityEngine.Vector3(b.center.x, b.max.y, b.center.z));
}
if (hearth != null)
{
    var b = Box(hearth);
    var side = (door - b.center); side.y = 0f; side = side.normalized;
    Shot("bg_stoke", b.center + side * 1.6f + UnityEngine.Vector3.up * 0.55f, b.center + UnityEngine.Vector3.up * 0.25f);
}
if (broom != null)
{
    var b = Box(broom);
    var side = (door - b.center); side.y = 0f; side = side.normalized;
    Shot("bg_trash", new UnityEngine.Vector3(b.center.x, 0f, b.center.z) + side * 1.8f + UnityEngine.Vector3.up * 1.0f, new UnityEngine.Vector3(b.center.x, 0.5f, b.center.z));
}
UnityEngine.Object.DestroyImmediate(go); rt.Release();
UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
