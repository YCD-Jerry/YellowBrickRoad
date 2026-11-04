// N-52: riders on the Lion, in the real ride pose at the real seat: the gap between each rider's skin (seat and legs) and the Lion's skin, from baked meshes. Not play mode, nothing saved. Sheet: front and side of each rider.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity");
var dir = "D:/GameDev/YellowBrickRoad/docs/reviews/n52-20261104"; System.IO.Directory.CreateDirectory(dir);
var tag = System.IO.File.Exists("D:/GameDev/_eval/ch4_ride_tag.txt") ? System.IO.File.ReadAllText("D:/GameDev/_eval/ch4_ride_tag.txt").Trim() : "before";
var sb = new System.Text.StringBuilder();
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch4Director>(); var ser = new UnityEditor.SerializedObject(director);
var lion = (UnityEngine.Transform)ser.FindProperty("m_Lion").objectReferenceValue; var saddle = (UnityEngine.Transform)ser.FindProperty("m_LionSaddle").objectReferenceValue;
UnityEngine.AnimationClip clip = (UnityEngine.AnimationClip)ser.FindProperty("m_RideClip").objectReferenceValue;
var tin = (UnityEngine.Transform)ser.FindProperty("m_TinMan").objectReferenceValue; var sc = (UnityEngine.Transform)ser.FindProperty("m_Scarecrow").objectReferenceValue; var dor = ((UnityEngine.Component)ser.FindProperty("m_Player").objectReferenceValue).transform;
var at = new UnityEngine.Vector3(0f, 60f, 0f); lion.gameObject.SetActive(true); lion.SetPositionAndRotation(at, UnityEngine.Quaternion.identity);
foreach (var s in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) s.forceMatrixRecalculationPerRender = true;
var la = lion.GetComponentInChildren<UnityEngine.Animator>(); la.Rebind(); la.Play(UnityEngine.Animator.StringToHash("Idle"), 0, 0f); la.Update(0.0001f);
// The Lion's skin as a collider on a layer of its own.
var lionGo = new UnityEngine.GameObject("LionSkin") { hideFlags = UnityEngine.HideFlags.HideAndDontSave }; lionGo.layer = 30;
var combine = new System.Collections.Generic.List<UnityEngine.CombineInstance>(); var bakedAll = new System.Collections.Generic.List<UnityEngine.Mesh>();
foreach (var s in lion.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>()) { var m = new UnityEngine.Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; s.BakeMesh(m, true); bakedAll.Add(m); combine.Add(new UnityEngine.CombineInstance { mesh = m, transform = s.transform.localToWorldMatrix }); }
var whole = new UnityEngine.Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; whole.CombineMeshes(combine.ToArray(), true, true); var lc = lionGo.AddComponent<UnityEngine.MeshCollider>(); lc.sharedMesh = whole; UnityEngine.Physics.SyncTransforms();
const int lionMask = 1 << 30;
var poses = new (string tag, System.Collections.Generic.Dictionary<string, float> tune)[] { ("H62", null), ("H70", null), ("H76", null) };
foreach (var (poseTag, tune) in poses) {
clip = YBR.EditorTools.Ch4RideClip.Build(); sb.Append("POSE " + poseTag + "\n");
foreach (var (rider, name, along) in new[] { (dor, "Dorothy", 0f), (sc, "Scarecrow", -0.15f), (tin, "TinWoodman", -0.15f) })
{
    var animator = rider.GetComponentInChildren<UnityEngine.Animator>(); float scale = animator.isHuman ? animator.humanScale : 1f;
    var seat = new UnityEngine.Vector3(0f, -0.67f * scale, along - 0.14f * scale);
    var parent = rider.parent; var pos = rider.position; var rot = rider.rotation;
    rider.SetParent(saddle, false); rider.SetLocalPositionAndRotation(seat, UnityEngine.Quaternion.identity);
    animator.Rebind(); clip.SampleAnimation(animator.gameObject, 0f);
    rider.localPosition = new UnityEngine.Vector3(0f, rider == dor ? -float.Parse(poseTag.Substring(1)) / 100f : -0.70f - 0.17f * scale, seat.z); UnityEngine.Physics.SyncTransforms();
    { var hb = animator.GetBoneTransform(UnityEngine.HumanBodyBones.Hips); UnityEngine.Physics.queriesHitBackfaces = false; if (UnityEngine.Physics.Raycast(new UnityEngine.Vector3(at.x, at.y + 6f, hb.position.z), UnityEngine.Vector3.down, out var backHit, 9f, lionMask)) sb.Append(" " + name + " seat local y " + rider.localPosition.y.ToString("F3") + ", hips " + ((hb.position.y - backHit.point.y) * 100f).ToString("F1") + " cm above his back" + "\n"); }
    // Which vertices: seat and legs. For each, straight down onto the Lion (the seat), and in toward his middle (the inner legs).
    var seatGaps = new System.Collections.Generic.List<float>(); var sideGaps = new System.Collections.Generic.List<float>(); int inside = 0, total = 0; float lowest = 9f;
    var hips = animator.GetBoneTransform(UnityEngine.HumanBodyBones.Hips);
    foreach (var s in rider.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>())
    {
        var mesh = s.sharedMesh; var bw = mesh.boneWeights; var bones = s.bones; var keep = new bool[bones.Length];
        for (int b = 0; b < bones.Length; b++) foreach (var h in new[] { UnityEngine.HumanBodyBones.Hips, UnityEngine.HumanBodyBones.LeftUpperLeg, UnityEngine.HumanBodyBones.RightUpperLeg, UnityEngine.HumanBodyBones.LeftLowerLeg, UnityEngine.HumanBodyBones.RightLowerLeg }) if (bones[b] != null && bones[b] == animator.GetBoneTransform(h)) keep[b] = true;
        var baked = new UnityEngine.Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; s.BakeMesh(baked, true); var v = baked.vertices; var l2w = s.transform.localToWorldMatrix;
        for (int i = 0; i < v.Length; i += 2)
        {
            if (i >= bw.Length || !keep[bw[i].boneIndex0]) continue;
            var w = l2w.MultiplyPoint3x4(v[i]); total++;
            if (w.y < lowest) lowest = w.y;
            var inward = new UnityEngine.Vector3(at.x - w.x, 0f, 0f).normalized; if (inward.sqrMagnitude < 0.1f) continue;
            UnityEngine.Physics.queriesHitBackfaces = true;
            bool hitOut = UnityEngine.Physics.Raycast(w, -inward, out var outHit, 1.5f, lionMask);
            bool isInside = hitOut && UnityEngine.Vector3.Dot(outHit.normal, -inward) > 0f;
            UnityEngine.Physics.queriesHitBackfaces = false;
            if (isInside) { inside++; seatGaps.Add(-outHit.distance); }
            else if (UnityEngine.Physics.Raycast(w, inward, out var flank, 1.2f, lionMask)) { sideGaps.Add(flank.distance); seatGaps.Add(flank.distance); }
        }
        UnityEngine.Object.DestroyImmediate(baked);
    }
    seatGaps.Sort(); sideGaps.Sort();
    float Pct(System.Collections.Generic.List<float> l, float p) => l.Count == 0 ? -99f : l[UnityEngine.Mathf.Clamp((int)(l.Count * p), 0, l.Count - 1)] * 100f;
    int aboveCount = 0; foreach (var g in seatGaps) if (g >= -0.002f) aboveCount++;
    float nearest = 99f; foreach (var g in seatGaps) if (g >= -0.002f && g < nearest) nearest = g;
    sb.Append(name + " human scale " + scale.ToString("F2") + ", seat local y " + seat.y.ToString("F2") + " z " + seat.z.ToString("F2") + ", hips height over Lion's ground " + (hips.position.y - at.y).ToString("F2") + " m\n");
    sb.Append("  seat and legs: " + total + " vertices sampled; over him " + seatGaps.Count + "; inside his skin " + inside + " (" + (seatGaps.Count > 0 ? 100f * inside / seatGaps.Count : 0f).ToString("F0") + "%), deepest " + Pct(seatGaps, 0f).ToString("F1") + " cm; nearest above his skin " + (nearest * 100f).ToString("F1") + " cm; 10th " + Pct(seatGaps, 0.1f).ToString("F1") + ", median " + Pct(seatGaps, 0.5f).ToString("F1") + " cm\n");
    sb.Append("  across to his flank (from legs outside him): nearest " + Pct(sideGaps, 0f).ToString("F1") + ", 10th " + Pct(sideGaps, 0.1f).ToString("F1") + ", median " + Pct(sideGaps, 0.5f).ToString("F1") + " cm, " + sideGaps.Count + " vertices\n");
    // Shots.
    var go = new UnityEngine.GameObject("TmpCam") { hideFlags = UnityEngine.HideFlags.HideAndDontSave }; var cam = go.AddComponent<UnityEngine.Camera>(); cam.fieldOfView = 25f; cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.62f, 0.68f, 0.74f); cam.nearClipPlane = 0.1f; cam.farClipPlane = 40f;
    var rt = new UnityEngine.RenderTexture(600, 600, 24); var tex = new UnityEngine.Texture2D(600, 600, UnityEngine.TextureFormat.RGB24, false); var sheet = new UnityEngine.Texture2D(1800, 600, UnityEngine.TextureFormat.RGB24, false);
    foreach (var (k, off) in new[] { (0, new UnityEngine.Vector3(0f, 1.3f, 3.9f)), (1, new UnityEngine.Vector3(3.9f, 1.3f, 0f)), (2, new UnityEngine.Vector3(1.8f, 0.7f, -2.2f)) })
    { cam.transform.position = saddle.position + off; cam.transform.LookAt(saddle.position + UnityEngine.Vector3.up * 0.05f); cam.targetTexture = rt; cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 600, 600), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null; sheet.SetPixels(600 * k, 0, 600, 600, tex.GetPixels()); }
    sheet.Apply(); System.IO.File.WriteAllBytes(dir + "/" + tag + "_" + poseTag + "_" + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(sheet));
    UnityEngine.Object.DestroyImmediate(sheet); UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
    rider.SetParent(parent, true); rider.SetPositionAndRotation(pos, rot);
}
}
UnityEngine.Physics.queriesHitBackfaces = false;
YBR.EditorTools.Ch4RideClip.Build();
UnityEngine.Object.DestroyImmediate(lionGo); UnityEngine.Object.DestroyImmediate(whole); foreach (var m in bakedAll) UnityEngine.Object.DestroyImmediate(m);
System.IO.File.WriteAllText(dir + "/" + tag + "_measure.txt", sb.ToString());
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch4_CowardlyLion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return "written";
