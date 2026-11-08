// Round 16 (N-275..277): her eye's reach over the maze by real physics (the same mask as WitchBoss), dark stretches, way lengths; the emerald up and down; the turn to the well. Edit mode; nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string path = "Assets/_Project/Scenes/Ch7_WickedWitch.unity";
const string folder = "D:/GameDev/YellowBrickRoad/docs/reviews/round16/ch7/";
System.IO.Directory.CreateDirectory(folder);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var sb = new System.Text.StringBuilder();
var d = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch7Director>(UnityEngine.FindObjectsInactive.Include); var ser = new UnityEditor.SerializedObject(d);
var maze = (YBR.Narrative.Ch7Maze)ser.FindProperty("m_Maze").objectReferenceValue;
var witch = (UnityEngine.Transform)ser.FindProperty("m_Witch").objectReferenceValue;
var player = ((UnityEngine.Component)ser.FindProperty("m_Player").objectReferenceValue).transform;
var tree = (UnityEngine.Transform)ser.FindProperty("m_Tree").objectReferenceValue;
var gemSpot = (YBR.Gameplay.Interactable)ser.FindProperty("m_TreeEmerald").objectReferenceValue;
var glint = (UnityEngine.GameObject)ser.FindProperty("m_TreeEmeraldGlint").objectReferenceValue;
foreach (var s in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) s.forceMatrixRecalculationPerRender = true;
witch.gameObject.SetActive(true);
witch.position = maze.Dais.position + UnityEngine.Vector3.up * 0.6f;
maze.Pose(1f); UnityEngine.Physics.SyncTransforms();
var boss = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.WitchBoss>(UnityEngine.FindObjectsInactive.Include);
var eyeAt = maze.Dais.position + UnityEngine.Vector3.up * 1.6f;
sb.Append($"eye for the test {eyeAt:F2} (her eye {boss.Eye:F2})\n");
int nx = 14, nz = 14; const int all = ~0, sight = ~(1 << 2);
UnityEngine.Vector3 C(int i, int j, float y) => new UnityEngine.Vector3(-250f + (i + 0.5f) * 2f, y, -14f + (j + 0.5f) * 2f);
bool Wall(int i, int j, int ni, int nj)
{
    var from = C(i, j, 1f); var to = C(ni, nj, 1f);
    foreach (var h in UnityEngine.Physics.RaycastAll(from, (to - from).normalized, 2f, all, UnityEngine.QueryTriggerInteraction.Ignore))
        if (h.collider.name.StartsWith("Maze")) return true;
    return false;
}
int[,] Walk(int si, int sj)
{
    var dist = new int[nx, nz];
    for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) dist[i, j] = -1;
    var q = new System.Collections.Generic.Queue<(int, int)>(); dist[si, sj] = 0; q.Enqueue((si, sj));
    while (q.Count > 0) { var (a, b) = q.Dequeue(); foreach (var (na, nb) in new[] { (a + 1, b), (a - 1, b), (a, b + 1), (a, b - 1) }) { if (na < 0 || nb < 0 || na >= nx || nb >= nz || dist[na, nb] >= 0 || Wall(a, b, na, nb)) continue; dist[na, nb] = dist[a, b] + 1; q.Enqueue((na, nb)); } }
    return dist;
}
var dist0 = Walk(nx - 1, 7);
var lit = new bool[nx, nz]; int cells = 0, litN = 0, litFar = 0, far = 0;
var map = new System.Text.StringBuilder();
for (int j = nz - 1; j >= 0; j--)
{
    for (int i = 0; i < nx; i++)
    {
        if (dist0[i, j] < 0) { map.Append('#'); continue; }
        cells++;
        foreach (var off in new[] { UnityEngine.Vector3.zero, new UnityEngine.Vector3(0.55f, 0, 0.55f), new UnityEngine.Vector3(-0.55f, 0, 0.55f), new UnityEngine.Vector3(0.55f, 0, -0.55f), new UnityEngine.Vector3(-0.55f, 0, -0.55f) })
        {
            var p = C(i, j, 0.9f) + off;
            if (UnityEngine.Vector3.Distance(p, eyeAt) <= 21f && !UnityEngine.Physics.Linecast(eyeAt, p, sight, UnityEngine.QueryTriggerInteraction.Ignore)) { lit[i, j] = true; break; }
        }
        if (lit[i, j]) litN++;
        bool isFar = UnityEngine.Mathf.Abs(i - 7) > 3 || UnityEngine.Mathf.Abs(j - 7) > 3;
        if (isFar) { far++; if (lit[i, j]) litFar++; }
        map.Append(lit[i, j] ? 'o' : '.');
    }
    map.Append('\n');
}
int biggest = 0, groups = 0; var seen = new bool[nx, nz];
for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
{
    if (dist0[i, j] < 0 || lit[i, j] || seen[i, j]) continue; int size = 0; groups++; var s = new System.Collections.Generic.Stack<(int, int)>(); s.Push((i, j)); seen[i, j] = true;
    while (s.Count > 0) { var (a, b) = s.Pop(); size++; foreach (var (na, nb) in new[] { (a + 1, b), (a - 1, b), (a, b + 1), (a, b - 1) }) { if (na < 0 || nb < 0 || na >= nx || nb >= nz || dist0[na, nb] < 0 || lit[na, nb] || seen[na, nb] || Wall(a, b, na, nb)) continue; seen[na, nb] = true; s.Push((na, nb)); } }
    if (size > biggest) biggest = size;
}
sb.Append($"lit {litN} of {cells} cells ({litN * 100f / cells:F0}%); more than 3 cells out from the dais {litFar} of {far}; biggest dark stretch {biggest} cells, {groups} dark stretches\n").Append(map);
var deep = maze.Deep.position; int di = UnityEngine.Mathf.FloorToInt((deep.x + 250f) / 2f), dj = UnityEngine.Mathf.FloorToInt((deep.z + 14f) / 2f);
var distDeep = Walk(di, dj);
sb.Append($"ways, in cells: mouth to dais room {dist0[7, 7]}, mouth to barrel {dist0[0, 7]}, deep dead end ({di},{dj}) to the mouth {distDeep[nx - 1, 7]}, to the dais {distDeep[7, 7]}\n");
int glassN = 0, stone = 0, glassPostN = 0; foreach (UnityEngine.Transform t in maze.transform) { if (t.name == "MazeGlassPost") { glassPostN++; continue; } if (t.name == "MazeGlass") { glassN++; if (t.GetComponent<UnityEngine.BoxCollider>() == null || t.gameObject.layer != 2) sb.Append("GLASS WITHOUT ITS BOX\n"); } else if (t.name == "MazeWall") stone++; }
sb.Append($"glass {glassN}, stone walls {stone} ({glassN * 100f / (glassN + stone):F0}% of all maze walls)\n");
// The emerald.
var gem = gemSpot.transform;
sb.Append($"emerald {gem.GetComponent<YBR.Gameplay.WorldEmerald>().Id}: standing at {gem.position:F2}, parent {gem.parent.name}, can be taken at build {gemSpot.enabled}, glint on {glint.activeSelf}, colliders {gem.GetComponentsInChildren<UnityEngine.Collider>(true).Length}\n");
var stoneMesh = gem.GetComponent<UnityEngine.MeshFilter>();
stoneMesh.sharedMesh = (UnityEngine.Mesh)typeof(YBR.Gameplay.WorldEmerald).GetMethod("StoneMesh", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null);
var go = new UnityEngine.GameObject("ShotCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 500f; cam.enabled = false;
var rt = new UnityEngine.RenderTexture(1536, 1024, 24); var picture = new UnityEngine.Texture2D(1536, 1024, UnityEngine.TextureFormat.RGB24, false);
void Shot(string name, UnityEngine.Vector3 from, UnityEngine.Vector3 lookAt, float fov)
{
    cam.fieldOfView = fov; cam.transform.position = from; cam.transform.LookAt(lookAt); cam.targetTexture = rt; cam.Render(); cam.Render();
    UnityEngine.RenderTexture.active = rt; picture.ReadPixels(new UnityEngine.Rect(0, 0, 1536, 1024), 0, 0); picture.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(folder + name + ".png", picture.EncodeToPNG());
}
// The maze, from above and at the turn to the well.
var mid = new UnityEngine.Vector3(-236f, 0f, 0f);
Shot("maze_above", mid + new UnityEngine.Vector3(0f, 40f, -6f), mid, 50f);
var mouth = maze.Entrance.position;
var way = YBR.Narrative.Ch7Director.k_Well - mouth; way.y = 0f; way.Normalize();
var ran = mouth + way * 5f;
player.position = ran + UnityEngine.Vector3.up * 0.05f; player.rotation = UnityEngine.Quaternion.LookRotation(way);
// The maze view: 9 m back along where the camera looks, about 22 degrees down.
var look = (way * 3f + UnityEngine.Vector3.down * 1.2f).normalized;
Shot("well_after_the_run", ran + UnityEngine.Vector3.up * 1.2f - look * 9f, ran + UnityEngine.Vector3.up * 1.2f, 58f);
Shot("maze_inside", maze.Dais.position + new UnityEngine.Vector3(-1f, 4.4f, -4.6f), maze.Dais.position + new UnityEngine.Vector3(-6f, 0.6f, -12f), 58f);
maze.Pose(0f); witch.gameObject.SetActive(false);
// Standing: in the crown.
var tre = YBR.Narrative.Ch7Director.k_TreeAt;
player.position = tre + new UnityEngine.Vector3(0.5f, 0.05f, -5f); player.rotation = UnityEngine.Quaternion.identity;
Shot("gem_crown_from_below", tre + new UnityEngine.Vector3(0.5f, 1.4f, -8f), gem.position, 62f);
Shot("gem_crown_near", gem.position + new UnityEngine.Vector3(3f, 0.6f, -4f), gem.position, 40f);
// Fallen.
tree.localRotation = UnityEngine.Quaternion.Euler(0f, 0f, 88f);
glint.SetActive(true);
var gemDown = gem.position;
var ps = glint.GetComponent<UnityEngine.ParticleSystem>(); ps.Simulate(2f, true, true);
sb.Append($"fallen at {gemDown:F2}\n");
UnityEngine.Physics.SyncTransforms();
int mask = ~(1 << 2);
UnityEngine.Physics.Raycast(gemDown + UnityEngine.Vector3.up, UnityEngine.Vector3.down, out var ground, 3f, mask, UnityEngine.QueryTriggerInteraction.Ignore);
sb.Append($"under it {ground.collider?.name} at {ground.point.y:F3}\n");
foreach (var off in new[] { new UnityEngine.Vector3(1f, 0f, 0f), new UnityEngine.Vector3(-1f, 0f, 0f), new UnityEngine.Vector3(0f, 0f, 1f), new UnityEngine.Vector3(0f, 0f, -1f) })
{
    var v = new UnityEngine.Vector3(gemDown.x, 0.05f, gemDown.z) + off;
    sb.Append($"can stand at {v.x:F1},{v.z:F1}: {!UnityEngine.Physics.CheckCapsule(v + UnityEngine.Vector3.up * 0.35f, v + UnityEngine.Vector3.up * 1.4f, 0.3f, mask, UnityEngine.QueryTriggerInteraction.Ignore)}\n");
}
player.position = new UnityEngine.Vector3(gemDown.x + 2.2f, 0.05f, gemDown.z - 1.8f); player.rotation = UnityEngine.Quaternion.LookRotation(gemDown - player.position - UnityEngine.Vector3.up * (gemDown.y - 0.05f));
Shot("gem_fallen_approach", player.position + new UnityEngine.Vector3(2.6f, 2.6f, -2.6f), gemDown, 52f);
Shot("gem_fallen_near", gemDown + new UnityEngine.Vector3(0.9f, 0.9f, -1.3f), gemDown, 42f);
Shot("gem_fallen_far", new UnityEngine.Vector3(-214f, 2.2f, 7f), gemDown, 50f);
tree.localRotation = UnityEngine.Quaternion.identity;
UnityEngine.Object.DestroyImmediate(go); rt.Release();
UnityEditor.ShaderUtil.allowAsyncCompilation = true;
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
