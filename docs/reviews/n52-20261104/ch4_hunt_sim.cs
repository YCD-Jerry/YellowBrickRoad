// N-55: the hunt on the tree run by fixed-time steps from HuntOnTree itself, with the real bridge's ends; and where the eyes ended up. Not play mode, nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity");
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch4Director>();
var ser = new UnityEditor.SerializedObject(director);
var south = ((UnityEngine.Transform)ser.FindProperty("m_BridgeSouth").objectReferenceValue).position; var north = ((UnityEngine.Transform)ser.FindProperty("m_BridgeNorth").objectReferenceValue).position;
var sb = new System.Text.StringBuilder(); sb.Append("Bridge foot z " + south.z.ToString("F2") + ", far end z " + north.z.ToString("F2") + ", length " + (north.z - south.z).ToString("F2") + " m\n");
var hunt = typeof(YBR.Narrative.Ch4Director).GetMethod("HuntOnTree", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
if (hunt == null) return "no HuntOnTree";
var at = new[] { new UnityEngine.Vector3(south.x - 2.6f, 0f, south.z - 1.6f), new UnityEngine.Vector3(south.x + 2.6f, 0f, south.z - 1.6f) };
float herZ = south.z + 3.5f, lionZ = south.z - 2f; float dt = 1f / 60f; float t = 0f; float across = -1f; float bank = -1f; float onTree = 1.2f;
float nextPrint = 0f; bool partyAcross = false;
for (; t < 80f; t += dt)
{
    herZ = UnityEngine.Mathf.Min(north.z + 1f, herZ + 3.2f * dt);          // she runs over at her walk-to-run pace
    if (t > 1.2f) lionZ = UnityEngine.Mathf.Min(north.z + 1.8f, lionZ + 6.5f * dt);
    if (!partyAcross && herZ >= north.z - 1.5f && lionZ >= north.z && at[0].z > south.z + 3f && at[1].z > south.z + 3f) { partyAcross = true; across = t; onTree = UnityEngine.Mathf.Clamp((north.z - 3f - at[0].z) / 18f, 0.75f, 1.5f); sb.Append("All across at " + t.ToString("F1") + " s; first beast at z+" + (at[0].z - south.z).ToString("F1") + ", second z+" + (at[1].z - south.z).ToString("F1") + "; on-tree speed " + onTree.ToString("F2") + " m/s\n"); }
    for (int i = 0; i < 2; i++)
    {
        var r = hunt.Invoke(null, new object[] { i, at[i], at[0].z, south.x, south.z, north.z, herZ, lionZ, partyAcross, false, partyAcross ? onTree : 1.5f });
        var goal = (UnityEngine.Vector3)r.GetType().GetField("Item1").GetValue(r); float speed = (float)r.GetType().GetField("Item2").GetValue(r);
        var o = goal - at[i]; o.y = 0f; if (o.magnitude > 0.1f) at[i] += o.normalized * UnityEngine.Mathf.Min(speed * dt, o.magnitude);
    }
    if (t >= nextPrint) { sb.Append(" t " + t.ToString("F0") + "  first z+" + (at[0].z - south.z).ToString("F1") + " second z+" + (at[1].z - south.z).ToString("F1") + " gap " + (at[0].z - at[1].z).ToString("F1") + " her z+" + (herZ - south.z).ToString("F1") + "\n"); nextPrint += 4f; }
    if (partyAcross && at[0].z >= north.z - 3f) { bank = t; break; }
}
sb.Append(bank < 0f ? "NEVER reached the bank in 80 s\n" : "First beast at the bank at " + bank.ToString("F1") + " s, " + (bank - across).ToString("F1") + " s after all were across; second at z+" + (at[1].z - south.z).ToString("F1") + "\n");
// The eyes.
var eyes = (UnityEngine.Transform)ser.FindProperty("m_EyesInTheDark").objectReferenceValue; const int solid = ~0;
for (int i = 0; i < eyes.childCount; i++) { var e = eyes.GetChild(i); sb.Append(" eye " + i + " at " + e.position.ToString("F2") + " size " + e.localScale.x.ToString("F2") + "; solid within 0.9 m: " + UnityEngine.Physics.CheckSphere(e.position, 0.9f, solid) + "\n"); }
System.IO.File.WriteAllText("D:/GameDev/_eval/ch4_hunt_sim.txt", sb.ToString());
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return "written";
