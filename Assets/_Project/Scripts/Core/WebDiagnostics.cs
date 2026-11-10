#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using YBR.WorldMap;

namespace YBR.Core
{
    /// <summary>
    /// N-287 and N-290 (the web build: Chapter 4's gulf walls and floor not drawn, trees gone 10 m back): F9 in a development build
    /// writes what the renderer has to the console and the screen, so the web build can be checked where the editor shows nothing wrong.
    /// The camera, the quality tier, its LOD bias and far plane; the ten nearest trees' LOD groups, which level drew last frame, their
    /// renderers' bounds and materials; the tile each stands in; every gulf wall and floor. F9 again hides it. Not in a release build:
    /// the whole file is behind DEVELOPMENT_BUILD.
    /// </summary>
    public class WebDiagnostics : MonoBehaviour
    {
        string m_Text;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            var go = new GameObject("WebDiagnostics") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<WebDiagnostics>();
        }

        // N-289 (the view leaps on a hard mouse fling): every frame's length, mouse movement, turn and camera move, kept 3 s, so F9 straight
        // after a leap shows which it was: the browser (a huge mouse count), a long frame (the hand's movement over it turned at once), or
        // the camera itself (a big move with an ordinary turn: walls). The worst since the last F9 is kept too.
        struct Frame { public float At, Dt, Mouse, Turn, Move, Reach; }
        readonly System.Collections.Generic.Queue<Frame> m_Frames = new();
        Frame m_WorstSince;
        Vector3 m_LastEye, m_LastForward;
        float m_LastReach = -1f;

        void Update()
        {
            Sample();
            var keys = Keyboard.current;
            if (keys == null || !keys.f9Key.wasPressedThisFrame)
                return;
            if (m_Text != null)
            {
                m_Text = null;
                return;
            }
            m_Text = Report();
            Debug.Log("[YBR] F9 render report\n" + m_Text);
        }

