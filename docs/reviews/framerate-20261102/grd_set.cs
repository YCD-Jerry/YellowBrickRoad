// Turns the GPU Resident Drawer on or off in memory (file grd_mode.txt: 1/0), never saved; prints whether Unity says it is on.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var rp = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.QualitySettings.renderPipeline;
bool on = System.IO.File.ReadAllText("D:/GameDev/_eval/perf/grd_mode.txt").Trim() == "1";
rp.gpuResidentDrawerMode = on ? UnityEngine.Rendering.GPUResidentDrawerMode.InstancedDrawing : UnityEngine.Rendering.GPUResidentDrawerMode.Disabled;
rp.gpuResidentDrawerEnableOcclusionCullingInCameras = on;
UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
foreach (var w in UnityEngine.Resources.FindObjectsOfTypeAll(System.Type.GetType("UnityEditor.GameView,UnityEditor"))) ((UnityEditor.EditorWindow)w).Repaint();
var t = System.Type.GetType("UnityEngine.Rendering.GPUResidentDrawer,Unity.RenderPipelines.GPUDriven.Runtime") ?? System.Type.GetType("UnityEngine.Rendering.GPUResidentDrawer,Unity.RenderPipelines.Core.Runtime");
string en = "?"; if (t != null) { var m = t.GetMethod("IsEnabled", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic); if (m != null) en = m.Invoke(null, null).ToString(); }
string why = "?"; if (t != null) { foreach (var m in t.GetMethods(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)) if (m.Name == "IsGPUResidentDrawerSupportedBySRP") { var args = new object[] { null, null, null }; try { var ps = m.GetParameters(); args = new object[ps.Length]; args[0] = rp; var ok = m.Invoke(null, args); why = ok + " " + string.Join(" ", args); } catch (System.Exception e) { why = e.GetType().Name; } } }
return "grd mode " + rp.gpuResidentDrawerMode + " enabled " + en + " supported " + why;
