// Dorothy walking with the stick in her hand (Walk at 0, 1/4, 1/2, 3/4 of the cycle, posed by a PlayableGraph in
// the prologue scene, a copy of the stick on her StickGrip as HoldStick puts it). How close the stick and her
// right hand come to her apron and skirt (nearest skin vertex of the body mesh that isn't the arm), plus shots.
// The scene is reloaded from disk afterwards.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var sb = new System.Text.StringBuilder();
var player = UnityEngine.GameObject.Find("Dorothy").transform;
var anim = player.Find("Body").GetComponent<UnityEngine.Animator>();
var grip = System.Array.Find(player.GetComponentsInChildren<UnityEngine.Transform>(), t => t.name == "StickHold");
var stick = UnityEngine.GameObject.Find("Environment/Kansas/Stick");
var held = UnityEngine.Object.Instantiate(stick);
foreach (var c in held.GetComponentsInChildren<UnityEngine.Collider>()) UnityEngine.Object.DestroyImmediate(c);
foreach (var c in held.GetComponentsInChildren<UnityEngine.Rigidbody>()) UnityEngine.Object.DestroyImmediate(c);
held.transform.SetParent(grip, false);
held.transform.localPosition = UnityEngine.Vector3.zero;
held.transform.localRotation = UnityEngine.Quaternion.Euler(0f, 90f, 0f);
UnityEngine.AnimationClip walk = null;
foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Characters/Dorothy/Animations/A_Dorothy_Walk.fbx")) if (a is UnityEngine.AnimationClip c && c.name == "Walk") walk = c;
var graph = UnityEngine.Playables.PlayableGraph.Create("hold");
var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "out", anim);
var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, walk);
UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, play);
var skin = anim.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>();
var main = UnityEngine.Camera.main;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>();
if (main) cam.CopyFrom(main);
cam.backgroundColor = UnityEngine.RenderSettings.fogColor; cam.fieldOfView = 32f; cam.nearClipPlane = 0.05f;
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true;
var rt = new UnityEngine.RenderTexture(640, 720, 24); var tex = new UnityEngine.Texture2D(640, 720, UnityEngine.TextureFormat.RGB24, false);
var sheet = new UnityEngine.Texture2D(640 * 4, 720 * 2, UnityEngine.TextureFormat.RGB24, false);
var hips = anim.GetBoneTransform(UnityEngine.HumanBodyBones.Hips);
var shoulder = anim.GetBoneTransform(UnityEngine.HumanBodyBones.RightUpperArm);
var stickRenderer = held.GetComponentInChildren<UnityEngine.Renderer>();
for (int k = 0; k < 4; k++)
{
    float t = walk.length * k / 4f;
    UnityEngine.Playables.PlayableExtensions.SetTime(play, (double)t); graph.Evaluate(0f);
    foreach (var aimed in player.GetComponentsInChildren<YBR.Gameplay.AimedHold>()) aimed.SendMessage("LateUpdate");
    // Body points below the shoulders and away from the right arm: the apron and skirt.
    var mesh = new UnityEngine.Mesh(); skin.BakeMesh(mesh);
    var verts = mesh.vertices; var m = skin.transform.localToWorldMatrix;
    var hand = anim.GetBoneTransform(UnityEngine.HumanBodyBones.RightHand).position;
    var b = stickRenderer.bounds;
    float handGap = 9, stickInside = 0; int stickHits = 0;
    var bodyPts = new System.Collections.Generic.List<UnityEngine.Vector3>();
    foreach (var v in verts)
    {
        var w = skin.transform.TransformPoint(v);
        if (w.y > shoulder.position.y - 0.05f || w.y < 0.15f) continue;
        // skip the right arm itself: points within 0.09 m of the line shoulder-hand
        var a0 = shoulder.position; var ab = hand - a0; float s = UnityEngine.Mathf.Clamp01(UnityEngine.Vector3.Dot(w - a0, ab) / ab.sqrMagnitude);
        if (UnityEngine.Vector3.Distance(w, a0 + ab * s) < 0.09f) continue;
        bodyPts.Add(w);
        handGap = UnityEngine.Mathf.Min(handGap, UnityEngine.Vector3.Distance(w, hand));
        if (b.Contains(w)) stickHits++;
    }
    sb.AppendLine($"Walk t={t:0.00}: right hand to apron/skirt {handGap * 100:0} cm; apron/skirt points inside the stick's box: {stickHits}");
    UnityEngine.Object.DestroyImmediate(mesh);
    void Shot(UnityEngine.Vector3 offset, int row)
    {
        var at = player.position + UnityEngine.Vector3.up * 0.8f;
        cam.transform.position = at + player.TransformDirection(offset); cam.transform.LookAt(at);
        cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 640, 720), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
        sheet.SetPixels(640 * k, 720 * (1 - row), 640, 720, tex.GetPixels());
    }
    Shot(new UnityEngine.Vector3(0.4f, 0.1f, 2.4f), 0);
    Shot(new UnityEngine.Vector3(2.4f, 0.1f, 0.3f), 1);
}
sheet.Apply();
System.IO.Directory.CreateDirectory("Temp/claude_shots");
System.IO.File.WriteAllBytes("Temp/claude_shots/ch0_holdstick_sheet.png", sheet.EncodeToPNG());
graph.Destroy();
UnityEngine.Object.DestroyImmediate(held); UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(sheet);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
if (!string.IsNullOrEmpty(active) && active != "Assets/_Project/Scenes/Ch0_Prologue.unity")
    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(active, UnityEditor.SceneManagement.OpenSceneMode.Single);
return sb.ToString();
