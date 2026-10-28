if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch2_Scarecrow.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var sb = new System.Text.StringBuilder();
var basket = UnityEngine.GameObject.Find("Basket");
string Path(UnityEngine.Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
var dor = UnityEngine.GameObject.Find("Dorothy").transform;
sb.AppendLine("basket " + Path(basket.transform) + " worldY-feet " + (basket.transform.position.y - dor.position.y).ToString("F2") + " localPos " + basket.transform.localPosition.ToString("F2") + " lossy " + basket.transform.lossyScale.ToString("F2"));
var anim = dor.GetComponentInChildren<UnityEngine.Animator>();
var lh = anim.GetBoneTransform(UnityEngine.HumanBodyBones.LeftHand); var rh = anim.GetBoneTransform(UnityEngine.HumanBodyBones.RightHand);
sb.AppendLine("LeftHand " + Path(lh) + " y " + (lh.position.y - dor.position.y).ToString("F2") + "; RightHand y " + (rh.position.y - dor.position.y).ToString("F2"));
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(active, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
