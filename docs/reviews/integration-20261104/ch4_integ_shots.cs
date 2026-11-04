// Integration round: Chapter 4's new Lion on the road head and at the bridge head in the World, trees above them. Edit mode, fixed-time samples, never saved.
// Road chunks get a temporary mesh collider so the foot plant finds the bricks' tops, as it does in play.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/World.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
for (int n = 3; n <= 4; n++) UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/Ch" + n + "_Tile.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
if (active != "World") return "active scene is " + active;
var dir = "D:/GameDev/YellowBrickRoad/docs/reviews/integration-20261104"; System.IO.Directory.CreateDirectory(dir);
var sb = new System.Text.StringBuilder();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var atm = new YBR.WorldMap.ChunkAtmosphere[5]; var rot = new UnityEngine.Quaternion[5];
foreach (var a in UnityEngine.Object.FindObjectsByType<YBR.WorldMap.ChunkAtmosphere>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
{ int ch = a.gameObject.scene.name[2] - '0'; atm[ch] = a; rot[ch] = a.transform.rotation; }
var sun = UnityEngine.GameObject.Find("Sun").GetComponent<UnityEngine.Light>();
var volA = UnityEngine.GameObject.Find("ChapterLightA").GetComponent<UnityEngine.Rendering.Volume>();
var gradeVol = UnityEngine.GameObject.Find("Grade").GetComponent<UnityEngine.Rendering.Volume>();
var gradeAsset = gradeVol.sharedProfile; var gradeClone = UnityEngine.Object.Instantiate(gradeAsset);
gradeClone.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var gradeAdj); gradeAdj.saturation.value = YBR.Narrative.Ch1DoorLight.k_OzSaturation; gradeVol.sharedProfile = gradeClone;
var A = atm[4];
sun.transform.rotation = rot[4] * A.SunRotation; sun.color = A.SunColor; sun.intensity = A.SunIntensity; sun.shadowStrength = A.ShadowStrength;
UnityEngine.RenderSettings.ambientMode = A.AmbientMode; UnityEngine.RenderSettings.ambientSkyColor = A.AmbientSky; UnityEngine.RenderSettings.ambientEquatorColor = A.AmbientEquator; UnityEngine.RenderSettings.ambientGroundColor = A.AmbientGround;
UnityEngine.RenderSettings.fog = A.Fog; UnityEngine.RenderSettings.fogMode = A.FogMode; UnityEngine.RenderSettings.fogColor = A.FogColor; UnityEngine.RenderSettings.fogDensity = A.FogDensity;
volA.sharedProfile = A.Profile; volA.weight = 1f; UnityEngine.DynamicGI.UpdateEnvironment();
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch4Director>(UnityEngine.FindObjectsInactive.Include);
var ser = new UnityEditor.SerializedObject(director);
var lion = (UnityEngine.Transform)ser.FindProperty("m_Lion").objectReferenceValue;
var bridgeSouth = (UnityEngine.Transform)ser.FindProperty("m_BridgeSouth").objectReferenceValue;
var bridgeTree = (UnityEngine.Transform)ser.FindProperty("m_BridgeTree").objectReferenceValue;
lion.gameObject.SetActive(true);
foreach (var smr in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) smr.forceMatrixRecalculationPerRender = true;
var added = new System.Collections.Generic.List<UnityEngine.Component>();
YBR.Gameplay.RoadPath road = null; var roads = new System.Collections.Generic.List<YBR.Gameplay.RoadPath>();
foreach (var r in UnityEngine.Object.FindObjectsByType<YBR.Gameplay.RoadPath>(UnityEngine.FindObjectsSortMode.None))
{
    if (r.gameObject.scene.name != "Ch4_Tile") continue;
    sb.AppendLine("road in tile: " + r.name + " length " + r.Length.ToString("F1") + " from " + r.PointAt(0f).ToString("F1") + " to " + r.PointAt(r.Length).ToString("F1"));
    roads.Add(r); if (road == null || r.PointAt(0f).z < road.PointAt(0f).z) road = r;
    foreach (var mf in r.GetComponentsInChildren<UnityEngine.MeshFilter>(true)) if (mf.GetComponent<UnityEngine.Collider>() == null && mf.sharedMesh != null) { var mc = mf.gameObject.AddComponent<UnityEngine.MeshCollider>(); mc.sharedMesh = mf.sharedMesh; added.Add(mc); }
}
UnityEngine.Physics.SyncTransforms();
sb.AppendLine("temporary colliders " + added.Count);
float G(float x, float z) { return UnityEngine.Physics.Raycast(new UnityEngine.Vector3(x, lion.position.y + 40f, z), UnityEngine.Vector3.down, out var hit, 90f, ~(1 << 2)) ? hit.point.y : 0f; }
var la = lion.GetComponentInChildren<UnityEngine.Animator>();
var plant = lion.GetComponent<YBR.Gameplay.BeastFootPlant>();
var legs = (YBR.Gameplay.BeastFootPlant.Leg[])typeof(YBR.Gameplay.BeastFootPlant).GetField("m_Legs", flags).GetValue(plant);
var holds = typeof(YBR.Gameplay.BeastFootPlant).GetField("m_Holds", flags);
sb.AppendLine("lion: plant " + (plant != null) + " legs " + legs.Length + " controller " + la.runtimeAnimatorController.name + " clips " + la.runtimeAnimatorController.animationClips.Length);
int walk = UnityEngine.Animator.StringToHash("Walk");
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
cam.nearClipPlane = 0.1f; cam.farClipPlane = 1500f; cam.clearFlags = UnityEngine.CameraClearFlags.Skybox;
var data = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam); data.renderPostProcessing = true; data.volumeLayerMask = ~0;
int W = 1280, H = 720; var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 at, float fov)
{
    cam.fieldOfView = fov; cam.transform.position = from; cam.transform.LookAt(at); cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(dir + "/" + name + ".png", tex.EncodeToPNG());
}
// Walks him along the road's line from `along0`, the plant running each frame; numbers from the stance frames; shots at the end.
void Walk(string name, float along0, float speed)
{
    float rate = UnityEngine.Mathf.Clamp(speed / 1.5625f, 0.5f, 2.4f); const float dt = 1f / 60f;
    var start = road.PointAt(along0); lion.position = new UnityEngine.Vector3(start.x, G(start.x, start.z), start.z);
    la.Rebind(); la.speed = 1f; la.Play(walk, 0, 0f); la.Update(0.0001f); la.speed = rate; holds.SetValue(plant, null);
    float worst = 0f, below = 0f, slipWorst = 0f; var last = new UnityEngine.Vector3[4]; var was = new bool[4]; var slip = new float[4];
    for (int s = 0; s < 240; s++)
    {
        float along = along0 + speed * s * dt;
        var p = road.PointAt(along); var q = road.PointAt(along + 0.5f); var f = q - p; f.y = 0f; lion.rotation = UnityEngine.Quaternion.LookRotation(f);
        lion.position = new UnityEngine.Vector3(p.x, G(p.x, p.z), p.z);
        UnityEngine.Physics.SyncTransforms();
        la.Update(dt); plant.Step(dt);
        float phase = UnityEngine.Mathf.Repeat(la.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f);
        for (int i = 0; i < legs.Length; i++)
        {
            var tip = legs[i].Tip.position; float since = UnityEngine.Mathf.Repeat(phase - legs[i].Lands, 1f); bool stance = since < 0.65f;
            float above = tip.y - (G(tip.x, tip.z) + legs[i].StandingHeight);
            if (stance && s > 60)
            {
                if (was[i]) { slip[i] += new UnityEngine.Vector2(tip.x - last[i].x, tip.z - last[i].z).magnitude; if (slip[i] > slipWorst) slipWorst = slip[i]; } else slip[i] = 0f;
                if (UnityEngine.Mathf.Abs(above) > worst) worst = UnityEngine.Mathf.Abs(above);
            }
            if (s > 60 && above < below) below = above;
            was[i] = stance && s > 60; last[i] = tip;
        }
        if (s == 200 || s == 215 || s == 230)
        {
            var side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, f.normalized);
            var feet = lion.position + UnityEngine.Vector3.up * 0.25f;
            Shot(name + "_paws_" + s, feet + side * 3.2f + UnityEngine.Vector3.up * 0.1f - f.normalized * 0.2f, feet, 35f);
        }
    }
    var fw = lion.forward; var at = lion.position;
    sb.AppendLine($"{name}: lion at {at:F1}, {speed} m/s: worst paw height in stance {worst * 100f:F1} cm, lowest below ground {below * 100f:F1} cm, worst slip {slipWorst * 100f:F1} cm");
    Shot(name + "_behind", at - fw * 5.5f + UnityEngine.Vector3.up * 2.1f, at + UnityEngine.Vector3.up * 0.9f, 55f);
    Shot(name + "_trees", at - fw * 3f + UnityEngine.Vector3.up * 1.6f, at + fw * 22f + UnityEngine.Vector3.up * 9f, 60f);
}
var oldFade = UnityEngine.LODGroup.crossFadeAnimationDuration;
var oldStorm = UnityEngine.Shader.GetGlobalFloat("_YBR_WindStorm");
UnityEngine.Shader.SetGlobalFloat("_YBR_WindStorm", 0f);
UnityEngine.Shader.SetGlobalFloat("_YBR_WindClock", 100f);
try
{
    UnityEngine.LODGroup.crossFadeAnimationDuration = 0.001f;
    Walk("roadhead", 2f, 1.75f);
    // The piece of road that ends nearest the bridge's south end, walked up to its last 1.5 m.
    float bestEnd = 1e9f; foreach (var r in roads) { float d = (r.PointAt(r.Length) - bridgeSouth.position).magnitude; if (d < bestEnd) { bestEnd = d; road = r; } }
    sb.AppendLine($"bridge south {bridgeSouth.position:F1}; road end {road.PointAt(road.Length):F1}, {bestEnd:F1} m from it");
    Walk("bridgehead", road.Length - 8.5f, 1.75f);
    var at = bridgeSouth.position; var look = bridgeTree != null ? bridgeTree.position : at;
    Shot("bridgehead_view", at + new UnityEngine.Vector3(-3f, 3f, -11f), at + UnityEngine.Vector3.forward * 6f, 55f);
    sb.AppendLine("bridge tree at " + look.ToString("F1"));
    // The trees: fixed-clock frames, as N-33's measure.
    var from = lion.position - lion.forward * 3f + UnityEngine.Vector3.up * 1.6f; var to = lion.position + lion.forward * 22f + UnityEngine.Vector3.up * 9f;
    cam.fieldOfView = 60f; cam.transform.position = from; cam.transform.LookAt(to);
    UnityEngine.Color32[] prev = null; float sum = 0f; int frames = 0;
    for (int i = 0; i <= 10; i++)
    {
        UnityEngine.Shader.SetGlobalFloat("_YBR_WindClock", 100f + i * 0.1f);
        cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
        var px = tex.GetPixels32();
        if (prev != null) { long d = 0; for (int p = 0; p < px.Length; p++) d += (System.Math.Abs(px[p].r - prev[p].r) + System.Math.Abs(px[p].g - prev[p].g) + System.Math.Abs(px[p].b - prev[p].b)) / 3; sum += d / (float)px.Length; frames++; }
        prev = px;
    }
    sb.AppendLine($"trees at the bridge head: mean change {sum / frames:F2}/255 a 0.1 s frame; storm global 0 (was {oldStorm})");
}
finally
{
    UnityEngine.Shader.SetGlobalFloat("_YBR_WindClock", 0f);
    UnityEngine.Shader.SetGlobalFloat("_YBR_WindStorm", oldStorm);
    UnityEngine.LODGroup.crossFadeAnimationDuration = oldFade;
    gradeVol.sharedProfile = gradeAsset;
    foreach (var c in added) if (c != null) UnityEngine.Object.DestroyImmediate(c);
    UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(gradeClone);
}
System.IO.File.WriteAllText(dir + "/numbers.txt", sb.ToString());
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/World.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
