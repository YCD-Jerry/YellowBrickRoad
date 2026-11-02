// Prologue audit: Dorothy's story moves where they really happen, at fixed times, with the skin forced to recalculate: kneeling at the bed (Kansas house),
// the stumble, kneeling at the flying house's trap door, lying on the flying bed; the fetch's throw; Henry rising; Em at the hatch; the laugh. Nothing saved.
if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
var tag = System.IO.File.ReadAllText("D:/GameDev/_eval/a0_tag.txt").Trim();
var folder = "D:/GameDev/YellowBrickRoad/docs/reviews/audit-ch0-20261103";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var director = UnityEngine.Object.FindFirstObjectByType<YBR.Narrative.Ch0Director>();
var so = new UnityEditor.SerializedObject(director);
T Get<T>(string n) where T : UnityEngine.Object => (T)so.FindProperty(n).objectReferenceValue;
var player = UnityEngine.GameObject.Find("Dorothy").transform;
var anim = player.Find("Body").GetComponent<UnityEngine.Animator>();
var toto = UnityEngine.GameObject.Find("Toto").transform;
var main = UnityEngine.Camera.main;
var go = new UnityEngine.GameObject("TmpCam"); var cam = go.AddComponent<UnityEngine.Camera>(); cam.CopyFrom(main);
var data = go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
data.renderPostProcessing = true; cam.nearClipPlane = 0.03f; cam.farClipPlane = 1000f; cam.fieldOfView = 42f;
foreach (var sk in UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) sk.forceMatrixRecalculationPerRender = true;
const int W = 640, H = 400, Cols = 5, Rows = 6;
var rt = new UnityEngine.RenderTexture(W, H, 24); var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var sheet = new UnityEngine.Texture2D(W * Cols, H * Rows, UnityEngine.TextureFormat.RGB24, false);
void Grab(int r, int c)
{
    cam.targetTexture = rt; cam.Render(); cam.Render(); UnityEngine.RenderTexture.active = rt;
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; cam.targetTexture = null;
    sheet.SetPixels(c * W, (Rows - 1 - r) * H, W, H, tex.GetPixels());
}
void Look(UnityEngine.Vector3 from, UnityEngine.Vector3 to) { go.transform.position = from; go.transform.LookAt(to); }
// Plays the controller's own states as the director does, stepping the Animator.
void Run(int row, System.Action<int> perShot, params (string state, float blend, float wait)[] steps)
{
    anim.Rebind(); anim.Update(0f);
    int c = 0; string last = null;
    foreach (var (state, blend, wait) in steps)
    {
        if (state != last) { anim.CrossFadeInFixedTime(state, blend); anim.Update(0f); }
        last = state;
        float done = 0f;
        while (done < wait) { anim.Update(1f / 30f); done += 1f / 30f; }
        perShot?.Invoke(c);
        if (c < Cols) Grab(row, c);
        c++;
    }
}
var log = new System.Text.StringBuilder();
var states = new System.Collections.Generic.List<string>();
var controller = anim.runtimeAnimatorController as UnityEditor.Animations.AnimatorController;
foreach (var st in controller.layers[0].stateMachine.states) states.Add(st.state.name);
log.AppendLine("states: " + string.Join(",", states));

// 1. Under the bed, in the Kansas house.
var under = Get<UnityEngine.Transform>("m_UnderBedSpot");
var kneel = under.position + new UnityEngine.Vector3(-0.75f, 0f, 0f);
kneel.y = under.position.y;
player.SetPositionAndRotation(kneel, UnityEngine.Quaternion.LookRotation(under.position - kneel));
toto.position = under.position;
var side = kneel + new UnityEngine.Vector3(-1.2f, 0.9f, 1.8f);
Look(side, kneel + UnityEngine.Vector3.up * 0.45f);
Run(0, null, ("KneelDown", 0.2f, 0.5f), ("KneelDown", 0f, 0.5f), ("ReachLoop", 0.2f, 0.5f), ("StandUpHolding", 0.25f, 0.6f), ("StandUpHolding", 0f, 0.6f));

// 2. The lurch, inside.
var hole = Get<UnityEngine.Transform>("m_TrapdoorHole");
var at = hole.position + new UnityEngine.Vector3(1.45f, 0f, -0.6f);
player.SetPositionAndRotation(at, UnityEngine.Quaternion.LookRotation(hole.position - at));
toto.position = at + new UnityEngine.Vector3(0.7f, 0f, -1.2f);
Look(at + new UnityEngine.Vector3(-1.9f, 1.3f, -0.9f), at + new UnityEngine.Vector3(0.4f, 0.5f, 0f));
Run(1, null, ("Stumble", 0.1f, 0.3f), ("Stumble", 0f, 0.5f), ("Stumble", 0f, 0.4f), ("Stumble", 0f, 0.3f), ("Stumble", 0f, 0.3f));

// 3. The flying house: the trap door, then the bed.
var kansas = Get<UnityEngine.GameObject>("m_KansasRoot"); var flight = Get<UnityEngine.GameObject>("m_FlightRoot");
kansas.SetActive(false); flight.SetActive(true);
var fhole = Get<UnityEngine.Transform>("m_FlightTrapdoorHole");
var spawn = Get<UnityEngine.Transform>("m_FlightPlayerSpawn");
var away = UnityEngine.Vector3.ProjectOnPlane(spawn.position - fhole.position, UnityEngine.Vector3.up).normalized;
var fk = fhole.position + away * 0.8f;
player.SetPositionAndRotation(new UnityEngine.Vector3(fk.x, spawn.position.y, fk.z), UnityEngine.Quaternion.LookRotation(-away));
toto.position = fhole.position + UnityEngine.Vector3.down * 0.32f;
var cross = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, away);
Look(fhole.position + UnityEngine.Vector3.up * 1.55f + cross * 1.0f - away * 1.1f, fk - away * 0.3f + UnityEngine.Vector3.up * 0.2f);
Run(2, c => { if (c == 3) toto.position = fhole.position + UnityEngine.Quaternion.Euler(0f, 62f, 0f) * away * 1.05f + UnityEngine.Vector3.down * 0f; }, ("KneelDown", 0.2f, 0.9f), ("KneelReachDown", 0.2f, 0.4f), ("KneelReachDown", 0f, 0.4f), ("PullUp", 0.15f, 0.5f), ("StandUpHolding", 0.25f, 0.6f));

