// Dorothy's locomotion through her real controller (Dorothy.controller, foot IK pass included) on SK_Dorothy in a
// preview scene, Update at 120 Hz:
//  - slide: at each blend threshold, the planted foot's backward speed (lower foot within 3 cm of the floor,
//    median, as clip_native_speed.cs) against the speed she moves at; slide = speed - planted;
//  - blend: steady walk 1 s, Speed ramped 1.4 -> 4.2 over 0.4 s, steady run 1 s (and back down); the largest
//    per-frame move of each foot and of the hips in the ramps against the largest in the steady stretches.
if (UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Edit mode required");
var sb = new System.Text.StringBuilder();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try {
 var go = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Characters/Dorothy/SK_Dorothy.fbx"));
 UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene); go.transform.SetPositionAndRotation(UnityEngine.Vector3.zero, UnityEngine.Quaternion.identity);
 var anim = go.GetComponentInChildren<UnityEngine.Animator>(); anim.applyRootMotion = false; anim.cullingMode = UnityEngine.AnimatorCullingMode.AlwaysAnimate;
 anim.runtimeAnimatorController = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.RuntimeAnimatorController>("Assets/_Project/Art/Characters/Dorothy/Dorothy.controller");
 var lf = anim.GetBoneTransform(UnityEngine.HumanBodyBones.LeftFoot); var rf = anim.GetBoneTransform(UnityEngine.HumanBodyBones.RightFoot); var hips = anim.GetBoneTransform(UnityEngine.HumanBodyBones.Hips);
 const float dt = 1f / 120f;
 foreach (var speed in new[] { 1.4f, 4.2f }) {
  anim.Rebind(); anim.SetFloat("Speed", speed); anim.Update(0f);
  for (int k = 0; k < 60; k++) anim.Update(dt);
  var samples = new System.Collections.Generic.List<(float y, float back)>(); float floor = float.MaxValue;
  var pl = lf.position; var pr = rf.position;
  for (int k = 0; k < 240; k++) {
   anim.Update(dt);
   bool leftLow = lf.position.y <= rf.position.y;
   var v = leftLow ? (lf.position - pl) / dt : (rf.position - pr) / dt; float y = leftLow ? lf.position.y : rf.position.y;
   pl = lf.position; pr = rf.position; floor = UnityEngine.Mathf.Min(floor, y);
   samples.Add((y, -UnityEngine.Vector3.Dot(v, go.transform.forward)));
  }
  var backs = new System.Collections.Generic.List<float>(); foreach (var (y, b) in samples) if (y - floor < 0.03f) backs.Add(b);
  backs.Sort(); float planted = backs.Count > 0 ? backs[backs.Count / 2] : 0f;
  sb.AppendLine($"Speed {speed:0.0}: planted foot {planted:0.00} m/s, slide {speed - planted:+0.00;-0.00} m/s ({(speed > 0 ? planted / speed * 100f : 0):0}% of her speed)");
 }
 // Blend continuity.
 anim.Rebind(); anim.SetFloat("Speed", 1.4f); anim.Update(0f);
 var phases = new (string name, int frames, float from, float to)[] { ("walk", 120, 1.4f, 1.4f), ("up", 48, 1.4f, 4.2f), ("run", 120, 4.2f, 4.2f), ("down", 48, 4.2f, 1.4f), ("walk2", 120, 1.4f, 1.4f) };
 UnityEngine.Vector3 PL = lf.localPosition, PR = rf.localPosition, PH = hips.localPosition;
 var Lw = lf.position; var Rw = rf.position; var Hw = hips.position;
 foreach (var (name, frames, from, to) in phases) {
  float mf = 0, mh = 0;
  for (int k = 0; k < frames; k++) {
   anim.SetFloat("Speed", UnityEngine.Mathf.Lerp(from, to, (k + 1f) / frames)); anim.Update(dt);
   mf = UnityEngine.Mathf.Max(mf, UnityEngine.Mathf.Max((lf.position - Lw).magnitude, (rf.position - Rw).magnitude));
   mh = UnityEngine.Mathf.Max(mh, (hips.position - Hw).magnitude);
   Lw = lf.position; Rw = rf.position; Hw = hips.position;
  }
  sb.AppendLine($"  {name,-5}: largest per-frame move, feet {mf * 100f:0.0} cm, hips {mh * 100f:0.0} cm");
 }
} finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
return sb.ToString();
