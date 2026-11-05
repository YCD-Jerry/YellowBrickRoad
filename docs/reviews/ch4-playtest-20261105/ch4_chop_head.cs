// N-132: where the chop clip itself points the Tin Woodman's head, without any talk: yaw and pitch from his body's forward through the swing, against his own stance at the clip's start and the idle. Edit mode, nothing saved (hand_back drops it).
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var sb = new System.Text.StringBuilder();
var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch4Director>(UnityEngine.FindObjectsInactive.Include); var ser = new UnityEditor.SerializedObject(d);
var clip = (UnityEngine.AnimationClip)ser.FindProperty("m_ChopClip").objectReferenceValue; var tin = (UnityEngine.Transform)ser.FindProperty("m_TinMan").objectReferenceValue;
var animator = tin.GetComponentInChildren<UnityEngine.Animator>(true);
sb.Append("clip " + clip.name + " " + clip.length.ToString("F2") + " s, human " + animator.isHuman + "\n");
var head = animator.GetBoneTransform(UnityEngine.HumanBodyBones.Head); var hips = animator.GetBoneTransform(UnityEngine.HumanBodyBones.Hips);
var bind = animator.avatar != null ? head.InverseTransformDirection(tin.forward) : UnityEngine.Vector3.forward;
sb.Append("as he stands in the scene: head axis for his forward " + bind.ToString("F2") + "\n");
foreach (var t in new[] { 0f, 0.15f, 0.3f, 0.4f, 0.5f, 0.6f, 0.8f, 1f })
{
    clip.SampleAnimation(animator.gameObject, t * clip.length);
    var look = head.TransformDirection(bind); var local = tin.InverseTransformDirection(look); var chest = tin.InverseTransformDirection(hips.forward);
    sb.Append("  " + t.ToString("F2") + ": head yaw " + (UnityEngine.Mathf.Atan2(local.x, local.z) * UnityEngine.Mathf.Rad2Deg).ToString("F0") + " pitch " + (UnityEngine.Mathf.Asin(UnityEngine.Mathf.Clamp(local.y, -1f, 1f)) * UnityEngine.Mathf.Rad2Deg).ToString("F0") + ", hips yaw " + (UnityEngine.Mathf.Atan2(chest.x, chest.z) * UnityEngine.Mathf.Rad2Deg).ToString("F0") + "\n");
}
System.IO.File.WriteAllText("D:/GameDev/YellowBrickRoad/docs/reviews/ch4-playtest-20261105/chop_head.txt", sb.ToString());
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return "written";
