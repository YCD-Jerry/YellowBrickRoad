// N-100: where Chapter 4's tile meets Chapter 5's: both opened together, the ground either side of the seam (Chapter 4's z 30) across the width of the land, and the road's edge. Reads only; the World is put back by the job after.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var a = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/Ch4_Tile.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var b = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/World/Ch5_Tile.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
UnityEngine.Physics.SyncTransforms();
UnityEngine.Vector3 Off(UnityEngine.SceneManagement.Scene s) { foreach (var r in s.GetRootGameObjects()) if (r.GetComponent<YBR.WorldMap.ChunkRoot>() != null) return r.transform.position; return UnityEngine.Vector3.zero; }
var off = Off(a); var offB = Off(b); var sb = new System.Text.StringBuilder("Ch4 tile at " + off.ToString("F1") + ", Ch5 tile at " + offB.ToString("F1") + "\n");
const int solid = ~(1 << 2);
float Down(float x, float z, out string what) { what = "none"; if (UnityEngine.Physics.Raycast(new UnityEngine.Vector3(x + off.x, off.y + 40f, z + off.z), UnityEngine.Vector3.down, out var h, 120f, solid)) { what = h.collider.gameObject.scene.name; return h.point.y - off.y; } return -99f; }
float worst = 0f, worstX = 0f; int holes = 0, n = 0;
for (float x = -60f; x <= 60f; x += 1f)
{
    float south = Down(x, 29.6f, out var sa), north = Down(x, 30.4f, out var sn); n++;
    if (south < -50f || north < -50f) { holes++; continue; }
    float d = UnityEngine.Mathf.Abs(north - south); if (d > worst) { worst = d; worstX = x; }
    if (x % 10f == 0f) sb.Append("  x " + x.ToString("F0") + ": south " + south.ToString("F2") + " (" + sa + ") north " + north.ToString("F2") + " (" + sn + ")\n");
}
sb.Append("Across the seam, x -60 to 60: biggest step " + worst.ToString("F2") + " m at x " + worstX.ToString("F0") + ", " + holes + " of " + n + " places with no ground on one side\n");
System.IO.File.AppendAllText("D:/GameDev/YellowBrickRoad/docs/reviews/ch4-playtest-20261105/north_bank.txt", sb + "\n");
return sb.ToString().Substring(sb.Length - 90);
