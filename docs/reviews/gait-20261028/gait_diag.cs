// Gait diagnosis (2026-10-28): for every humanoid character/clip FBX, its import settings, the rest pose
// its avatar was built from (knee bend, arm angle: a T-pose has straight knees and level arms), the
// avatar's human scale, and each clip's RootT.y mean and height offset. Read only; no play mode.
if (UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Edit mode required");
var sb = new System.Text.StringBuilder();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try {
 foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project/Art/Characters" })) {
  var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
  if (!(UnityEditor.AssetImporter.GetAtPath(path) is UnityEditor.ModelImporter imp)) continue;
  if (imp.animationType != UnityEditor.ModelImporterAnimationType.Human) continue;
  var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
  var go = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(prefab); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
  var anim = go.GetComponent<UnityEngine.Animator>(); if (anim == null) anim = go.AddComponent<UnityEngine.Animator>();
  UnityEngine.Avatar av = null; foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path)) if (a is UnityEngine.Avatar x) av = x;
  if (av == null && imp.sourceAvatar != null) av = imp.sourceAvatar;
  // Put the hierarchy into the pose stored in the avatar's HumanDescription (the reference pose retargeting uses).
  var byName = new System.Collections.Generic.Dictionary<string, UnityEngine.Transform>();
  foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>(true)) byName[t.name] = t;
  var skel = imp.humanDescription.skeleton; int applied = 0;
  if (skel != null) foreach (var sbn in skel) if (byName.TryGetValue(sbn.name, out var tt) && tt != go.transform) { tt.localPosition = sbn.position; tt.localRotation = sbn.rotation; tt.localScale = sbn.scale; applied++; }
  anim.avatar = av;
  bool skin = go.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true).Length > 0;
  sb.Append(path.Replace("Assets/_Project/Art/Characters/", "")).Append(" setup=").Append(imp.avatarSetup).Append(" src=").Append(imp.sourceAvatar ? imp.sourceAvatar.name : "-")
    .Append(" scale=").Append(imp.globalScale).Append(" skin=").Append(skin).Append(" human=").Append(av != null && av.isHuman).Append(" skelBones=").Append(applied);
  if (av != null && av.isHuman) {
   UnityEngine.Transform B(UnityEngine.HumanBodyBones b) => anim.GetBoneTransform(b);
   float Knee(UnityEngine.HumanBodyBones up, UnityEngine.HumanBodyBones lo, UnityEngine.HumanBodyBones ft) {
    var u = B(up); var l = B(lo); var f = B(ft); if (!u || !l || !f) return -1;
    return UnityEngine.Vector3.Angle(l.position - u.position, f.position - l.position); }
   float Arm(UnityEngine.HumanBodyBones up, UnityEngine.HumanBodyBones lo) {
    var u = B(up); var l = B(lo); if (!u || !l) return -1; var d = l.position - u.position;
    return UnityEngine.Mathf.Asin(UnityEngine.Mathf.Clamp(d.normalized.y, -1, 1)) * UnityEngine.Mathf.Rad2Deg; }
   float LegSpread() { var l = B(UnityEngine.HumanBodyBones.LeftUpperLeg); var f = B(UnityEngine.HumanBodyBones.LeftFoot); if (!l || !f) return -1;
    return UnityEngine.Vector3.Angle(f.position - l.position, UnityEngine.Vector3.down); }
   var hips = B(UnityEngine.HumanBodyBones.Hips);
   sb.Append(" humanScale=").Append(anim.humanScale.ToString("0.000"))
     .Append(" hipsY=").Append(hips ? hips.position.y.ToString("0.000") : "?")
     .Append(" kneeL/R=").Append(Knee(UnityEngine.HumanBodyBones.LeftUpperLeg, UnityEngine.HumanBodyBones.LeftLowerLeg, UnityEngine.HumanBodyBones.LeftFoot).ToString("0")).Append("/")
     .Append(Knee(UnityEngine.HumanBodyBones.RightUpperLeg, UnityEngine.HumanBodyBones.RightLowerLeg, UnityEngine.HumanBodyBones.RightFoot).ToString("0"))
     .Append(" legFromDown=").Append(LegSpread().ToString("0"))
     .Append(" armPitchL/R=").Append(Arm(UnityEngine.HumanBodyBones.LeftUpperArm, UnityEngine.HumanBodyBones.LeftLowerArm).ToString("0")).Append("/")
     .Append(Arm(UnityEngine.HumanBodyBones.RightUpperArm, UnityEngine.HumanBodyBones.RightLowerArm).ToString("0"));
  }
  sb.AppendLine();
  var clips = imp.clipAnimations;
  foreach (var c in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path)) {
   if (!(c is UnityEngine.AnimationClip clip) || clip.name.StartsWith("__preview")) continue;
   float mean = float.NaN;
   foreach (var bnd in UnityEditor.AnimationUtility.GetCurveBindings(clip)) if (bnd.propertyName == "RootT.y") {
    var cv = UnityEditor.AnimationUtility.GetEditorCurve(clip, bnd); mean = 0; for (int i = 0; i < 24; i++) mean += cv.Evaluate(clip.length * i / 24) / 24; }
   float off = 0; foreach (var ca in clips) if (ca.name == clip.name) off = ca.heightOffset;
   sb.Append("   clip ").Append(clip.name).Append(" len=").Append(clip.length.ToString("0.00")).Append(" RootT.y=").Append(mean.ToString("0.000")).Append(" offset=").Append(off.ToString("0.000")).AppendLine();
  }
  UnityEngine.Object.DestroyImmediate(go);
 }
} finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
System.IO.File.WriteAllText("D:/GameDev/_eval/gait_diag_skel.txt", sb.ToString());
return sb.ToString();
