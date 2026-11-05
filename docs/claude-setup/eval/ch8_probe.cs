if (UnityEditor.EditorApplication.isPlaying) return "playing";
var t = System.Type.GetType("YBR.EditorTools.Ch8PropArt, Assembly-CSharp-Editor");
var f = System.Type.GetType("YBR.Gameplay.BalloonFill, Assembly-CSharp");
return "compiling=" + UnityEditor.EditorApplication.isCompiling + " updating=" + UnityEditor.EditorApplication.isUpdating + " Ch8PropArt=" + (t != null) + " BalloonFill=" + (f != null) + " scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
