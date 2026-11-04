// N-36: the axe against Tin's hand through the chop clip, on the Tin Woodman who walks on from Chapter 3 (axe taken from his back to his grip as Ch4Director.Chops does) and in Chapter 4's own scene.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var sb = new System.Text.StringBuilder();
var dir = "D:/GameDev/YellowBrickRoad/docs/reviews/n37-20261104"; System.IO.Directory.CreateDirectory(dir);
UnityEngine.AnimationClip chop;
{
    UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity");
    var d4 = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch4Director>();
    chop = (UnityEngine.AnimationClip)new UnityEditor.SerializedObject(d4).FindProperty("m_ChopClip").objectReferenceValue;
}
void Run(string scene, string tag, System.Func<UnityEngine.Transform> getTin)
{
    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scene);
    var tin = getTin(); tin.gameObject.SetActive(true);
    var anim = tin.GetComponentInChildren<UnityEngine.Animator>();
    foreach (var smr in tin.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true)) smr.forceMatrixRecalculationPerRender = true;
    UnityEngine.Transform grip = null, back = null;
    foreach (var t in tin.GetComponentsInChildren<UnityEngine.Transform>(true)) { if (t.name == "AxeGrip") grip = t; if (t.name == "AxeBack") back = t; }
    sb.Append(tag + ": grip " + (grip != null) + ", back " + (back != null) + (back != null ? " children " + back.childCount : "") + ", grip children " + (grip != null ? grip.childCount : -1) + ", grip lossy " + (grip != null ? grip.lossyScale.ToString("F2") : "") + "\n");
    UnityEngine.Transform axe = null;
    if (back != null && back.childCount > 0) { axe = back.GetChild(0); axe.SetParent(grip, false); axe.SetLocalPositionAndRotation(UnityEngine.Vector3.zero, UnityEngine.Quaternion.identity); }
    else if (grip != null && grip.childCount > 0) axe = grip.GetChild(0);
    if (axe == null) { sb.Append(" no axe\n"); return; }
    var rend = axe.GetComponentInChildren<UnityEngine.Renderer>();
    var hand = anim.GetBoneTransform(UnityEngine.HumanBodyBones.RightHand);
    var go = new UnityEngine.GameObject("TmpCam") { hideFlags = UnityEngine.HideFlags.HideAndDontSave }; var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 40f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 200f;
    var rt = new UnityEngine.RenderTexture(480, 480, 24); var tex = new UnityEngine.Texture2D(480, 480, UnityEngine.TextureFormat.RGB24, false);
    var sheet = new UnityEngine.Texture2D(480 * 4, 480, UnityEngine.TextureFormat.RGB24, false);
    int cell = 0;
    foreach (var k in new[] { 0.1f, 0.25f, 0.4f, 0.6f })
    {
        UnityEditor.AnimationMode.StartAnimationMode(); UnityEditor.AnimationMode.BeginSampling(); UnityEditor.AnimationMode.SampleAnimationClip(anim.gameObject, chop, k * chop.length); UnityEditor.AnimationMode.EndSampling();
        var b = rend.bounds;
        sb.Append(" t " + k.ToString("F2") + ": hand " + hand.position.ToString("F2") + " axe bounds middle " + b.center.ToString("F2") + " size " + b.size.ToString("F2") + " hand to axe bounds " + b.SqrDistance(hand.position).ToString("F3") + "\n");
        cam.transform.position = tin.position + tin.right * 2.4f + tin.forward * 2.0f + UnityEngine.Vector3.up * 1.5f; cam.transform.LookAt(tin.position + UnityEngine.Vector3.up * 1.1f);
        cam.targetTexture = rt; cam.Render();
        UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 480, 480), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
        sheet.SetPixels(480 * cell++, 0, 480, 480, tex.GetPixels());
        UnityEditor.AnimationMode.StopAnimationMode();
    }
    sheet.Apply();
    System.IO.File.WriteAllBytes(dir + "/a_axe_" + tag + ".png", UnityEngine.ImageConversion.EncodeToPNG(sheet));
    UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(sheet);
}
Run("Assets/_Project/Scenes/World/Ch3_Tile.unity", "ch3_walker", () => (UnityEngine.Transform)new UnityEditor.SerializedObject(UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch3Director>(UnityEngine.FindObjectsInactive.Include)).FindProperty("m_TinMan").objectReferenceValue);
Run("Assets/_Project/Scenes/Ch4_CowardlyLion.unity", "ch4_own", () => (UnityEngine.Transform)new UnityEditor.SerializedObject(UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch4Director>()).FindProperty("m_TinMan").objectReferenceValue);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
