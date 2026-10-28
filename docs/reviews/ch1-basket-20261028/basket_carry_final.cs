// Dorothy (Oz clothes) carrying the basket with CarriedBasket through Walk and Run at 8 fixed phases each:
// does any part of the basket come inside her skirt? Edit mode, preview scene; also renders a front/side strip.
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

    var basketPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Props/SM_Basket.fbx");
    var basket = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(basketPrefab);
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(basket, scene);
    basket.transform.localScale = UnityEngine.Vector3.one * 0.8f;
    var carried = basket.AddComponent<YBR.Gameplay.CarriedBasket>();
    foreach (var kv in new[] { ("m_ArmOut", 30f), ("m_ElbowBend", 20f), ("m_MaxTilt", 30f), ("m_HalfWidth", 0.14f) })
        typeof(YBR.Gameplay.CarriedBasket).GetField(kv.Item1, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(carried, kv.Item2);
    var late = typeof(YBR.Gameplay.CarriedBasket).GetMethod("LateUpdate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    int col = 0;
    foreach (var kind in new[] { "Walk", "Run" })
    {
        UnityEngine.AnimationClip clip = null;
        foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Characters/Dorothy/Animations/A_Dorothy_" + kind + ".fbx"))
            if (a is UnityEngine.AnimationClip c && !c.name.StartsWith("__preview")) clip = c;
        int worstCount = 0; float worstDepth = 0f, maxTilt = 0f, minHandOut = 9f;
        for (int i = 0; i < 8; i++)
        {
            var graph = UnityEngine.Playables.PlayableGraph.Create("carry");
            var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "o", anim);
            var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
            play.SetApplyFootIK(false);
            UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, play);
            UnityEngine.Playables.PlayableExtensions.SetTime(play, (double)(clip.length * i / 8f)); graph.Evaluate(0f);
            root.transform.SetPositionAndRotation(UnityEngine.Vector3.zero, UnityEngine.Quaternion.identity);
            go.transform.localPosition = UnityEngine.Vector3.zero; go.transform.localRotation = UnityEngine.Quaternion.identity;
            if (i == 0 && kind == "Walk") carried.Hold(hand, root.transform); else late.Invoke(carried, null);
            minHandOut = UnityEngine.Mathf.Min(minHandOut, hand.position.x);
            maxTilt = UnityEngine.Mathf.Max(maxTilt, UnityEngine.Vector3.Angle(basket.transform.up, UnityEngine.Vector3.up));

            var m = new UnityEngine.Mesh(); smr.BakeMesh(m, true);
            var skirt = new System.Collections.Generic.List<UnityEngine.Vector3>();
            // The skirt only: not the arms and hands that hang beside it.
            var armBones = new[] { UnityEngine.HumanBodyBones.RightUpperArm, UnityEngine.HumanBodyBones.RightLowerArm, UnityEngine.HumanBodyBones.RightHand, UnityEngine.HumanBodyBones.LeftUpperArm, UnityEngine.HumanBodyBones.LeftLowerArm, UnityEngine.HumanBodyBones.LeftHand };
            var segs = new System.Collections.Generic.List<(UnityEngine.Vector3, UnityEngine.Vector3)>();
            for (int k = 0; k < 6; k += 3) { var u = anim.GetBoneTransform(armBones[k]).position; var l = anim.GetBoneTransform(armBones[k + 1]).position; var h = anim.GetBoneTransform(armBones[k + 2]).position; segs.Add((u, l)); segs.Add((l, h)); segs.Add((h, h + (h - l).normalized * 0.16f)); }
            float ToArm(UnityEngine.Vector3 p) { float best = 9f; foreach (var (a0, a1) in segs) { var ab = a1 - a0; float t = UnityEngine.Mathf.Clamp01(UnityEngine.Vector3.Dot(p - a0, ab) / UnityEngine.Mathf.Max(1e-6f, ab.sqrMagnitude)); best = UnityEngine.Mathf.Min(best, (a0 + ab * t - p).magnitude); } return best; }
            var profile = new float[8];
            foreach (var v in m.vertices) { var w = smr.transform.TransformPoint(v); if (w.y > 0.2f && w.y < 0.9f && ToArm(w) > 0.08f) { skirt.Add(w); if (w.x > 0f) { int band = UnityEngine.Mathf.Clamp((int)((w.y - 0.2f) / 0.0875f), 0, 7); profile[band] = UnityEngine.Mathf.Max(profile[band], w.x); } } }
            var prof = new System.Text.StringBuilder(); for (int k = 0; k < 8; k++) prof.Append((0.2f + k * 0.0875f).ToString("0.00") + ":" + profile[k].ToString("0.00") + " ");
            int inside = 0; float depth = 0f;
            foreach (var mf in basket.GetComponentsInChildren<UnityEngine.MeshFilter>())
                foreach (var v in mf.sharedMesh.vertices)
                {
                    var w = mf.transform.TransformPoint(v);
                    float r = new UnityEngine.Vector2(w.x, w.z).magnitude, ang = UnityEngine.Mathf.Atan2(w.z, w.x);
                    float skirtR = 0f;
                    foreach (var s in skirt)
                        if (UnityEngine.Mathf.Abs(s.y - w.y) < 0.03f && UnityEngine.Mathf.Abs(UnityEngine.Mathf.DeltaAngle(UnityEngine.Mathf.Atan2(s.z, s.x) * UnityEngine.Mathf.Rad2Deg, ang * UnityEngine.Mathf.Rad2Deg)) < 8f)
                            skirtR = UnityEngine.Mathf.Max(skirtR, new UnityEngine.Vector2(s.x, s.z).magnitude);
                    if (skirtR > 0f && r < skirtR) { inside++; depth = UnityEngine.Mathf.Max(depth, skirtR - r); }
                }
            worstCount = UnityEngine.Mathf.Max(worstCount, inside); worstDepth = UnityEngine.Mathf.Max(worstDepth, depth);
            sb.Append(kind + " " + (i / 8f).ToString("0.000") + " handOut=" + hand.position.x.ToString("0.000") + " tilt=" + UnityEngine.Vector3.Angle(basket.transform.up, UnityEngine.Vector3.up).ToString("0") + " gripGap=" + (hand.position - (basket.transform.position + basket.transform.up * 0.264f)).magnitude.ToString("0.000") + " basketBottomY=" + basket.transform.position.y.ToString("0.00") + " basketOut=" + basket.transform.position.x.ToString("0.00") + " fwd=" + basket.transform.position.z.ToString("0.00") + " basketVertsInSkirt=" + inside + " depth=" + depth.ToString("0.000") + "\n");
            // two views: front (from +z) and her right side (from +x)
            for (int view = 0; view < 2; view++)
            {
                var target = new UnityEngine.Vector3(0.15f, 0.7f, 0f);
                cam.transform.position = target + (view == 0 ? new UnityEngine.Vector3(0, 0.2f, 3.2f) : new UnityEngine.Vector3(3.2f, 0.2f, 0));
                cam.transform.LookAt(target);
                cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, W), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
                sheet.SetPixels(col * W, (1 - view) * W, W, W, tex.GetPixels());
            }
            col++;
            graph.Destroy();
            UnityEngine.Object.DestroyImmediate(m);
        }
        sb.Append(kind + " WORST basket verts in skirt=" + worstCount + " depth=" + worstDepth.ToString("0.000") + " maxTilt=" + maxTilt.ToString("0") + " minHandOut=" + minHandOut.ToString("0.000") + "\n");
    }
    System.IO.Directory.CreateDirectory("D:/GameDev/YellowBrickRoad/docs/reviews/ch1-basket-20261028");
    System.IO.File.WriteAllBytes("D:/GameDev/YellowBrickRoad/docs/reviews/ch1-basket-20261028/carry_sheet.png", UnityEngine.ImageConversion.EncodeToPNG(sheet));
    System.IO.File.WriteAllText("D:/GameDev/YellowBrickRoad/docs/reviews/ch1-basket-20261028/carry.txt", sb.ToString());
}
finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
return sb.ToString();
