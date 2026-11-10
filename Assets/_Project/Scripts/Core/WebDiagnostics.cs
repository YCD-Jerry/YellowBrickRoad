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

        void Update()
        {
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

        static string Report()
        {
            var sb = new StringBuilder();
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
