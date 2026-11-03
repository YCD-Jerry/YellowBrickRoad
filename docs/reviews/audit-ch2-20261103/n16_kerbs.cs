// N-16: the old road's kerbs by the fork, half way and near the gate. docs/reviews/audit-ch2-20261103/n16_kerbs.png. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string Scene = "Assets/_Project/Scenes/Ch2_Scarecrow.unity";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
var bricks = UnityEngine.GameObject.Find("OldRoadBricks");
var mesh = bricks.GetComponent<UnityEngine.MeshFilter>().sharedMesh;
var said = "submeshes " + mesh.subMeshCount + ", kerb triangles " + mesh.GetTriangles(3).Length / 3 + ", materials " + string.Join(",", System.Linq.Enumerable.Select(bricks.GetComponent<UnityEngine.MeshRenderer>().sharedMaterials, m => m.name));
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null) cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.farClipPlane = 600f; cam.fieldOfView = 50f;
int W = 640, H = 400; var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var sheet = new UnityEngine.Texture2D(W * 3, H, UnityEngine.TextureFormat.RGB24, false);
int shot = 0;
void Shoot(float x, float z, float toX, float toZ)
{
    float Ground(float a, float b) => YBR.Gameplay.OzLand.GroundHeight(a, b);
    go.transform.position = new UnityEngine.Vector3(x, Ground(x, z) + 2.6f, z);
    go.transform.LookAt(new UnityEngine.Vector3(toX, Ground(toX, toZ), toZ));
    cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
    sheet.SetPixels(W * shot++, 0, W, H, tex.GetPixels());
}
Shoot(0.5f, 13f, -6f, 20f);
Shoot(-7f, 19f, -14f, 27f);
Shoot(-16f, 26f, -24f, 31f);
sheet.Apply(); System.IO.File.WriteAllBytes("D:/GameDev/YellowBrickRoad/docs/reviews/audit-ch2-20261103/n16_kerbs.png", sheet.EncodeToPNG());
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(sheet);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
return said;
