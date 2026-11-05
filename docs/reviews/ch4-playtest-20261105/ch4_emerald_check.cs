// N-90: the hidden emerald. Where it lies, whether she can stand within its reach, how far it is from the road, and a picture from where she would stand. Edit mode, nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity");
UnityEngine.Physics.SyncTransforms(); UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var gems = UnityEngine.Object.FindObjectsByType<YBR.Gameplay.WorldEmerald>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
if (gems.Length != 1) return "emeralds in the scene: " + gems.Length;
var at = gems[0].transform.position; var spot = gems[0].GetComponent<YBR.Gameplay.Interactable>();
const int solid = ~(1 << 2);
float ground = UnityEngine.Physics.Raycast(at + UnityEngine.Vector3.up * 3f, UnityEngine.Vector3.down, out var hit, 8f, solid) ? hit.point.y : -99f;
int free = 0; UnityEngine.Vector3 stand = at; bool got = false;
for (int i = 0; i < 16; i++)
{
    var p = at + UnityEngine.Quaternion.Euler(0f, i * 22.5f, 0f) * UnityEngine.Vector3.forward * 1f;
    if (!UnityEngine.Physics.Raycast(p + UnityEngine.Vector3.up * 2.5f, UnityEngine.Vector3.down, out var h, 6f, solid)) continue;
    if (UnityEngine.Mathf.Abs(h.point.y - ground) > 0.5f || UnityEngine.Physics.CheckCapsule(h.point + UnityEngine.Vector3.up * 0.45f, h.point + UnityEngine.Vector3.up * 1.4f, 0.28f, ~0, UnityEngine.QueryTriggerInteraction.Ignore)) continue;
    free++; if (!got) { got = true; stand = h.point; }
}
float road = 99f; foreach (var r in UnityEngine.Object.FindObjectsByType<YBR.Gameplay.RoadPath>(UnityEngine.FindObjectsSortMode.None)) { r.Locate(at, out float off); if (off < road) road = off; }
var cam = UnityEngine.Camera.main; if (cam == null) cam = UnityEngine.Object.FindFirstObjectByType<UnityEngine.Camera>(); var brain = cam.GetComponent<Unity.Cinemachine.CinemachineBrain>(); if (brain != null) brain.enabled = false;
var rt = new UnityEngine.RenderTexture(960, 540, 24, UnityEngine.RenderTextureFormat.ARGB32); var tex = new UnityEngine.Texture2D(960, 540, UnityEngine.TextureFormat.RGB24, false);
cam.targetTexture = rt; cam.aspect = 960f / 540f; cam.fieldOfView = 55f; var eye = stand + UnityEngine.Vector3.up * 1.5f; cam.transform.SetPositionAndRotation(eye, UnityEngine.Quaternion.LookRotation(at - eye)); cam.Render(); cam.Render();
UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 960, 540), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
System.IO.File.WriteAllBytes("D:/GameDev/YellowBrickRoad/docs/reviews/ch4-playtest-20261105/emerald.png", UnityEngine.ImageConversion.EncodeToPNG(tex));
UnityEditor.ShaderUtil.allowAsyncCompilation = true; UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
var result = "emerald at " + at.ToString("F2") + " " + (at.y - ground).ToString("F2") + " m above the ground, reach " + spot.Radius.ToString("F1") + ", " + free + " of 16 places to stand 1 m from it, " + road.ToString("F1") + " m from a road's middle";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return result;
