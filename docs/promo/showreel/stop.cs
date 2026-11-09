// Leave Play; put back what the capture set in memory.
UnityEngine.Time.captureFramerate = 0;
var s = UnityEngine.InputSystem.InputSystem.settings;
s.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.ResetAndDisableNonBackgroundDevices;
s.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.PointersAndKeyboardsRespectGameViewFocus;
UnityEngine.Shader.SetGlobalFloat("_YBR_WindStorm", 0f);
UnityEditor.EditorApplication.isPlaying = false;
return "stopping";
