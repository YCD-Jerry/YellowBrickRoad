// Every place she can stand, every way she can look: a contact sheet at her eye height. Finds what a set of chosen views doesn't: a building open at its side,
// a floating piece, a wall she can see through. Writes one sheet per station into docs/reviews/ec2-walk-20261105/.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var root = "D:/GameDev/YellowBrickRoad/docs/reviews/ec2-walk-20261105/";
System.IO.Directory.CreateDirectory(root);
var sc = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch6_EmeraldCity.unity");
// The people stand in their idle, not their bind pose; without forceMatrixRecalculationPerRender a Camera.Render keeps the old skin.
foreach (var r_ in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsSortMode.None)) r_.forceMatrixRecalculationPerRender = true;
foreach (var a_ in UnityEngine.Object.FindObjectsByType<UnityEngine.Animator>(UnityEngine.FindObjectsSortMode.None)) { if (a_.runtimeAnimatorController == null || !a_.gameObject.activeInHierarchy) continue; a_.Rebind(); foreach (var p_ in a_.parameters) if (p_.name == "Speed") a_.SetFloat("Speed", 0f); for (int i_ = 0; i_ < 30; i_++) a_.Update(0.1f); }
var wasAsync = UnityEditor.ShaderUtil.allowAsyncCompilation;
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var cam = new UnityEngine.GameObject("ReviewCamera") { hideFlags = UnityEngine.HideFlags.HideAndDontSave }.AddComponent<UnityEngine.Camera>();
cam.nearClipPlane = 0.1f; cam.farClipPlane = 1500f; cam.fieldOfView = 80f;
UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
UnityEngine.Shader.SetGlobalFloat("_EC_Spectacled", 1f);
var W = 480; var H = 300;
var stations = new (string, float, float)[] {
  ("gate_out", 0f, -6f), ("gate_in", 0f, 6f), ("street_a", -3.5f, 16f), ("street_b", 3.5f, 30f), ("street_c", -3.5f, 44f),
  ("sq_sw", -12.5f, 54.5f), ("sq_se", 12.5f, 54.5f), ("sq_w", -12.5f, 62f), ("sq_e", 12.5f, 62f), ("sq_nw", -8f, 65f), ("sq_ne", 8f, 65f), ("sq_door", 0f, 67f), ("sq_mid", 0f, 56f)
};
try {
  var rt = new UnityEngine.RenderTexture(W, H, 24); cam.targetTexture = rt;
  foreach (var s in stations) {
    var sheet = new UnityEngine.Texture2D(W * 4, H * 2, UnityEngine.TextureFormat.RGB24, false);
    for (int i = 0; i < 8; i++) {
      float yaw = i * 45f;
      cam.transform.position = new UnityEngine.Vector3(s.Item2, 1.6f, s.Item3);
      cam.transform.rotation = UnityEngine.Quaternion.Euler(-12f, yaw, 0f);
      cam.Render();
      UnityEngine.RenderTexture.active = rt;
      sheet.ReadPixels(new UnityEngine.Rect(0, 0, W, H), (i % 4) * W, (1 - i / 4) * H);
    }
    UnityEngine.RenderTexture.active = null;
    sheet.Apply();
    System.IO.File.WriteAllBytes(root + s.Item1 + ".jpg", UnityEngine.ImageConversion.EncodeToJPG(sheet, 82));
    UnityEngine.Object.DestroyImmediate(sheet);
  }
  cam.targetTexture = null; rt.Release();
} finally { UnityEngine.Object.DestroyImmediate(cam.gameObject); UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync; UnityEngine.Shader.SetGlobalFloat("_EC_Spectacled", 0f); }
return "sheets " + stations.Length;
