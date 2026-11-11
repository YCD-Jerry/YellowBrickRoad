// Chapter 4's own scene: the Lion leaps the first gulf with Dorothy (and Toto) on his back, in bullet time (user, 2026-11-11):
// only the leap (no climbing on, no turning), the flight slowed right down while the camera swings round them.
// The chapter's own Leap and MountDorothy are run by reflection; the director is halted; nothing in the project changes.
var every = EVERY; var suffix = "SUFFIX";
var BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var dir = UnityEngine.Object.FindAnyObjectByType<YBR.Narrative.Ch4Director>();
var dt = dir.GetType();
object Get(string n) { for (var t = dt; t != null; t = t.BaseType) { var fi = t.GetField(n, BF); if (fi != null) return fi.GetValue(dir); } return null; }
UnityEngine.Vector3 Ground(UnityEngine.Vector3 p) => (UnityEngine.Vector3)dt.GetMethod("Grounded", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { p });
System.Collections.IEnumerator Call(string n, params object[] a) => (System.Collections.IEnumerator)dt.GetMethod(n, BF).Invoke(dir, a);
float SS(float a, float b, float x) { float t = UnityEngine.Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
// Game-time profile of the leap (Leap: face 0.3, gather 0.55, hold 0.1, thrust 0.12, flight 1.2, landing 0.58):
// full speed into the thrust, down to SLOW by just after take-off, held through the flight, back to full speed for the landing.
const float SLOW = 0.12f, DOWN0 = 0.95f, DOWN1 = 1.38f, UP0 = 2.0f, UP1 = 2.26f, START = 0.3f, LEAPEND = 2.85f, TAIL = 0.45f;
float Scale(float g) => g < UP0 ? UnityEngine.Mathf.Lerp(1f, SLOW, SS(DOWN0, DOWN1, g)) : UnityEngine.Mathf.Lerp(SLOW, 1f, SS(UP0, UP1, g));
// Real frames of each game time, worked out ahead so the camera can move on the film's own clock.
var gAt = new System.Collections.Generic.List<float>();
{ float g = 0f; while (g < LEAPEND + TAIL) { gAt.Add(g); g += Scale(g) / 60f; } }
int FrameOf(float g) { for (int i = 0; i < gAt.Count; i++) if (gAt[i] >= g) return i; return gAt.Count - 1; }
int F0 = FrameOf(START), Fa = FrameOf(DOWN0), Fb = FrameOf(UP1), FN = gAt.Count;
System.Collections.IEnumerator Run()
{
    UnityEngine.Time.captureFramerate = 60;
    for (int i = 0; i < 8; i++) yield return null;      // the director's Start fills its home parents, then is halted
    for (int i = 0; i < 20; i++) { Halt(); yield return null; }
    HudVisible(false);
    plr.InputEnabled = false;
    var lion = (UnityEngine.Transform)Get("m_Lion");
    var stand = ((UnityEngine.Transform)Get("m_LionStand1")).position; var land = ((UnityEngine.Transform)Get("m_LionLand1")).position;
    var scare = (UnityEngine.Transform)Get("m_Scarecrow"); var tin = (UnityEngine.Transform)Get("m_TinMan");
    var toto = ((UnityEngine.Component)Get("m_Toto")).transform;
    lion.gameObject.SetActive(true);
    ((UnityEngine.Behaviour)Get("m_LionFollower")).enabled = false;
    ((UnityEngine.Behaviour)Get("m_LionAgent")).enabled = false;
    var fwd = land - stand; fwd.y = 0f; float gap = fwd.magnitude; fwd.Normalize();
    var right = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, fwd);
    float yaw = Heading(fwd);
    lion.SetPositionAndRotation(Ground(stand), UnityEngine.Quaternion.Euler(0f, yaw, 0f));
    Place(plr.transform, Ground(stand - lion.right * 1.3f), yaw + 90f);
    Place(toto, Ground(stand - lion.right * 1.3f + fwd * 0.6f), yaw + 90f);
    Place(scare, Ground(((UnityEngine.Transform)Get("m_WaitScarecrow1")).position), yaw);
    Place(tin, Ground(((UnityEngine.Transform)Get("m_WaitTin1")).position), yaw);
    ((YBR.Gameplay.CompanionFollower)Get("m_ScarecrowFollower")).Stay();
    ((YBR.Gameplay.CompanionFollower)Get("m_TinFollower")).Stay();
    for (int i = 0; i < 10; i++) yield return null;
    bool mounted = false;
    System.Collections.IEnumerator Mount() { yield return Call("MountDorothy"); mounted = true; }
    host.StartCoroutine(Mount());
    for (int i = 0; i < 600 && !mounted; i++) yield return null;
    for (int i = 0; i < 20; i++) yield return null;
    var log = "gap " + gap.ToString("F1") + " stand " + stand + " land " + land + " frames " + F0 + ".." + FN + " slow " + Fa + ".." + Fb + " mounted " + mounted;

    var cam = TakeCamera(50f);
    bool leapt = false;
    System.Collections.IEnumerator Jump() { yield return Call("Leap", Ground(land), 1.2f, 2.4f, true, null); leapt = true; }
    host.StartCoroutine(Jump());
    // The camera, on real frames: low behind her left shoulder before the spring (the Tin Woodman waits on her right); in the slow flight it swings round in front of them
    // and on to her right; it settles high on the far side as they come down.
    UnityEngine.Vector3 aim = lion.position + UnityEngine.Vector3.up * 1.4f;
    for (int f = 0; f < FN; f++)
    {
        UnityEngine.Time.timeScale = Scale(gAt[f]);
        var want = lion.position + UnityEngine.Vector3.up * 1.4f;
        aim = UnityEngine.Vector3.Lerp(aim, want, 0.35f);
        float k = SS(Fa - 20, Fb + 10, f);
        float th = UnityEngine.Mathf.Lerp(215f, -35f, k) * UnityEngine.Mathf.Deg2Rad;
        float R = UnityEngine.Mathf.Lerp(6.2f, 4.6f, SS(Fa - 20, Fa + 60, f)) + 1.6f * SS(Fb - 30, Fb + 20, f);
        float h = UnityEngine.Mathf.Lerp(-0.45f, 0.2f, k) + 1.2f * SS(Fb - 30, FN, f);
        var pos = aim + R * (UnityEngine.Mathf.Cos(th) * right + UnityEngine.Mathf.Sin(th) * fwd) + UnityEngine.Vector3.up * h;
        cam.transform.SetPositionAndRotation(pos, UnityEngine.Quaternion.LookRotation(aim - pos, UnityEngine.Vector3.up));
        yield return end;
        if (f >= F0 && Keep(f - F0, every)) Grab("c4_leap" + suffix, f - F0);
    }
    UnityEngine.Time.timeScale = 1f;
    Finish(log + " leapt " + leapt + " lion " + lion.position);
}
host.StartCoroutine(Run());
UnityEditor.EditorApplication.isPaused = false;
return "started";
