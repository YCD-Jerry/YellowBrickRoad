// N-92: the Scarecrow's face in two halves at fixed moments, by reflection (no Play). Column by column: each row of held faces closed, then ajar, then open, then blinking;
// the numbers check that the halves meet and the mouth stays centred. face_mouth.png. Nothing saved: the scene is reloaded at the end.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string Out = "D:/GameDev/YellowBrickRoad/docs/reviews/audit-ch2-20261105/";
const string ScenePath = "Assets/_Project/Scenes/Ch2_Scarecrow.unity";
var said = new System.Text.StringBuilder();
bool wasAsync = UnityEditor.EditorSettings.asyncShaderCompilation;
UnityEditor.EditorSettings.asyncShaderCompilation = false;      // flat cyan otherwise
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
var face = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.FaceExpression>(UnityEngine.FindObjectsInactive.Include);
if (face == null) return "no FaceExpression";
var T = typeof(YBR.Gameplay.FaceExpression);
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
System.Func<string, System.Reflection.MethodInfo> M = n => T.GetMethod(n, flags);
var decal = (UnityEngine.Renderer)T.GetField("m_Decal", flags).GetValue(face);
float wholeHeight = decal.transform.localScale.y;
float wholeY = decal.transform.position.y;
T.GetField("m_Block", flags).SetValue(face, new UnityEngine.MaterialPropertyBlock());
M("SplitDecal").Invoke(face, null);
var mouth = (UnityEngine.Renderer)T.GetField("m_Mouth", flags).GetValue(face);
said.AppendLine("whole height " + wholeHeight.ToString("F3") + "; eyes height " + decal.transform.localScale.y.ToString("F3") + "; siblings " + (mouth.transform.parent == decal.transform.parent));
System.Action<object, float> Mouth = (f, h) => M("ApplyMouth").Invoke(face, new object[] { f, h });
System.Action<object> Eyes = f => M("ApplyEyes").Invoke(face, new object[] { f });
Mouth(YBR.Gameplay.FaceExpression.Face.Smile, 1f); Eyes(YBR.Gameplay.FaceExpression.Face.Smile);
float top = decal.transform.position.y - decal.transform.lossyScale.y / 2f, bottom = mouth.transform.position.y + mouth.transform.lossyScale.y / 2f;
said.AppendLine("halves meet: gap " + (top - bottom).ToString("F5") + " m at the upright pose; head roll may change world y, so the local check is what counts");
var localTop = decal.transform.localPosition.y - decal.transform.localScale.y / 2f; var localBottom = mouth.transform.localPosition.y + mouth.transform.localScale.y / 2f;
said.AppendLine("local gap " + (localTop - localBottom).ToString("F5"));
foreach (var h in new[] { 1f, 0.6f })
{
    Mouth(YBR.Gameplay.FaceExpression.Face.MouthOh, h);
    float lh = mouth.transform.localScale.y; float cy = mouth.transform.localPosition.y;
    said.AppendLine("mouth at " + h + ": height " + lh.ToString("F4") + " centre " + cy.ToString("F4") + "; the point at 369 px " + (cy + (0.5f - ((369f / 452f - (310f / 452f)) / (1f - 310f / 452f))) * lh).ToString("F4"));
}
var head = decal.transform.parent;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
var main = UnityEngine.Camera.main; if (main != null && main != cam) cam.CopyFrom(main);
cam.fieldOfView = 25f; cam.nearClipPlane = 0.02f; cam.farClipPlane = 50f;
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = false;
var centre = decal.transform.parent.position;
go.transform.position = centre + head.forward * 0.75f; go.transform.LookAt(centre, head.up);
int W = 220, H = 260;
var held = new[] { YBR.Gameplay.FaceExpression.Face.Smile, YBR.Gameplay.FaceExpression.Face.Worried, YBR.Gameplay.FaceExpression.Face.Sad, YBR.Gameplay.FaceExpression.Face.Thinking, YBR.Gameplay.FaceExpression.Face.Happy, YBR.Gameplay.FaceExpression.Face.Surprised };
int cols = 4;
var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var sheet = new UnityEngine.Texture2D(W * cols, H * held.Length, UnityEngine.TextureFormat.RGB24, false);
for (int r = 0; r < held.Length; r++)
{
    for (int c = 0; c < cols; c++)
    {
        Eyes(c == 3 ? YBR.Gameplay.FaceExpression.Face.EyesClosed : held[r]);
        if (c == 1) Mouth(YBR.Gameplay.FaceExpression.Face.MouthOh, 0.6f);
        else if (c == 2) Mouth(YBR.Gameplay.FaceExpression.Face.MouthOh, 1f);
        else Mouth(held[r], 1f);
        cam.targetTexture = rt; cam.Render(); cam.Render();
        UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
        sheet.SetPixels(W * c, H * (held.Length - 1 - r), W, H, tex.GetPixels());
    }
}
sheet.Apply(); System.IO.File.WriteAllBytes(Out + "face_mouth.png", sheet.EncodeToPNG());
cam.targetTexture = null;
UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(sheet);
// The speaker key: nothing up, so nobody's mouth works.
said.AppendLine("Hud.SpeakerKey with no line up: " + (YBR.UI.Hud.SpeakerKey ?? "null"));
UnityEditor.EditorSettings.asyncShaderCompilation = wasAsync;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
return said.ToString();
