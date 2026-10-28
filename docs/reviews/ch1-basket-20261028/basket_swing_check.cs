// Dorothy (Oz clothes) carrying the basket with CarriedBasket through Walk and Run (Dorothy.controller's clips),
// stepped at 60 frames a second for two cycles; the second cycle sampled at 8 phases: the handle's gap to the
// hand, the basket's tilt, and the basket's clearance from the skirt (arms excluded). Edit mode, preview scene.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var sb = new System.Text.StringBuilder();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
const int W = 300;
var sheet = new UnityEngine.Texture2D(W * 16, W * 2, UnityEngine.TextureFormat.RGB24, false);
try
{
    var lightGo = new UnityEngine.GameObject("Key"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lightGo, scene);
    var light = lightGo.AddComponent<UnityEngine.Light>(); light.type = UnityEngine.LightType.Directional; light.intensity = 1.6f; light.transform.rotation = UnityEngine.Quaternion.Euler(35, -30, 0);
    var camGo = new UnityEngine.GameObject("Cam"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
    var cam = camGo.AddComponent<UnityEngine.Camera>(); cam.scene = scene; cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(.22f, .25f, .27f); cam.fieldOfView = 30;
    var rt = new UnityEngine.RenderTexture(W, W, 24); cam.targetTexture = rt;
    var tex = new UnityEngine.Texture2D(W, W, UnityEngine.TextureFormat.RGB24, false);

    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Characters/Dorothy/SK_DorothyOz.fbx");
    var root = new UnityEngine.GameObject("Dorothy"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
    var go = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(prefab, root.transform);
    var anim = go.GetComponentInChildren<UnityEngine.Animator>();
    anim.applyRootMotion = false; anim.cullingMode = UnityEngine.AnimatorCullingMode.AlwaysAnimate;
    var smr = go.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>();
    var hand = anim.GetBoneTransform(UnityEngine.HumanBodyBones.RightHand);
    var basket = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Props/SM_Basket.fbx"));
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(basket, scene);
    basket.transform.localScale = UnityEngine.Vector3.one * 0.8f;
    var carried = basket.AddComponent<YBR.Gameplay.CarriedBasket>();
    foreach (var kv in new[] { ("m_ArmOut", ARMOUT), ("m_MaxTilt", MAXTILT) })
        typeof(YBR.Gameplay.CarriedBasket).GetField(kv.Item1, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(carried, kv.Item2);
    var late = typeof(YBR.Gameplay.CarriedBasket).GetMethod("LateUpdate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    // the clips Dorothy.controller plays for walking and running
    var ctrl = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.RuntimeAnimatorController>("Assets/_Project/Art/Characters/Dorothy/Dorothy.controller");
    UnityEngine.AnimationClip Clip(string name) { foreach (var c in ctrl.animationClips) if (c.name == name) return c; return null; }
    int col = 0; bool held = false;
    foreach (var kind in new[] { "Walk", "Run" })
    {
        var clip = Clip(kind);
        if (clip == null) { sb.Append("no clip " + kind + "\n"); continue; }
        var graph = UnityEngine.Playables.PlayableGraph.Create("carry");
        var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "o", anim);
        var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
        play.SetApplyFootIK(false);
        UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, play);
        int frames = UnityEngine.Mathf.CeilToInt(clip.length * 60f);
        float worstGap = 0, worstTilt = 0, worstInside = 0; int nextSample = 0;
        for (int f = 0; f < frames * 2; f++)
        {
            float t = f / 60f;
            UnityEngine.Playables.PlayableExtensions.SetTime(play, (double)(t % clip.length)); graph.Evaluate(0f);
            root.transform.SetPositionAndRotation(UnityEngine.Vector3.zero, UnityEngine.Quaternion.identity);
            if (!held) { carried.Hold(hand, root.transform); held = true; } else late.Invoke(carried, null);
            if (f < frames) continue;
            float phase = (float)(f - frames) / frames;
            if (phase * 8f < nextSample) continue;
            nextSample++;
            var m = new UnityEngine.Mesh(); smr.BakeMesh(m, true);
            var ua = anim.GetBoneTransform(UnityEngine.HumanBodyBones.RightUpperArm).position; var la = anim.GetBoneTransform(UnityEngine.HumanBodyBones.RightLowerArm).position; var ha = hand.position;
            float ToArm(UnityEngine.Vector3 p) { float best = 9f; foreach (var (a0, a1) in new[] { (ua, la), (la, ha), (ha, ha + (ha - la).normalized * 0.16f) }) { var ab = a1 - a0; float tt = UnityEngine.Mathf.Clamp01(UnityEngine.Vector3.Dot(p - a0, ab) / ab.sqrMagnitude); best = UnityEngine.Mathf.Min(best, (a0 + ab * tt - p).magnitude); } return best; }
            // skirt's outer edge towards +x (her right) per 5 cm band
            var edge = new float[20];
            float bz = basket.transform.position.z;
            foreach (var v in m.vertices) { var w = smr.transform.TransformPoint(v); if (w.x <= 0f || ToArm(w) < 0.08f || UnityEngine.Mathf.Abs(w.z - bz) > 0.15f) continue; int b = (int)(w.y / 0.05f); if (b >= 0 && b < 20) edge[b] = UnityEngine.Mathf.Max(edge[b], w.x); }
            float inside = 0f;
            foreach (var mf in basket.GetComponentsInChildren<UnityEngine.MeshFilter>())
                foreach (var v in mf.sharedMesh.vertices)
                {
                    var w = mf.transform.TransformPoint(v); int b = (int)(w.y / 0.05f);
                    if (b >= 0 && b < 20 && UnityEngine.Mathf.Abs(w.z - bz) < 0.15f) inside = UnityEngine.Mathf.Max(inside, edge[b] - w.x);
                }
            float gap = (hand.position - (basket.transform.position + basket.transform.up * 0.264f)).magnitude;
            float tilt = UnityEngine.Vector3.Angle(basket.transform.up, UnityEngine.Vector3.up);
            worstGap = UnityEngine.Mathf.Max(worstGap, gap); worstTilt = UnityEngine.Mathf.Max(worstTilt, tilt); worstInside = UnityEngine.Mathf.Max(worstInside, inside);
            sb.Append(kind + " " + phase.ToString("0.00") + " handOut=" + hand.position.x.ToString("0.00") + " handFwd=" + hand.position.z.ToString("0.00") + " gap=" + gap.ToString("0.000") + " tilt=" + tilt.ToString("0") + " basket=" + basket.transform.position.ToString("0.00") + " intoSkirt=" + inside.ToString("0.000") + "\n");
            for (int view = 0; view < 2; view++)
            {
                var target = new UnityEngine.Vector3(0.15f, 0.7f, 0f);
                cam.transform.position = target + (view == 0 ? new UnityEngine.Vector3(0, 0.2f, 3.2f) : new UnityEngine.Vector3(3.2f, 0.2f, 0));
                cam.transform.LookAt(target);
                cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, W), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
                if (col < 16) sheet.SetPixels(col * W, (1 - view) * W, W, W, tex.GetPixels());
            }
            col++;
            UnityEngine.Object.DestroyImmediate(m);
        }
        sb.Append(kind + " WORST gap=" + worstGap.ToString("0.000") + " tilt=" + worstTilt.ToString("0") + " intoSkirt=" + worstInside.ToString("0.000") + " (clip " + clip.name + " from " + System.IO.Path.GetFileName(UnityEditor.AssetDatabase.GetAssetPath(clip)) + ")\n");
        graph.Destroy();
    }
    System.IO.Directory.CreateDirectory("D:/GameDev/YellowBrickRoad/docs/reviews/ch1-basket-20261028");
    System.IO.File.WriteAllBytes("D:/GameDev/YellowBrickRoad/docs/reviews/ch1-basket-20261028/swing_sheet.png", UnityEngine.ImageConversion.EncodeToPNG(sheet));
    System.IO.File.WriteAllText("D:/GameDev/YellowBrickRoad/docs/reviews/ch1-basket-20261028/swing.txt", sb.ToString());
}
finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
return sb.ToString();