// 4. Lying on the bed: as LieDown does it.
var bedR = Get<UnityEngine.Renderer>("m_FlightBedBody");
var bed = bedR.bounds;
log.AppendLine($"bed bounds {bed.center} size {bed.size}, floor {spawn.position.y}");
bool alongX = bed.size.x > bed.size.z;
var feet = so.FindProperty("m_BedFeet").floatValue; var liftBed = so.FindProperty("m_BedLie").floatValue;
var along = (alongX ? UnityEngine.Vector3.right : UnityEngine.Vector3.forward) * feet;
var acrossB = alongX ? UnityEngine.Vector3.forward : UnityEngine.Vector3.right;
var centre = new UnityEngine.Vector3(bed.center.x, spawn.position.y, bed.center.z);
float half = alongX ? bed.extents.z : bed.extents.x;
if (UnityEngine.Vector3.Dot(spawn.position - centre, acrossB) < 0f) acrossB = -acrossB;
var bedside = centre + acrossB * (half + 0.3f);
foreach (var g in anim.GetComponents<YBR.Gameplay.FootGrounder>()) g.enabled = false;
Look(centre + acrossB * 2.3f + along * 0.7f + UnityEngine.Vector3.up * 1.3f, centre + UnityEngine.Vector3.up * 0.5f);
player.rotation = UnityEngine.Quaternion.LookRotation(along);
float lieT = 0f;
Run(3, c => { lieT = new[] { 0.5f, 1.1f, 1.7f, 2.3f, 2.85f }[c]; float k = UnityEngine.Mathf.SmoothStep(0f, 1f, UnityEngine.Mathf.InverseLerp(0.35f, 1.9f, lieT)); player.position = UnityEngine.Vector3.Lerp(bedside, centre + UnityEngine.Vector3.up * liftBed, k); }, ("LieDown", 0.25f, 0.5f), ("LieDown", 0f, 0.6f), ("LieDown", 0f, 0.6f), ("LieDown", 0f, 0.6f), ("LieDown", 0f, 0.55f));
var hips = anim.GetBoneTransform(UnityEngine.HumanBodyBones.Hips).position; var headB = anim.GetBoneTransform(UnityEngine.HumanBodyBones.Head).position;
log.AppendLine($"lying: hips {hips} head {headB} root {player.position}; bed top {bed.max.y}");
foreach (var g in anim.GetComponents<YBR.Gameplay.FootGrounder>()) g.enabled = true;
flight.SetActive(false); kansas.SetActive(true);

// 5. The throw in the yard: stick in hand, then on its arc.
player.SetPositionAndRotation(new UnityEngine.Vector3(-6f, 0f, -6f), UnityEngine.Quaternion.Euler(0f, 80f, 0f));
toto.position = new UnityEngine.Vector3(-4.7f, 0f, -5.9f);
var stick = Get<UnityEngine.Rigidbody>("m_Stick");
var hand = Get<UnityEngine.Transform>("m_Hand");
foreach (var aim in hand.GetComponents<YBR.Gameplay.AimedHold>()) aim.enabled = false;
stick.isKinematic = true; stick.transform.SetParent(hand, false); stick.transform.localPosition = UnityEngine.Vector3.zero; stick.transform.localRotation = UnityEngine.Quaternion.Euler(0f, 90f, 0f);
Look(player.position + player.right * 3.4f + player.forward * 0.7f + UnityEngine.Vector3.up * 1.3f, player.position + UnityEngine.Vector3.up * 1f + player.forward * 0.8f);
UnityEngine.Vector3 rel = UnityEngine.Vector3.zero;
Run(4, c =>
{
    if (c == 2) { stick.transform.SetParent(null, true); rel = stick.position; }
    if (c >= 2) { float dt = (c - 1) * 0.3f; stick.transform.position = rel + player.forward * 7.5f * dt + UnityEngine.Vector3.up * (4.5f * dt - 4.9f * dt * dt); stick.transform.rotation = UnityEngine.Quaternion.Euler(dt * 300f, dt * 200f, 0f); }
}, ("Throw", 0.1f, 0.4f), ("Throw", 0f, 0.4f), ("Throw", 0f, 0.05f), ("Throw", 0f, 0.3f), ("Throw", 0f, 0.3f));
stick.transform.SetParent(kansas.transform, true);

// 6. The laugh: the warm motes round her, at the rate the director emits.
var laugh = Get<UnityEngine.ParticleSystem>("m_LaughLight");
Look(player.position + player.forward * 3.8f + player.right * 0.9f + UnityEngine.Vector3.up * 1.4f, player.position + UnityEngine.Vector3.up * 1f);
anim.Rebind(); anim.Update(0.1f);
laugh.Simulate(0f, true, true); laugh.Emit(40);
for (int c = 0; c < Cols; c++) { laugh.Simulate(0.45f, true, false, false); Grab(5, c); }
System.IO.File.WriteAllBytes($"{folder}/story_{tag}.png", sheet.EncodeToPNG());
UnityEngine.Object.DestroyImmediate(go);
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch0_Prologue.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
return log.ToString();
