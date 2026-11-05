// N-132: the chop clip sampled through his real TalkFacing (LateUpdate by reflection), Attend on the wood and a talk Look at Dorothy underneath: how far his face is from the wood through the swing, where his hand is against the trunk, and the death page's title width in both languages. Edit mode, nothing saved (hand_back drops it).
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var sb = new System.Text.StringBuilder();
var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch4Director>(UnityEngine.FindObjectsInactive.Include); var ser = new UnityEditor.SerializedObject(d);
var clip = (UnityEngine.AnimationClip)ser.FindProperty("m_ChopClip").objectReferenceValue; var tin = (UnityEngine.Transform)ser.FindProperty("m_TinMan").objectReferenceValue;
var stand = (UnityEngine.Transform)ser.FindProperty("m_ChopStand").objectReferenceValue; var trunk = (UnityEngine.Transform)ser.FindProperty("m_BridgeTree").objectReferenceValue;
var animator = tin.GetComponentInChildren<UnityEngine.Animator>(true);
var flat = trunk.position - stand.position; flat.y = 0f;
tin.SetPositionAndRotation(stand.position, UnityEngine.Quaternion.LookRotation(flat));
sb.Append("stand to trunk " + flat.magnitude.ToString("F2") + " m\n");
var head = animator.GetBoneTransform(UnityEngine.HumanBodyBones.Head); var hand = animator.GetBoneTransform(UnityEngine.HumanBodyBones.RightHand);
var face = YBR.Gameplay.TalkFacing.Of(tin); var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var late = typeof(YBR.Gameplay.TalkFacing).GetMethod("LateUpdate", flags); var find = typeof(YBR.Gameplay.TalkFacing).GetMethod("Find", flags); var weight = typeof(YBR.Gameplay.TalkFacing).GetField("m_AttendWeight", flags); var axis = typeof(YBR.Gameplay.TalkFacing).GetField("m_Face", flags);
find.Invoke(face, null);
var aim = new UnityEngine.Vector3(trunk.position.x, tin.position.y + 1.05f, trunk.position.z);
var player = (UnityEngine.Transform)null; foreach (var a in scene.GetRootGameObjects()) foreach (var t in a.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == "Scarecrow" && player == null) player = t;
face.Look(player, false);
clip.SampleAnimation(animator.gameObject, 0f); face.Attend(aim); weight.SetValue(face, 1f); late.Invoke(face, null);
var faceAxis = (UnityEngine.Vector3)axis.GetValue(face);
foreach (var t in new[] { 0f, 0.15f, 0.3f, 0.4f, 0.5f, 0.6f, 0.8f, 1f })
{
    clip.SampleAnimation(animator.gameObject, t * clip.length);
    tin.SetPositionAndRotation(stand.position, UnityEngine.Quaternion.LookRotation(flat));
    float before = UnityEngine.Vector3.Angle(head.TransformDirection(faceAxis), aim - head.position);
    var localHand = tin.InverseTransformPoint(hand.position);
    weight.SetValue(face, 1f); late.Invoke(face, null);
    float after = UnityEngine.Vector3.Angle(head.TransformDirection(faceAxis), aim - head.position);
    sb.Append("  " + t.ToString("F2") + ": face off the wood " + before.ToString("F0") + " deg by the clip, " + after.ToString("F0") + " with Attend; right hand right " + localHand.x.ToString("F2") + " up " + localHand.y.ToString("F2") + " ahead " + localHand.z.ToString("F2") + "\n");
}
face.EndAttend();
var font = UnityEngine.Object.FindFirstObjectByType<TMPro.TMP_Text>(UnityEngine.FindObjectsInactive.Include)?.font;
var go = new UnityEngine.GameObject("TmpWords"); var words = go.AddComponent<TMPro.TextMeshProUGUI>(); if (font != null) words.font = font; words.fontSize = 150f; words.fontStyle = TMPro.FontStyles.Bold;
foreach (var s in new[] { "Dorothy is dead", "\u591a\u841d\u897f\u6b7b\u4ea1" }) { var size = words.GetPreferredValues(s); sb.Append("title '" + s + "' at 150: " + size.x.ToString("F0") + " x " + size.y.ToString("F0") + " in a box 1536 x 216, font " + (font != null ? font.name : "none") + "\n"); }
UnityEngine.Object.DestroyImmediate(go);
System.IO.File.WriteAllText("D:/GameDev/YellowBrickRoad/docs/reviews/ch4-playtest-20261105/chop_look.txt", sb.ToString());
return "written";
