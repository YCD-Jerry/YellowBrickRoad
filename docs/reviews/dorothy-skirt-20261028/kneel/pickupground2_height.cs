// A_Dorothy_PickUpGround2 on SK_DorothyOz (no controller, no foot IK), 24 fixed times: the lowest vertex of the baked
// mesh, the lowest knee point (LowerLeg bone head) and the lowest toe (Toes bone), relative to the ground (y 0).
if (UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Edit mode required");
var sb = new System.Text.StringBuilder();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try {
 var go = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Characters/Dorothy/SK_DorothyOz.fbx"));
 UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene); go.transform.SetPositionAndRotation(UnityEngine.Vector3.zero, UnityEngine.Quaternion.identity);
 var anim = go.GetComponentInChildren<UnityEngine.Animator>(); anim.applyRootMotion = false; anim.cullingMode = UnityEngine.AnimatorCullingMode.AlwaysAnimate;
 var smr = go.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>();
 var bw = smr.sharedMesh.boneWeights; var bones = smr.bones;
 var part = new int[bw.Length]; // 1 leg/shoe, 2 skirt, 0 other
 for (int k = 0; k < bw.Length; k++) { var n = bones[bw[k].boneIndex0] ? bones[bw[k].boneIndex0].name : ""; part[k] = n.StartsWith("Skirt_") ? 2 : (n.Contains("Leg") && !n.Contains("UpLeg")) || n.Contains("Foot") || n.Contains("Toe") ? 1 : 0; }
 UnityEngine.AnimationClip clip = null;
 foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Characters/Dorothy/Animations/A_Dorothy_PickUpGround2.fbx")) if (a is UnityEngine.AnimationClip c && !c.name.StartsWith("__preview")) clip = c;
 var graph = UnityEngine.Playables.PlayableGraph.Create("h");
 var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "o", anim);
 var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip); play.SetApplyFootIK(false);
 UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, play);
 var kl = anim.GetBoneTransform(UnityEngine.HumanBodyBones.LeftLowerLeg); var kr = anim.GetBoneTransform(UnityEngine.HumanBodyBones.RightLowerLeg);
 var tl = anim.GetBoneTransform(UnityEngine.HumanBodyBones.LeftToes); var tr = anim.GetBoneTransform(UnityEngine.HumanBodyBones.RightToes);
 sb.Append($"len {clip.length:0.00}s\n");
 for (int i = 0; i <= 24; i++) {
  UnityEngine.Playables.PlayableExtensions.SetTime(play, (double)(clip.length * i / 24f)); graph.Evaluate(0f);
  var m = new UnityEngine.Mesh(); smr.BakeMesh(m); float low = 9f, leg = 9f, skirt = 9f; var vs = m.vertices;
  for (int k = 0; k < vs.Length; k++) { float y = (smr.transform.position + smr.transform.rotation * vs[k]).y; low = UnityEngine.Mathf.Min(low, y); if (part[k] == 1) leg = UnityEngine.Mathf.Min(leg, y); if (part[k] == 2) skirt = UnityEngine.Mathf.Min(skirt, y); }
  UnityEngine.Object.DestroyImmediate(m);
  sb.Append($"t {i / 24f:0.00}: lowest {low * 100:0.0} cm (legs+shoes {leg * 100:0.0}, skirt {skirt * 100:0.0}), knee {UnityEngine.Mathf.Min(kl.position.y, kr.position.y) * 100:0.0} cm, toe {UnityEngine.Mathf.Min(tl.position.y, tr.position.y) * 100:0.0} cm\n");
 }
 graph.Destroy();
} finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
return sb.ToString();
