// N-56: can the Tin Woodman's axe reach what he chops? Distances only, no collisions, for every chop in chapters 3, 4 and 5. Run again whenever a stand, a spot or the clip changes:
//   unity command script eval_file --file D:\GameDev\YellowBrickRoad\docs\reviews\axe-reach\axe_reach_check.cs --timeout 200
// Reach: the axe's far end at the moment the blade lands, measured from his feet, with the real chop clip on his real model. Worst stand: where he can be when F works (or the stand he is walked to). Writes axe_reach.txt beside this file. Saves nothing.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var sb = new System.Text.StringBuilder();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
float Reach(UnityEngine.Transform tin, UnityEngine.AnimationClip clip, float hitSeconds, out string note)
{
    note = "";
    var animator = tin.GetComponentInChildren<UnityEngine.Animator>();
    UnityEngine.Transform grip = null, back = null;
    foreach (var bone in tin.GetComponentsInChildren<UnityEngine.Transform>(true)) { if (bone.name == "AxeGrip") grip = bone; else if (bone.name == "AxeBack") back = bone; }
    if (animator == null || clip == null || grip == null) { note = "no model, clip or grip"; return 0f; }
    var axe = grip.childCount > 0 ? grip.GetChild(0) : back != null && back.childCount > 0 ? back.GetChild(0) : null;
    if (axe == null) { note = "no axe"; return 0f; }
    axe.SetParent(grip, false); axe.SetLocalPositionAndRotation(UnityEngine.Vector3.zero, UnityEngine.Quaternion.identity);
    clip.SampleAnimation(animator.gameObject, hitSeconds);
    var from = tin.position; float far = 0f; var flatFrom = new UnityEngine.Vector2(from.x, from.z);
    foreach (var filter in axe.GetComponentsInChildren<UnityEngine.MeshFilter>(true))
    {
        if (filter.sharedMesh == null) continue;
        var b = filter.sharedMesh.bounds; var m = filter.transform.localToWorldMatrix;
        for (int x = -1; x <= 1; x += 2) for (int y = -1; y <= 1; y += 2) for (int z = -1; z <= 1; z += 2)
        { var w = m.MultiplyPoint3x4(b.center + UnityEngine.Vector3.Scale(b.extents, new UnityEngine.Vector3(x, y, z))); float d = UnityEngine.Vector3.Dot(new UnityEngine.Vector3(w.x - from.x, 0f, w.z - from.z), tin.forward); if (d > far) far = d; }
    }
    return far;
}
void Line(string what, float stand, float trunk, float reach) { float gap = stand - trunk - reach; sb.Append(" " + what + ": worst stand " + stand.ToString("F2") + " m from the middle, trunk radius " + trunk.ToString("F2") + ", reach " + reach.ToString("F2") + " -> " + (gap <= 0f ? "reaches, " + (-gap).ToString("F2") + " m to spare" : "SHORT BY " + gap.ToString("F2") + " m") + "\n"); }
float Flat(UnityEngine.Vector3 a, UnityEngine.Vector3 b) { a.y = b.y = 0f; return UnityEngine.Vector3.Distance(a, b); }
float RadiusOf(YBR.Gameplay.Interactable spot) => spot.Radius;
UnityEngine.Vector3 TreeAt(YBR.Gameplay.Interactable spot) { var r = (UnityEngine.Renderer)new UnityEditor.SerializedObject(spot).FindProperty("m_Highlight").objectReferenceValue; return r != null ? r.transform.position : spot.transform.position; }
float TrunkOf(UnityEngine.Vector3 at) { float best = 0.25f; foreach (var c in UnityEngine.Physics.OverlapSphere(at + UnityEngine.Vector3.up * 1f, 0.6f, ~0)) if (c is UnityEngine.CapsuleCollider cap && Flat(c.bounds.center, at) < 0.6f) best = UnityEngine.Mathf.Max(best, cap.radius * c.transform.lossyScale.x); return best; }
void Open(string scene) { UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scene); UnityEngine.Physics.SyncTransforms(); }
{
    Open("Assets/_Project/Scenes/Ch3_TinWoodman.unity");
    var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch3Director>(); var s = new UnityEditor.SerializedObject(d);
    var tin = (UnityEngine.Transform)s.FindProperty("m_TinMan").objectReferenceValue; var clip = (UnityEngine.AnimationClip)s.FindProperty("m_ChopClip").objectReferenceValue;
    float reach = Reach(tin, clip, s.FindProperty("m_ChopHit").floatValue, out var note);
    sb.Append("CHAPTER 3: F works within the spot's radius, then he walks to his stand beside the trunk. " + note + "\n");
    var spots = s.FindProperty("m_ChopTrees"); var blocks = s.FindProperty("m_TreeBlocks");
    for (int i = 0; i < spots.arraySize; i++) { var trunk = ((UnityEngine.GameObject)blocks.GetArrayElementAtIndex(i).objectReferenceValue).GetComponentInChildren<UnityEngine.CapsuleCollider>(true); Line("tree " + i, trunk.radius + YBR.Narrative.Ch3Director.k_ChopStandOff, trunk.radius, reach); }
}
{
    Open("Assets/_Project/Scenes/Ch4_CowardlyLion.unity");
    var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch4Director>(); var s = new UnityEditor.SerializedObject(d);
    var tin = (UnityEngine.Transform)s.FindProperty("m_TinMan").objectReferenceValue; var clip = (UnityEngine.AnimationClip)s.FindProperty("m_ChopClip").objectReferenceValue;
    float reach = Reach(tin, clip, clip != null ? clip.length * 0.4f : 0f, out var note);
    sb.Append("CHAPTER 4: he is walked to a stand before he chops. " + note + "\n");
    var tree = (UnityEngine.Transform)s.FindProperty("m_BridgeTree").objectReferenceValue; var chop = (UnityEngine.Transform)s.FindProperty("m_ChopStand").objectReferenceValue; var root = (UnityEngine.Transform)s.FindProperty("m_RootStand").objectReferenceValue;
    var south = (UnityEngine.Transform)s.FindProperty("m_BridgeSouth").objectReferenceValue; var north = (UnityEngine.Transform)s.FindProperty("m_BridgeNorth").objectReferenceValue;
    var cap = (UnityEngine.CapsuleCollider)s.FindProperty("m_TrunkCollider").objectReferenceValue;
    Line("the standing tree", Flat(chop.position, tree.position), cap != null ? cap.radius * cap.transform.lossyScale.x : 0.64f, reach);
    var cut = new UnityEngine.Vector3(south.position.x, 0f, root.position.z);   // the log lies along the bridge line, and he chops it square beside him
    Line("the lying tree at the far bank", Flat(root.position, cut), 0.3f, reach);
}
{
    Open("Assets/_Project/Scenes/Ch5_PoppyField.unity");
    var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch5Director>(); var s = new UnityEditor.SerializedObject(d);
    var tin = (UnityEngine.Transform)s.FindProperty("m_TinMan").objectReferenceValue; var clip = (UnityEngine.AnimationClip)s.FindProperty("m_ChopClip").objectReferenceValue;
    float reach = Reach(tin, clip, clip != null ? clip.length * 0.4f : 0f, out var note);
    sb.Append("CHAPTER 5: the player is him; F works within the spot's radius. " + note + "\n");
    var spots = s.FindProperty("m_ChopTrees"); var trees = s.FindProperty("m_RaftTrees");
    for (int i = 0; i < spots.arraySize; i++) { var spot = (YBR.Gameplay.Interactable)spots.GetArrayElementAtIndex(i).objectReferenceValue; var at = ((UnityEngine.Transform)trees.GetArrayElementAtIndex(i).objectReferenceValue).position; Line("tree " + i, Flat(at, spot.FocusPoint) + RadiusOf(spot), TrunkOf(at), reach); }
}
System.IO.File.WriteAllText("D:/GameDev/YellowBrickRoad/docs/reviews/axe-reach/axe_reach.txt", sb.ToString());
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return "written";
