if (UnityEditor.EditorApplication.isPlaying) return "playing";
var t = System.Type.GetType("YBR.EditorTools.Ch7PropArt, Assembly-CSharp-Editor");
var m = t?.GetMethod("Masonry", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
return "compiling=" + UnityEditor.EditorApplication.isCompiling + " updating=" + UnityEditor.EditorApplication.isUpdating + " Ch7Castle=" + (m != null) + " scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
