// The well's pail: is it under WellRig (the builder's SetParent fails on a prefab instance), and does it go straight down, its rope ending at it? Reads the two rebuilt scenes,
// and samples the drawing at fixed times, WellDraw.PoseAt. well_rig.png (first scene only). Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string Out = "D:/GameDev/YellowBrickRoad/docs/reviews/audit-ch2-20261105/";
var said = new System.Text.StringBuilder();
bool wasAsync = UnityEditor.EditorSettings.asyncShaderCompilation;
UnityEditor.EditorSettings.asyncShaderCompilation = false;      // flat cyan otherwise
foreach (var scene in new[] { "Assets/_Project/Scenes/Ch2_Scarecrow.unity", "Assets/_Project/Scenes/World/Ch2_Tile.unity" })
{
    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
    var draw = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.WellDraw>();
    if (draw == null) { said.AppendLine(scene + ": no WellDraw"); continue; }
    var so = new UnityEditor.SerializedObject(draw);
    var pail = (UnityEngine.Transform)so.FindProperty("m_Pail").objectReferenceValue;
    var rope = (UnityEngine.Transform)so.FindProperty("m_Rope").objectReferenceValue;
    var drum = so.FindProperty("m_Drum").vector3Value;
    var rig = rope.parent;
    said.AppendLine(scene);
    said.AppendLine(" pail parent " + pail.parent.name + " (rig is " + rig.name + "); in a prefab instance " + UnityEditor.PrefabUtility.IsPartOfPrefabInstance(pail));
    said.AppendLine(" parent turn " + pail.parent.rotation.eulerAngles.ToString("F1") + " lossy scale " + pail.parent.lossyScale.ToString("F2") + "; rig turn " + rig.rotation.eulerAngles.ToString("F1") + " scale " + rig.lossyScale.ToString("F2"));
    said.AppendLine(" pail lossy scale " + pail.lossyScale.ToString("F3") + " local " + pail.localPosition.ToString("F3"));
    var water = UnityEngine.GameObject.Find("WellWater");
    var rest = pail.position;
    foreach (var t in new[] { 0f, 0.65f, 1.3f, 1.65f, 2.2f, 3.2f, 4.4f })
    {
        draw.PoseAt(t);
        var top = rope.position + rope.up * rope.lossyScale.y; var end = rope.position - rope.up * rope.lossyScale.y;
        said.AppendLine(" t " + t + ": pail moved " + (pail.position - rest).ToString("F3") + " rope end off the pail " + UnityEngine.Vector3.Distance(end, pail.position).ToString("F3") + " rope top " + top.ToString("F2") + " rope length " + (rope.lossyScale.y * 2f).ToString("F2"));
    }
    draw.PoseAt(0f);
    said.AppendLine(" pail handle y " + pail.position.y.ToString("F2") + " water y " + (water != null ? water.transform.position.y.ToString("F2") : "none") + " well y " + draw.transform.position.y.ToString("F2"));
    if (scene.Contains("Ch2_Scarecrow"))
    {
        var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
        var main = UnityEngine.Camera.main; if (main != null && main != cam) cam.CopyFrom(main);
        var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        data.renderPostProcessing = true; cam.fieldOfView = 40f; cam.farClipPlane = 300f;
        int W = 480, H = 400; var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
        var times = new[] { 0f, 0.9f, 1.6f, 3.2f, 4.6f };
        var sheet = new UnityEngine.Texture2D(W * times.Length, H, UnityEngine.TextureFormat.RGB24, false);
        var at = rest + UnityEngine.Vector3.down * 0.2f;
        go.transform.position = at + new UnityEngine.Vector3(2f, 1.2f, -2.2f); go.transform.LookAt(at);
        for (int i = 0; i < times.Length; i++)
        {
            draw.PoseAt(times[i]);
            cam.targetTexture = rt; cam.Render(); cam.Render();
            UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
            sheet.SetPixels(W * i, 0, W, H, tex.GetPixels());
        }
        sheet.Apply(); System.IO.File.WriteAllBytes(Out + "well_rig.png", sheet.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(sheet);
    }
}
UnityEditor.EditorSettings.asyncShaderCompilation = wasAsync;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch2_Scarecrow.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return said.ToString();
