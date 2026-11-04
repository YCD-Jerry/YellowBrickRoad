// N-32: Chapter 3's done state with its Tin Woodman copy dropped: do the chopped trees and their trunk colliders go?
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/Ch3_Tile.unity");
var flag = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var ch3 = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch3Director>(UnityEngine.FindObjectsInactive.Include);
var s3 = new UnityEditor.SerializedObject(ch3);
var tin = (UnityEngine.Transform)s3.FindProperty("m_TinMan").objectReferenceValue;
UnityEngine.Object.DestroyImmediate(tin.gameObject);
var blocks = s3.FindProperty("m_TreeBlocks"); var chops = s3.FindProperty("m_ChopTrees");
int Active() { int n = 0; for (int i = 0; i < blocks.arraySize; i++) { var b = blocks.GetArrayElementAtIndex(i).objectReferenceValue as UnityEngine.GameObject; if (b != null && b.activeInHierarchy) n++; } return n; }
var find = ch3.GetType().GetMethod("FindTree", flag | System.Reflection.BindingFlags.Static);
int Trees() { int n = 0; for (int i = 0; i < chops.arraySize; i++) { var spot = chops.GetArrayElementAtIndex(i).objectReferenceValue; if (spot == null) continue; var tree = find.Invoke(ch3, new object[] { spot }) as UnityEngine.Component; if (tree != null && tree.gameObject.activeInHierarchy) n++; } return n; }
string before = "trees standing " + Trees() + " of " + chops.arraySize + ", trunk colliders " + Active() + " of " + blocks.arraySize;
string after;
try { typeof(YBR.Narrative.Ch3Director).GetMethod("ApplyDoneState", flag).Invoke(ch3, null); after = "trees standing " + Trees() + ", trunk colliders " + Active(); }
catch (System.Exception e) { after = (e.InnerException ?? e).ToString().Split('\n')[0]; }
UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
return before + " -> " + after;
