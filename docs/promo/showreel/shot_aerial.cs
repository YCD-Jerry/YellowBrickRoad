// Aerial, one take: high over the little house and its plaza, down onto the yellow brick road, low and fast along it like a racing drone
// with glances left, right and down, across the seam into Chapter 2, past the Scarecrow, rising to look down on the fork.
// Every frame is a pure function of its index (all poses computed first). Dorothy and Toto stay on the plaza; once the camera is far off,
// the (hidden) player rides under it so the World's light, grass and streaming follow the camera as they follow her in the game.
var every = EVERY; var suffix = "SUFFIX";
UnityEngine.Vector3 V(float x, float y, float z) => new UnityEngine.Vector3(x, y, z);
float SS(float a, float b, float x) { float t = UnityEngine.Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
float Bump(float u, float c, float w) { float d = (u - c) / w; return UnityEngine.Mathf.Exp(-d * d); }
System.Collections.IEnumerator Run()
{
    UnityEngine.Time.captureFramerate = 60;
    var asyncWas = UnityEditor.EditorSettings.asyncShaderCompilation; UnityEditor.EditorSettings.asyncShaderCompilation = false;
    for (int i = 0; i < 60 * 40; i++)
    {
        var c2 = YBR.WorldMap.ChunkRoot.ForChapter(2);
        if (c2 != null && c2.Ready && i > 300) break;
        Halt(); yield return null;
    }
    var tileLog = "";
    var bf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
    // Chapter 1's sunflowers open for Dorothy as she comes near (SunflowerField). Here the drone stands in for her: the field's own
    // numbers (2.6 s to open, each flower's own small wait, the neck's 80 degree limit, the gold dust at 60 %) run on every flower
    // within 55 m ahead of the camera, so the opening runs up the road in front of it, and the flowers turn their faces to it.
    var fields = UnityEngine.Object.FindObjectsByType<YBR.Narrative.SunflowerField>(UnityEngine.FindObjectsSortMode.None);
    var sfT = typeof(YBR.Narrative.SunflowerField);
    var flT = sfT.GetNestedType("Flower", bf);
    var fOpen = flT.GetField("Open"); var fDelay = flT.GetField("Delay"); var fWaited = flT.GetField("Waited"); var fLook = flT.GetField("Look");
    var fCentre = flT.GetField("Centre"); var fRoot = flT.GetField("Root"); var fPollen = flT.GetField("Pollen");
    var mPose = sfT.GetMethod("Pose", bf); var mLean = sfT.GetMethod("Lean", bf); var mRest = sfT.GetMethod("RestLook", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
    var flowers = new System.Collections.Generic.List<(UnityEngine.MonoBehaviour field, object f, UnityEngine.ParticleSystem pollen)>();
    foreach (var sf in fields)
    {
        sf.enabled = false;
        var pol = sfT.GetField("m_Pollen", bf).GetValue(sf) as UnityEngine.ParticleSystem;
        var arr = sfT.GetField("m_Flowers", bf).GetValue(sf) as System.Array;
        if (arr != null) foreach (var fo in arr) flowers.Add((sf, fo, pol));
    }
    tileLog += "sunflowers " + flowers.Count + " ";
    void Bloom(UnityEngine.Vector3 camPos, UnityEngine.Vector3 camFwd, float dt, float time)
    {
        var ground = new UnityEngine.Vector3(camPos.x, 0f, camPos.z);
        var fw = new UnityEngine.Vector3(camFwd.x, 0f, camFwd.z).normalized;
        foreach (var (sf, fo, pol) in flowers)
        {
            var c = (UnityEngine.Vector3)fCentre.GetValue(fo);
            var d = new UnityEngine.Vector3(c.x, 0f, c.z) - ground;
            bool wanted = d.magnitude < 55f && UnityEngine.Vector3.Dot(d, fw) > -20f || (float)fOpen.GetValue(fo) > 0f;
            if (!wanted) continue;
            float waited = (float)fWaited.GetValue(fo) + dt; fWaited.SetValue(fo, waited);
            float open = (float)fOpen.GetValue(fo);
            if (waited >= (float)fDelay.GetValue(fo)) { open = UnityEngine.Mathf.Min(1f, open + dt / 2.6f); fOpen.SetValue(fo, open); }
            var root = (UnityEngine.Transform)fRoot.GetValue(fo);
            var want = UnityEngine.Vector3.RotateTowards(root.forward, (camPos - c).normalized, 80f * UnityEngine.Mathf.Deg2Rad, 0f);
            var look = (UnityEngine.Vector3)fLook.GetValue(fo);
            fLook.SetValue(fo, UnityEngine.Vector3.Slerp(look, want, 1f - UnityEngine.Mathf.Pow(0.5f, dt / 0.35f)).normalized);
            mPose.Invoke(sf, new object[] { fo });
            float u = open, shown = u * u * u * (u * (6f * u - 15f) + 10f);
            if (!(bool)fPollen.GetValue(fo) && shown > 0.6f) { fPollen.SetValue(fo, true); if (pol != null) pol.Emit(new UnityEngine.ParticleSystem.EmitParams { position = c, applyShapeToPosition = true }, 9); }
        }
        foreach (var sf in fields) mLean.Invoke(sf, new object[] { time });
    }
    var ch1 = UnityEngine.Object.FindAnyObjectByType<YBR.Narrative.Ch1Director>(UnityEngine.FindObjectsInactive.Include);
    var door = new UnityEditor.SerializedObject(ch1).FindProperty("m_Door").objectReferenceValue as UnityEngine.Transform;
    var d2 = UnityEngine.Object.FindAnyObjectByType<YBR.Narrative.Ch2Director>(UnityEngine.FindObjectsInactive.Include);
    var so2 = new UnityEditor.SerializedObject(d2);
    var r2 = so2.FindProperty("m_Road").objectReferenceValue as YBR.Gameplay.RoadPath;
    var fork = (so2.FindProperty("m_Fork").objectReferenceValue as UnityEngine.Transform).position;
    var r1 = RoadOf(1, 100f);
    HudVisible(false);
    var hud = UnityEngine.Object.FindAnyObjectByType<YBR.UI.Hud>(); hud.SetFadeInstant(0f);
    // She keeps the Kansas dress she ran out in (the opening shot); only the Oz grade, as after the door opens.
    grade.SetSaturation(YBR.Narrative.Ch1DoorLight.k_OzSaturation); plr.InputEnabled = true;
    door.localRotation = UnityEngine.Quaternion.Euler(0f, 100f, 0f);
    var p = plr.transform; var cc = p.GetComponent<UnityEngine.CharacterController>();
    var fol = YBR.WorldMap.WorldRig.Instance.Toto; var toto = fol.transform;
    // The opening cuts as she reaches the spiral's centre (0, 11) running: here she runs on from there up the road (W + Shift, real input),
    // Toto after her, and the drone passes over them.
    var startRun = V(0f, 0.33f, 11f - 2.6f);
    Place(p, startRun, 0f);
    Place(toto, V(-0.6f, 0.05f, 6.5f), 0f); fol.enabled = true; fol.Follow(p);
    var bodies = p.GetComponentsInChildren<UnityEngine.Renderer>(true);
    // The Scarecrow hangs on his pole until Dorothy lifts him down: hold him exactly as Chapter 2's tile put him there.
    var crow = so2.FindProperty("m_Scarecrow").objectReferenceValue as UnityEngine.Transform;
    var crowAt = crow.position; var crowRot = crow.rotation;
    foreach (var b in crow.GetComponents<UnityEngine.Behaviour>()) if (b is YBR.Gameplay.CompanionFollower || b is UnityEngine.AI.NavMeshAgent) b.enabled = false;
    var crowLog = "crow " + crowAt + " ";
    // The road beyond the fork is Chapter 3's tile, which the streamer only loads once she is in Chapter 2. Load it now with the
    // streamer's own Load (three tiles at most, as in the game: N-100), so the far view is there when the camera looks up the road.
    var streamer = UnityEngine.Object.FindAnyObjectByType<YBR.WorldMap.WorldStreamer>();
    // The World keeps one Scarecrow. With Chapters 1-2 halted it counts them skipped, so Chapter 3's tile would claim its walking copy and drop
    // the one on the pole. Name the pole one as the World's Scarecrow first (as Chapter 2 does when she lifts him down); the copy is dropped instead.
    if (YBR.WorldMap.WorldCast.Get(YBR.WorldMap.CastRole.Scarecrow) == null) YBR.WorldMap.WorldCast.Adopt(YBR.WorldMap.CastRole.Scarecrow, crow);
    if (YBR.WorldMap.ChunkRoot.ForChapter(3) == null)
        streamer.StartCoroutine((System.Collections.IEnumerator)typeof(YBR.WorldMap.WorldStreamer).GetMethod("Load", bf).Invoke(streamer, new object[] { 3 }));
    for (int i = 0; i < 60 * 40; i++)
    {
        var c3 = YBR.WorldMap.ChunkRoot.ForChapter(3);
        if (c3 != null && c3.Ready) break;
        Halt(); yield return null;
    }
    for (int i = 0; i < 120; i++) { Halt(); crow.SetPositionAndRotation(crowAt, crowRot); yield return null; }
    tileLog += "ch3 " + (YBR.WorldMap.ChunkRoot.ForChapter(3) != null) + " crow after load " + crow.position + " parent " + (crow.parent ? crow.parent.name : "-") + " ";
    foreach (var bh in crow.GetComponents<UnityEngine.Behaviour>()) if (bh is YBR.Gameplay.CompanionFollower || bh is UnityEngine.AI.NavMeshAgent) bh.enabled = false;

    // The track: behind the house, over it, the plaza, Chapter 1's road, Chapter 2's road to the fork and on (for looking ahead).
    var raw = new System.Collections.Generic.List<UnityEngine.Vector3>();
    for (float z = 3.5f; z < 15f; z += 1f) raw.Add(V(0f, 0f, z));   // from the door: over Dorothy and Toto's heads, across the plaza
    for (float a = 0f; a < r1.Length; a += 1f) raw.Add(r1.PointAt(a));
    int n2 = raw.Count;
    for (float a = 0f; a <= 110f; a += 1f) raw.Add(r2.PointAt(a));
    int count = raw.Count;
    var sm = new UnityEngine.Vector3[count];
    for (int i = 0; i < count; i++)
    {
        UnityEngine.Vector3 acc = UnityEngine.Vector3.zero; float wsum = 0f;
        for (int j = -12; j <= 12; j++) { float w = UnityEngine.Mathf.Exp(-(j * j) / (2f * 4f * 4f)); acc += raw[UnityEngine.Mathf.Clamp(i + j, 0, count - 1)] * w; wsum += w; }
        sm[i] = acc / wsum;
    }
    var cum = new float[count];
    for (int i = 1; i < count; i++) cum[i] = cum[i - 1] + UnityEngine.Vector3.Distance(sm[i], sm[i - 1]);
    UnityEngine.Vector3 At(float s)
    {
        s = UnityEngine.Mathf.Clamp(s, 0f, cum[count - 1]);
        int lo = 0, hi = count - 1;
        while (hi - lo > 1) { int mid = (lo + hi) / 2; if (cum[mid] <= s) lo = mid; else hi = mid; }
        float t = (s - cum[lo]) / UnityEngine.Mathf.Max(1e-4f, cum[hi] - cum[lo]);
        return UnityEngine.Vector3.Lerp(sm[lo], sm[hi], t);
    }
    float sFork = cum[n2 + 71];
    float sEnd = sFork - 17f;

    // Speed: eases off the start, a long fast middle, eases into the reveal; never parked.
    const int N = 1082;            // 15 bars of the waltz
    const int EXTRA = 12;
    var speed = new float[N + EXTRA]; float tot = 0f;
    for (int f = 0; f < N + EXTRA; f++)
    {
        float u = f / (float)(N - 1);
        speed[f] = 0.10f + 0.90f * SS(0.02f, 0.26f, u) * (1f - SS(0.70f, 1.0f, u));
        if (f < N) tot += speed[f];
    }
    var eye = new UnityEngine.Vector3[N + EXTRA]; var aim = new UnityEngine.Vector3[N + EXTRA]; var fov = new float[N + EXTRA];
    float s0 = 0f;
    for (int f = 0; f < N + EXTRA; f++)
    {
        float u = f / (float)(N - 1);
        float s = s0; s0 += speed[f] / tot * sEnd;
        var g = At(s);
        // Height over the road: high above the house, down to skim at 4.5 m with a gentle swell, up again over the fork.
        float skim = 2.8f + 0.45f * UnityEngine.Mathf.Sin(u * 11.0f);   // racing-drone height, the user: not high, an FPV's view
        float h = UnityEngine.Mathf.Lerp(4.6f, skim, SS(0.03f, 0.14f, u));
        h = UnityEngine.Mathf.Lerp(h, 6f, SS(0.80f, 1.0f, u));
        eye[f] = g + V(0f, h, 0f);
        // Look ahead along the road; at the end the look settles on the fork.
        float ahead = UnityEngine.Mathf.Lerp(30f, 24f, SS(0f, 0.3f, u));
        var lookAt = At(s + ahead) + V(0f, 0.5f, 0f);
        lookAt = UnityEngine.Vector3.Lerp(lookAt, fork + V(0f, 0.2f, 4f), SS(0.80f, 1.0f, u));
        aim[f] = lookAt;
        fov[f] = UnityEngine.Mathf.Lerp(58f, 70f, SS(0.04f, 0.2f, u));
        fov[f] = UnityEngine.Mathf.Lerp(fov[f], 60f, SS(0.80f, 1.0f, u));
    }
    // Dodge trees and houses: their crowns have no colliders, so test against renderer bounds (round, a margin of 1.6 m),
    // push sideways, then smooth the push over time so it reads as a pilot weaving, never a jump. A few rounds.
    var obst = new System.Collections.Generic.List<UnityEngine.Bounds>();
    foreach (var mr in UnityEngine.Object.FindObjectsByType<UnityEngine.MeshRenderer>(UnityEngine.FindObjectsSortMode.None))
    {
        var ch = YBR.WorldMap.ChunkRoot.Of(mr.transform)?.Chapter; if (ch != 1 && ch != 2) continue;
        if (mr.name.Contains("LOD1") || mr.name.Contains("LOD2")) continue;
        var bb = mr.bounds; if (bb.size.y < 2.5f || UnityEngine.Mathf.Max(bb.size.x, bb.size.z) > 16f) continue;
        obst.Add(bb);
    }
    var off = new UnityEngine.Vector3[N + EXTRA]; int hits = 0;
    for (int round = 0; round < 6; round++)
    {
        var need = new UnityEngine.Vector3[N + EXTRA]; hits = 0;
        for (int f = 0; f < N + EXTRA; f++)
        {
            var e = eye[f] + off[f];
            foreach (var bb in obst)
            {
                if (e.y > bb.max.y + 1.0f || e.y < bb.min.y - 0.5f) continue;
                var d = new UnityEngine.Vector3(e.x - bb.center.x, 0f, e.z - bb.center.z);
                float R = 0.5f * UnityEngine.Mathf.Max(bb.size.x, bb.size.z) * 0.5f + 1.3f;   // through the gaps: past the crowns' edges, never into a trunk
                if (d.magnitude >= R) continue;
                hits++;
                var dir = d.magnitude > 0.01f ? d.normalized : V(1f, 0f, 0f);
                need[f] += dir * (R - d.magnitude) * 1.2f;
            }
        }
        if (hits == 0) break;
        for (int f = 0; f < N + EXTRA; f++)
        {
            UnityEngine.Vector3 acc = UnityEngine.Vector3.zero; float ws = 0f;
            for (int j = -40; j <= 40; j++) { int k = UnityEngine.Mathf.Clamp(f + j, 0, N + EXTRA - 1); float w = UnityEngine.Mathf.Exp(-(j * j) / (2f * 16f * 16f)); acc += need[k] * w; ws += w; }
            off[f] += acc / ws * 2.2f;
        }
    }
    for (int f = 0; f < N + EXTRA; f++) eye[f] += off[f];
    // Where weaving is not enough (trees over the road), pop up over the crowns like a pilot would, and drop back after.
    var upNeed = new float[N + EXTRA];
    for (int f = 0; f < N + EXTRA; f++)
        foreach (var bb in obst)
        {
            var e = eye[f];
            if (e.y > bb.max.y + 2.5f || e.y < bb.min.y - 0.5f) continue;
            float R = 0.5f * UnityEngine.Mathf.Max(bb.size.x, bb.size.z) * 0.9f + 2.5f;
            if (new UnityEngine.Vector2(e.x - bb.center.x, e.z - bb.center.z).magnitude >= R) continue;
            upNeed[f] = UnityEngine.Mathf.Max(upNeed[f], bb.max.y + 3.0f - e.y);
        }
    var upHold = new float[N + EXTRA];
    for (int f = 0; f < N + EXTRA; f++) for (int j = -75; j <= 75; j++) { int k = UnityEngine.Mathf.Clamp(f + j, 0, N + EXTRA - 1); upHold[f] = UnityEngine.Mathf.Max(upHold[f], upNeed[k]); }
    int upFrames = 0;
    for (int f = 0; f < N + EXTRA; f++)
    {
        float acc = 0f, ws = 0f;
        for (int j = -60; j <= 60; j++) { int k = UnityEngine.Mathf.Clamp(f + j, 0, N + EXTRA - 1); float w = UnityEngine.Mathf.Exp(-(j * j) / (2f * 24f * 24f)); acc += upHold[k] * w; ws += w; }
        float lift = UnityEngine.Mathf.Max(acc / ws, upNeed[f]);
        if (lift > 0.01f) upFrames++;
        // (no pop-up: the user wants the racing drone low the whole way; it weaves instead)
    }
    crowLog += "pop-up frames " + upFrames + " ";
    crowLog += "obstacles " + obst.Count + " hits left " + hits + " ";
    // Glances (yaw left, right; a look down) and banking into turns, from the heading's rate of change.
    var rot = new UnityEngine.Quaternion[N + EXTRA]; var yawOf = new float[N + EXTRA];
    for (int f = 0; f < N + EXTRA; f++)
    {
        float u = f / (float)(N - 1);
        float gl = 26f * Bump(u, 0.40f, 0.055f) - 28f * Bump(u, 0.54f, 0.06f);
        float down = 16f * Bump(u, 0.655f, 0.045f);
        var basis = UnityEngine.Quaternion.LookRotation(aim[f] - eye[f], UnityEngine.Vector3.up);
        rot[f] = UnityEngine.Quaternion.AngleAxis(gl, UnityEngine.Vector3.up) * basis * UnityEngine.Quaternion.Euler(down, 0f, 0f);
        yawOf[f] = rot[f].eulerAngles.y;
    }
    var roll = new float[N + EXTRA];
    for (int f = 0; f < N + EXTRA; f++)
    {
        float acc = 0f, wsum = 0f;
        for (int j = -24; j <= 24; j++)
        {
            int a = UnityEngine.Mathf.Clamp(f + j - 1, 0, N + EXTRA - 1), b = UnityEngine.Mathf.Clamp(f + j + 1, 0, N + EXTRA - 1);
            float rate = UnityEngine.Mathf.DeltaAngle(yawOf[a], yawOf[b]) * 30f;          // deg/s
            float w = UnityEngine.Mathf.Exp(-(j * j) / (2f * 10f * 10f)); acc += rate * w; wsum += w;
        }
        float u = f / (float)(N - 1);
        roll[f] = UnityEngine.Mathf.Clamp(-acc / wsum * 0.25f, -11f, 11f) * SS(0.06f, 0.2f, u) * (1f - SS(0.80f, 0.95f, u));
    }

    var cam = TakeCamera(fov[0]);
    // Steer along the road: aim 3 m ahead on the centre line, so any drift pulls her back onto the bricks.
    float RoadYaw() { float al = r1.Locate(p.position, out float ac); return Heading(r1.PointAt(al + 3f) - p.position); }
    // Movement is relative to the main camera, which here is the drone: pick the keys that point her along the road from its heading.
    void Steer()
    {
        float d = UnityEngine.Mathf.DeltaAngle(UnityEngine.Camera.main.transform.eulerAngles.y, RoadYaw());
        var k = new System.Collections.Generic.List<UnityEngine.InputSystem.Key> { UnityEngine.InputSystem.Key.LeftShift };
        if (UnityEngine.Mathf.Abs(d) < 67.5f) k.Add(UnityEngine.InputSystem.Key.W); else if (UnityEngine.Mathf.Abs(d) > 112.5f) k.Add(UnityEngine.InputSystem.Key.S);
        if (d > 22.5f && d < 157.5f) k.Add(UnityEngine.InputSystem.Key.D); else if (d < -22.5f && d > -157.5f) k.Add(UnityEngine.InputSystem.Key.A);
        Keys(k.ToArray());
    }
    for (int i = 0; i < 90; i++)
    {
        Halt(); cam.transform.SetPositionAndRotation(eye[0], rot[0]);
        if (i < 60) { Place(p, startRun, 0f); Keys(); } else Steer();
        yield return null;
    }
    var atCut = p.position;
    bool riding = false; var log = "";
    for (int f = 0; f < N + EXTRA; f++)
    {
        cam.fieldOfView = fov[f];
        cam.transform.SetPositionAndRotation(eye[f], rot[f] * UnityEngine.Quaternion.Euler(0f, 0f, roll[f]));
        // Far from the plaza: the hidden player rides under the camera, but stops short of the seam (z 180): past it the World would take
        // Chapter 2's story as skipped (its director is halted) and lift the Scarecrow off his pole.
        if (!riding && eye[f].z > 105f) { riding = true; foreach (var r in bodies) r.enabled = false; cc.enabled = false; Keys(); log += "ride at " + f + " "; }
        if (!riding) Steer();
        if (riding) { var q = eye[f]; q.z = UnityEngine.Mathf.Min(q.z, 168f); q.y = 0.33f; p.SetPositionAndRotation(q, UnityEngine.Quaternion.identity); }
        crow.SetPositionAndRotation(crowAt, crowRot);
        Bloom(cam.transform.position, cam.transform.forward, 1f / 60f, f / 60f);
        Halt();
        yield return end; if (Keep(f, every)) Grab("aerial" + suffix, f);
    }
    foreach (var r in bodies) r.enabled = true;
    UnityEditor.EditorSettings.asyncShaderCompilation = asyncWas;
    foreach (var sf in fields) sf.enabled = true;
    Finish("at the cut she was at " + atCut + "; " + tileLog + crowLog + log + "crow now " + crow.position + " sEnd " + sEnd.ToString("F0") + " fork " + fork + " end eye " + eye[N - 1]);
}
host.StartCoroutine(Run());
UnityEditor.EditorApplication.isPaused = false;
return "started";
