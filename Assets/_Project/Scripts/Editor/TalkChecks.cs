using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using YBR.Gameplay;
using YBR.Narrative;

namespace YBR.EditorTools
{
    /// <summary>
    /// Data checks, in edit mode, for the two rules every chapter shares. Face To Face (N-61, the skill face-to-face): each speaker
    /// each director names has a body with a head, or is listed. Interact Points (N-74): every Interactable in every scene can
    /// be stood within reach of, since the marker over it stays only until its F prompt comes up.
    /// Each ends with the open scene put back and nothing saved.
    /// </summary>
    public static class TalkChecks
    {
        static readonly string[] k_Scenes =
        {
            "Assets/_Project/Scenes/Ch0_Prologue.unity", "Assets/_Project/Scenes/Ch1_FirstDay.unity", "Assets/_Project/Scenes/Ch2_Scarecrow.unity", "Assets/_Project/Scenes/Ch3_TinWoodman.unity",
            "Assets/_Project/Scenes/Ch4_CowardlyLion.unity", "Assets/_Project/Scenes/Ch5_PoppyField.unity", "Assets/_Project/Scenes/Ch6_EmeraldCity.unity",
        };

        const float k_SmallestReach = 1f;

        [MenuItem("YBR/Check/Face To Face (N-61)")]
        public static void FaceToFaceMenu() => Debug.Log(FaceToFace());

        [MenuItem("YBR/Check/Interact Points (N-74)")]
        public static void InteractMenu() => Debug.Log(InteractPoints());

        static string Done(string back, StringBuilder report)
        {
            if (!string.IsNullOrEmpty(back))
                EditorSceneManager.OpenScene(back, OpenSceneMode.Single);
            return report.ToString();
        }

        /// <summary>
        /// Some spot in its reach with solid ground under it and room for her. NavMeshes are baked at run time, so this asks the colliders;
        /// a road's chunks have none in edit mode, but the ground runs under them.
        /// </summary>
        static bool CanStandWithinReach(Interactable point)
        {
            const int solid = ~(1 << 2);
            foreach (float share in new[] { 0.9f, 0.6f, 0.3f })
                for (int i = 0; i < 16; i++)
                {
                    var at = point.FocusPoint + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * point.Radius * share;
                    if (!Physics.Raycast(at + Vector3.up * 2.5f, Vector3.down, out var hit, 6f, solid, QueryTriggerInteraction.Ignore))
                        continue;
                    if (!Physics.CheckCapsule(hit.point + Vector3.up * 0.45f, hit.point + Vector3.up * 1.4f, 0.28f, solid, QueryTriggerInteraction.Ignore))
                        return true;
                }
            return false;
        }

        /// <summary>Every speaker of every director: what body the scene gives it, and whether it has a head to turn.</summary>
        public static string FaceToFace()
        {
            var back = EditorSceneManager.GetActiveScene().path;
            var report = new StringBuilder();
            var named = new Regex("LocalizedString\\s+\\w+\\s*=>\\s*(?:L|UI)\\(\"([^\"]*spk_[^\"]*)\"\\)");
            int missing = 0;
            foreach (var path in k_Scenes)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var director = Object.FindAnyObjectByType<StoryDirector>(FindObjectsInactive.Include);
                report.AppendLine(scene.name + ":");
                if (director == null)
                {
                    report.AppendLine("  no StoryDirector: its lines go through Hud.Say and face nobody");
                    continue;
                }
                var source = File.ReadAllText($"Assets/_Project/Scripts/Narrative/{director.GetType().Name}.cs");
                var keys = new List<string> { "spk_dorothy" };
                foreach (Match m in named.Matches(source))
                    keys.Add(m.Groups[1].Value);
                foreach (var key in keys)
                {
                    var role = key.Substring(key.IndexOf("spk_") + 4);
                    var body = director.TalkBodyOf(role);
                    if (body == null)
                    {
                        missing++;
                        report.AppendLine($"  NO BODY {role} (a voice? then use Monologue; a person? add it to TalkBodyOf)");
                        continue;
                    }
                    var animator = body.GetComponentInChildren<Animator>(true);
                    Transform head = null;
                    if (animator != null)
                        head = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : TalkFacing.FindHead(animator.transform);
                    if (head == null && animator != null)
                        head = TalkFacing.FindHead(animator.transform);
                    if (head == null)
                        missing++;
                    report.AppendLine($"  {(head != null ? "ok" : "NO HEAD")} {role}: {body.name}{(animator == null ? ", no animator (only looked at)" : "")}{(head != null ? ", head " + head.name : "")}");
                }
            }
            report.Insert(0, $"Face to face: {missing} speakers with no body or head.\n");
            return Done(back, report);
        }

        /// <summary>Every Interactable: its reach and whether anyone can stand within it.</summary>
        public static string InteractPoints()
        {
            var back = EditorSceneManager.GetActiveScene().path;
            var report = new StringBuilder();
            int total = 0, bad = 0;
            foreach (var path in k_Scenes)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var points = Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                report.AppendLine($"{scene.name}: {points.Length} points");
                foreach (var point in points)
                {
                    total++;
                    var problems = new List<string>();
                    if (point.Radius < k_SmallestReach)
                        problems.Add("reach under " + k_SmallestReach + " m");
                    if (point.Prompt == null || point.Prompt.IsEmpty)
                        problems.Add("no prompt text");
                    if (!CanStandWithinReach(point))
                        problems.Add("nowhere to stand within reach");
                    if (problems.Count > 0)
                        bad++;
                    float gap = Vector3.ProjectOnPlane(point.FocusPoint - point.transform.position, Vector3.up).magnitude;
                    report.AppendLine($"  {(problems.Count > 0 ? "BAD" : "ok")} {point.name}: reach {point.Radius:F1} m, focus {gap:F1} m from the marker{(problems.Count > 0 ? ": " + string.Join(", ", problems) : "")}");
                }
            }
            report.Insert(0, $"Interact points: {total}, {bad} with a problem.\n");
            return Done(back, report);
        }
    }
}
