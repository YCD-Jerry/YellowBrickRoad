// G-13: settings and editor facts that decide the frame rate, read only.
var s = new System.Text.StringBuilder();
s.AppendLine($"gpu {UnityEngine.SystemInfo.graphicsDeviceName} api {UnityEngine.SystemInfo.graphicsDeviceType} vram {UnityEngine.SystemInfo.graphicsMemorySize} MB cpu {UnityEngine.SystemInfo.processorType} x{UnityEngine.SystemInfo.processorCount} ram {UnityEngine.SystemInfo.systemMemorySize} MB");
s.AppendLine($"computeShaders {UnityEngine.SystemInfo.supportsComputeShaders} instancing {UnityEngine.SystemInfo.supportsInstancing} graphicsJobs {UnityEditor.PlayerSettings.graphicsJobs} activeBuild {UnityEditor.EditorUserBuildSettings.activeBuildTarget}");
s.AppendLine($"quality {UnityEngine.QualitySettings.names[UnityEngine.QualitySettings.GetQualityLevel()]} vSync {UnityEngine.QualitySettings.vSyncCount} targetFrameRate {UnityEngine.Application.targetFrameRate} lodBias {UnityEngine.QualitySettings.lodBias} rp {UnityEngine.QualitySettings.renderPipeline.name}");
s.AppendLine("standalone APIs " + string.Join(",", UnityEditor.PlayerSettings.GetGraphicsAPIs(UnityEditor.BuildTarget.StandaloneWindows64)) + " auto " + UnityEditor.PlayerSettings.GetUseDefaultGraphicsAPIs(UnityEditor.BuildTarget.StandaloneWindows64));
s.AppendLine("interactionMode " + UnityEditor.EditorPrefs.GetInt("InteractionMode", -1) + " idleTimeMs " + UnityEditor.EditorPrefs.GetInt("ApplicationIdleTime", -1) + " runInBackground " + UnityEngine.Application.runInBackground);
s.AppendLine("enterPlayOptions " + UnityEditor.EditorSettings.enterPlayModeOptionsEnabled + " " + UnityEditor.EditorSettings.enterPlayModeOptions + " asyncShaders " + UnityEditor.EditorSettings.asyncShaderCompilation);
foreach (var w in UnityEngine.Resources.FindObjectsOfTypeAll<UnityEditor.EditorWindow>()) s.AppendLine($"window {w.GetType().Name} docked {w.docked} visible {w.hasFocus} {w.position.width:0}x{w.position.height:0}");
UnityEditor.PlayModeWindow.GetRenderingResolution(out uint gw, out uint gh); s.AppendLine($"game view renders {gw}x{gh}");
var gv = System.Type.GetType("UnityEditor.GameView,UnityEditor");
foreach (var w in UnityEngine.Resources.FindObjectsOfTypeAll(gv)) { foreach (var p in new[] { "vSyncEnabled", "lowResolutionForAspectRatios", "stats", "showGizmos" }) { var pr = gv.GetProperty(p, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic); if (pr != null) s.AppendLine("  gameview " + p + " " + pr.GetValue(w)); } }
s.AppendLine("screen " + UnityEngine.Screen.currentResolution + " dpi " + UnityEngine.Screen.dpi);
foreach (var f in new[] { "Assets/Settings/PC_RPAsset.asset" }) { var rp = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>(f); s.AppendLine($"{rp.name} srpBatcher {rp.useSRPBatcher} grd {rp.gpuResidentDrawerMode} occl {rp.gpuResidentDrawerEnableOcclusionCullingInCameras} hdr {rp.supportsHDR} opaque {rp.supportsCameraOpaqueTexture} depth {rp.supportsCameraDepthTexture} opaqueDownsample {rp.opaqueDownsampling}"); }
s.AppendLine("brgStripping " + new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]).FindProperty("m_BrgStripping").intValue);
System.IO.File.WriteAllText("D:/GameDev/_eval/perf/facts.txt", s.ToString());
return "facts written";