        void OnGUI()
        {
            if (m_Text == null)
                return;
            var style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 13, wordWrap = false };
            style.normal.textColor = Color.white;
            GUI.Box(new Rect(10f, 10f, Screen.width - 20f, Screen.height - 20f), m_Text, style);
        }

        void Sample()
        {
            var cam = Camera.main;
            if (cam == null)
                return;
            var mouse = Mouse.current;
            var eye = cam.transform.position;
            var forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
            var brain = cam.GetComponent<Unity.Cinemachine.CinemachineBrain>();
            var follow = brain != null && brain.ActiveVirtualCamera is Unity.Cinemachine.CinemachineVirtualCameraBase live ? live.Follow : null;
            float reach = follow != null ? Vector3.Distance(eye, follow.position) : -1f;
            var f = new Frame
            {
                At = Time.unscaledTime,
                Dt = Time.unscaledDeltaTime,
                Mouse = mouse != null ? mouse.delta.ReadValue().magnitude : 0f,
                Turn = m_LastForward.sqrMagnitude > 0f && forward.sqrMagnitude > 0f ? Vector3.Angle(m_LastForward, forward) : 0f,
                Move = m_LastEye != Vector3.zero ? Vector3.Distance(m_LastEye, eye) : 0f,
                Reach = reach >= 0f && m_LastReach >= 0f ? Mathf.Abs(reach - m_LastReach) : 0f,
            };
            m_LastEye = eye;
            m_LastForward = forward;
            m_LastReach = reach;
            m_Frames.Enqueue(f);
            while (m_Frames.Count > 0 && m_Frames.Peek().At < f.At - 3f)
                m_Frames.Dequeue();
            m_WorstSince = Worst(m_WorstSince, f);
        }

        static Frame Worst(Frame a, Frame b) => new()
        {
            Dt = Mathf.Max(a.Dt, b.Dt), Mouse = Mathf.Max(a.Mouse, b.Mouse), Turn = Mathf.Max(a.Turn, b.Turn),
            Move = Mathf.Max(a.Move, b.Move), Reach = Mathf.Max(a.Reach, b.Reach),
        };

        string CameraLine()
        {
            var last3 = new Frame();
            foreach (var f in m_Frames)
                last3 = Worst(last3, f);
            var look = FindFirstObjectByType<YBR.Gameplay.CameraLookDriver>();
            static string Row(Frame w) => $"longest frame {w.Dt * 1000f:F0} ms, mouse {w.Mouse:F0} counts in one frame, turn {w.Turn:F0} deg in one frame, " +
                                          $"camera moved {w.Move:F2} m, nearer/farther {w.Reach:F2} m in one frame";
            var line = $"view, worst in the last 3 s: {Row(last3)}\nview, worst since the last F9: {Row(m_WorstSince)}; " +
                       $"spikes dropped {(look != null ? look.SpikesDropped.ToString() : "-")}; raw or ordinary mouse: the browser console line [YBR] pointer lock";
            m_WorstSince = new Frame();
            return line;
        }

        string Report()
        {
            var sb = new StringBuilder();
            sb.AppendLine(CameraLine());
            var cam = Camera.main;
            var eye = cam != null ? cam.transform.position : Vector3.zero;
            sb.AppendLine($"camera {(cam != null ? cam.name : "none")} at {eye:F1}, far {(cam != null ? cam.farClipPlane : 0f):F0}, fov {(cam != null ? cam.fieldOfView : 0f):F0}; " +
                          $"tier {QualitySettings.GetQualityLevel()} {QualitySettings.names[QualitySettings.GetQualityLevel()]}, lodBias {QualitySettings.lodBias}, maxLOD {QualitySettings.maximumLODLevel}, " +
                          $"cross-fade {QualitySettings.enableLODCrossFade}, pipeline {(QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline.name : "default")}, " +
                          $"API {SystemInfo.graphicsDeviceType}, screen {Screen.width}x{Screen.height}");

            var trees = FindObjectsByType<LODGroup>(FindObjectsSortMode.None)
                .Where(g => g.name.StartsWith("SM_Tree_"))
                .OrderBy(g => (g.transform.position - eye).sqrMagnitude)
                .Take(10);
            foreach (var g in trees)
            {
                var lods = g.GetLODs();
                float scale = Mathf.Max(g.transform.lossyScale.x, Mathf.Max(g.transform.lossyScale.y, g.transform.lossyScale.z));
                var drew = string.Join(" ", lods.Select((l, i) => $"L{i}:{string.Join("", l.renderers.Select(r => r == null ? "-" : r.isVisible ? "V" : "."))}"));
                var first = lods.Length > 0 ? lods[0].renderers.FirstOrDefault(r => r != null) : null;
                var material = first != null ? first.sharedMaterial : null;
                var chunk = g.GetComponentInParent<ChunkRoot>();
                sb.AppendLine($"{g.name} at {g.transform.position:F1}, {Vector3.Distance(g.transform.position, eye):F0} m, size {g.size * scale:F1}, ends {string.Join("/", lods.Select(l => l.screenRelativeTransitionHeight.ToString("F3")))}, drew {drew}");
                if (first != null)
                    sb.AppendLine($"    bounds {first.bounds.center:F1} size {first.bounds.size:F1}, enabled {first.enabled}, shader {(material != null ? material.shader.name : "none")} supported {(material != null && material.shader.isSupported)}, keywords {(material != null ? string.Join(",", material.shaderKeywords) : "")}");
                if (chunk != null)
                    sb.AppendLine($"    tile {chunk.name} root {chunk.transform.position:F1} turn {chunk.transform.eulerAngles:F0} scale {chunk.transform.lossyScale:F2}, {chunk.transform.position.magnitude:F0} m from the origin");
            }

            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.name.StartsWith("GulfWall") || r.name.StartsWith("GulfFloor")))
            {
                var material = r.sharedMaterial;
                var mesh = r.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;
                sb.AppendLine($"{r.name} visible {r.isVisible} enabled {r.enabled} active {r.gameObject.activeInHierarchy}, bounds {r.bounds.center:F1} size {r.bounds.size:F1}, " +
                              $"{Vector3.Distance(r.bounds.ClosestPoint(eye), eye):F0} m, shader {(material != null ? material.shader.name : "none")} supported {(material != null && material.shader.isSupported)}, " +
                              $"mesh {(mesh != null ? mesh.vertexCount + " vertices, colours " + mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color) : "none")}, layer {r.gameObject.layer}");
            }
            return sb.ToString();
        }
    }
}
#endif
