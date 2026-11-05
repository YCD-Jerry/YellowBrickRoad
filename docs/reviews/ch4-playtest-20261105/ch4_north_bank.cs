// N-100: the far end of the bridge, measured in the open scene (the chapter's own or its tile, joined or not): how the fallen tree and the ramp sit on the ground, whether the way off the ramp can be walked (her controller: slope 45, step 0.3), and the ground under where the friends land. Reads only.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
string path = System.IO.File.ReadAllText("D:/GameDev/_wip/n55/north_scene.txt").Trim();
var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path);
var all = new System.Collections.Generic.Dictionary<string, UnityEngine.Transform>();
foreach (var r in scene.GetRootGameObjects()) foreach (var t in r.GetComponentsInChildren<UnityEngine.Transform>(true)) if (!all.ContainsKey(t.name)) all[t.name] = t;
var sb = new System.Text.StringBuilder(path + "\n");
UnityEngine.Transform root = null; foreach (var r in scene.GetRootGameObjects()) if (r.GetComponent<YBR.WorldMap.ChunkRoot>() != null) root = r.transform;
var off = root != null ? root.position : UnityEngine.Vector3.zero; sb.Append("offset " + off.ToString("F1") + "\n");
var deck = all["BridgeDeck"].gameObject; deck.SetActive(false); UnityEngine.Physics.SyncTransforms();
const int solid = ~(1 << 2);
float Down(float x, float z) => UnityEngine.Physics.Raycast(new UnityEngine.Vector3(x + off.x, off.y + 40f, z + off.z), UnityEngine.Vector3.down, out var h, 120f, solid) ? h.point.y - off.y : -99f;
var north = all["BridgeNorth"].position - off; var south = all["BridgeSouth"].position - off; var lands = all["TreeLandsAt"].position - off;
sb.Append("BridgeSouth " + south.ToString("F2") + " BridgeNorth " + north.ToString("F2") + " TreeLandsAt " + lands.ToString("F2") + "\n");
sb.Append("Along the tree (x " + lands.x.ToString("F1") + "): trunk taken as a 2 degree line from where it lands, radius 0.72 to 0.53\n");
float tan = UnityEngine.Mathf.Tan(2f * UnityEngine.Mathf.Deg2Rad);
for (float z = 23f; z <= 33.01f; z += 1f)
{
    float g = Down(lands.x, z); float along = z - lands.z; float axis = lands.y - tan * along; float radius = UnityEngine.Mathf.Lerp(0.72f, 0.53f, UnityEngine.Mathf.Clamp01(along / 15.2f));
    sb.Append("  z " + z.ToString("F0") + " ground " + g.ToString("F2") + " top " + (axis + radius).ToString("F2") + " under " + (axis - radius).ToString("F2") + " buried " + (g - (axis - radius)).ToString("F2") + " above " + (axis + radius - g).ToString("F2") + "\n");
}
foreach (var name in new[] { "LogOnBank", "RampOff", "Walk", "RailEast", "RailWest", "RailEnd", "RampSouth" }) { if (!all.TryGetValue(name, out var t)) { sb.Append("  " + name + " MISSING\n"); continue; } var c = t.GetComponent<UnityEngine.Collider>(); deck.SetActive(true); UnityEngine.Physics.SyncTransforms(); var b = c != null ? c.bounds : new UnityEngine.Bounds(t.position, UnityEngine.Vector3.zero); deck.SetActive(false); sb.Append("  " + name + " y " + (b.min.y - off.y).ToString("F2") + " to " + (b.max.y - off.y).ToString("F2") + ", z " + (b.min.z - off.z).ToString("F2") + " to " + (b.max.z - off.z).ToString("F2") + ", x " + (b.min.x - off.x).ToString("F2") + " to " + (b.max.x - off.x).ToString("F2") + "\n"); }
deck.SetActive(true); UnityEngine.Physics.SyncTransforms();
// Her way off: down the lane the friends use, every 10 cm.
float last = float.MinValue, worstStep = 0f, worstSlope = 0f, worstAt = 0f, worstStepAt = 0f; float Lane(float z) => UnityEngine.Mathf.Lerp(south.x, north.x, UnityEngine.Mathf.InverseLerp(north.z - 6f, north.z - 2.4f, z));
for (float z = south.z + 3f; z <= north.z - 1f; z += 0.1f)
{
    float y = Down(Lane(z), z);
    if (last > float.MinValue) { float step = UnityEngine.Mathf.Abs(y - last); float slope = UnityEngine.Mathf.Atan2(step, 0.1f) * UnityEngine.Mathf.Rad2Deg; if (step > worstStep) { worstStep = step; worstStepAt = z; } if (slope > worstSlope) { worstSlope = slope; worstAt = z; } }
    last = y;
}
sb.Append("Lane from z " + (south.z + 3f).ToString("F1") + " to " + (north.z - 1f).ToString("F1") + ": biggest step " + worstStep.ToString("F2") + " m at z " + worstStepAt.ToString("F1") + ", steepest " + worstSlope.ToString("F0") + " deg at z " + worstAt.ToString("F1") + "; ramp foot (z " + (north.z - 2.4f).ToString("F1") + ") " + Down(north.x, north.z - 2.4f).ToString("F2") + ", end marker ground " + Down(north.x, north.z).ToString("F2") + "\n");
float rampFrom = north.z - 6f + 0.25f * 3.6f; float rampTop = Down(Lane(rampFrom), rampFrom), rampFoot = Down(north.x, north.z - 2.4f);
sb.Append("Ramp: from z " + rampFrom.ToString("F1") + " y " + rampTop.ToString("F2") + " to z " + (north.z - 2.4f).ToString("F1") + " y " + rampFoot.ToString("F2") + ", average slope " + (UnityEngine.Mathf.Atan2(UnityEngine.Mathf.Abs(rampTop - rampFoot), new UnityEngine.Vector2(Lane(rampFrom) - north.x, rampFrom - north.z + 2.4f).magnitude) * UnityEngine.Mathf.Rad2Deg).ToString("F0") + " deg\n");
deck.SetActive(false);
foreach (var (who, dx, dz) in new[] { ("Toto", -1.8f, -3.4f), ("Tin", -1.2f, -5.2f), ("Scarecrow", -7.2f, -3.4f), ("Lion", -4.2f, -2.6f) }) sb.Append("  " + who + " landing (" + (north.x + dx).ToString("F1") + ", " + (north.z + dz).ToString("F1") + ") ground " + Down(north.x + dx, north.z + dz).ToString("F2") + "\n");
System.IO.File.AppendAllText("D:/GameDev/YellowBrickRoad/docs/reviews/ch4-playtest-20261105/north_bank.txt", sb + "\n");
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return "written";
