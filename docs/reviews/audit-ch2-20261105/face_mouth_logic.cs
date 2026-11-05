// N-92: who works the mouth, without Play. Puts a line's state on the Hud by reflection, runs FaceExpression.Update, reads the mouth half back: his line, Dorothy's, a skipped one, none.
// Closed means the held face's own mouth at full height. Nothing saved: the scene is reloaded at the end.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
const string ScenePath = "Assets/_Project/Scenes/Ch2_Scarecrow.unity";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
var said = new System.Text.StringBuilder();
var face = UnityEngine.Object.FindFirstObjectByType<YBR.Gameplay.FaceExpression>(UnityEngine.FindObjectsInactive.Include);
var hud = UnityEngine.Object.FindFirstObjectByType<YBR.UI.Hud>(UnityEngine.FindObjectsInactive.Include);
if (face == null || hud == null) return "no face or no hud";
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var F = typeof(YBR.Gameplay.FaceExpression); var H = typeof(YBR.UI.Hud);
F.GetField("m_Block", flags).SetValue(face, new UnityEngine.MaterialPropertyBlock());
F.GetMethod("SplitDecal", flags).Invoke(face, null);
face.Set(YBR.Gameplay.FaceExpression.Face.Sad);
var mouth = (UnityEngine.Renderer)F.GetField("m_Mouth", flags).GetValue(face);
var update = F.GetMethod("Update", flags);
var block = new UnityEngine.MaterialPropertyBlock();
System.Func<string> Read = () =>
{
    mouth.GetPropertyBlock(block);
    var st = block.GetVector("_BaseMap_ST");
    // Column and row of the cell shown, from the offset.
    int col = UnityEngine.Mathf.RoundToInt(st.z * 4f);
    return "cell col " + col + " offset y " + st.w.ToString("F3") + " height " + mouth.transform.localScale.y.ToString("F4");
};
said.AppendLine("closed, Sad: " + Read());
string closed = Read();
System.Action<string, bool, bool> Line = (key, talking, skipped) =>
{
    H.GetField("s_LastToTalk", flags).SetValue(null, hud);
    H.GetField("m_Talking", flags).SetValue(hud, talking);
    H.GetField("m_SpeakerKey", flags).SetValue(hud, key);
    H.GetField("m_TalkSkipped", flags).SetValue(hud, skipped);
};
System.Func<int> Steps = () =>
{
    int notClosed = 0;
    for (int i = 0; i < 30; i++)
    {
        F.GetField("m_NextTalkStep", flags).SetValue(face, 0f);
        update.Invoke(face, null);
        if (Read() != closed) notClosed++;
    }
    return notClosed;
};
Line("ch2_spk_scarecrow", true, false);
said.AppendLine("his line: SpeakerKey " + YBR.UI.Hud.SpeakerKey + "; open on " + Steps() + " of 30 steps; last " + Read());
Line("spk_dorothy", true, false);
int d = Steps();
said.AppendLine("Dorothy's line: SpeakerKey " + YBR.UI.Hud.SpeakerKey + "; open on " + d + " of 30; now closed " + (Read() == closed));
Line("ch5_spk_scarecrow", true, false);
said.AppendLine("his line in Chapter 5: open on " + Steps() + " of 30");
Line("ch5_spk_scarecrow", true, true);
update.Invoke(face, null);
said.AppendLine("the same line skipped: SpeakerKey " + (YBR.UI.Hud.SpeakerKey ?? "null") + "; closed after one frame " + (Read() == closed));
Line("ch2_spk_scarecrow", true, false);
Steps();
Line("ch2_spk_scarecrow", false, false);
update.Invoke(face, null);
said.AppendLine("the line ended: SpeakerKey " + (YBR.UI.Hud.SpeakerKey ?? "null") + "; closed after one frame " + (Read() == closed));
Line(null, true, false);
said.AppendLine("narration: SpeakerKey " + (YBR.UI.Hud.SpeakerKey ?? "null") + "; open on " + Steps() + " of 30");
H.GetField("s_LastToTalk", flags).SetValue(null, null);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
return said.ToString();
