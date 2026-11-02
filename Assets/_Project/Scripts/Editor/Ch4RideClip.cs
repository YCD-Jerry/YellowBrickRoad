using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace YBR.EditorTools
{
    /// <summary>
    /// Sitting astride the Lion (the user, 2026-11-02: no more standing on him): one held humanoid pose, made from Mixamo's Sitting Idle
    /// with the thighs parted round his back, the knees let down and the hands forward on his mane. Any humanoid can wear it.
    /// </summary>
    public static class Ch4RideClip
    {
        public const string Path = "Assets/_Project/Art/Characters/Mixamo/A_RideLion.anim";
        const string k_Source = "Assets/_Project/Art/Characters/Henry/Animations/A_Henry_SitIdle.fbx";

        /// <summary>The muscles that differ from the sitting pose.</summary>
        public static readonly Dictionary<string, float> Pose = new()
        {
            { "Left Upper Leg Front-Back", -0.42f }, { "Right Upper Leg Front-Back", -0.42f },
            { "Left Upper Leg In-Out", 0.9f }, { "Right Upper Leg In-Out", 0.9f },
            { "Left Lower Leg Stretch", 0.3f }, { "Right Lower Leg Stretch", 0.3f },
            { "Spine Front-Back", 0.3f }, { "Chest Front-Back", 0.18f }, { "Head Nod Down-Up", -0.05f },
            { "Left Arm Front-Back", -0.2f }, { "Right Arm Front-Back", -0.2f },
            { "Left Arm Down-Up", -0.38f }, { "Right Arm Down-Up", -0.38f },
            { "Left Forearm Stretch", 0.85f }, { "Right Forearm Stretch", 0.85f },
        };

        public static AnimationClip Build(Dictionary<string, float> tune = null)
        {
            var source = AssetDatabase.LoadAllAssetsAtPath(k_Source).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
            var clip = new AnimationClip { name = "A_RideLion" };
            foreach (var binding in AnimationUtility.GetCurveBindings(source))
            {
                float value = AnimationUtility.GetEditorCurve(source, binding).Evaluate(0f);
                if (Pose.TryGetValue(binding.propertyName, out var set))
                    value = set;
                if (tune != null && tune.TryGetValue(binding.propertyName, out var tuned))
                    value = tuned;
                // The body upright over the seat: the sitting clip leans back on its chair.
                if (binding.propertyName == "RootQ.x") value = 0f;
                if (binding.propertyName == "RootQ.y") value = 0f;
                if (binding.propertyName == "RootQ.z") value = 0f;
                if (binding.propertyName == "RootQ.w") value = 1f;
                clip.SetCurve(binding.path, binding.type, binding.propertyName, AnimationCurve.Constant(0f, 1f, value));
            }
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            settings.keepOriginalPositionY = true;
            settings.keepOriginalPositionXZ = true;
            settings.keepOriginalOrientation = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.DeleteAsset(Path);
            AssetDatabase.CreateAsset(clip, Path);
            AssetDatabase.SaveAssets();
            return clip;
        }

        /// <summary>The hips' height and forward offset above the root in this pose, for the director's seat (as shares of human scale).</summary>
        public static Vector2 Hips(AnimationClip clip)
        {
            float y = 0f, z = 0f;
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
            {
                if (binding.propertyName == "RootT.y") y = AnimationUtility.GetEditorCurve(clip, binding).Evaluate(0f);
                if (binding.propertyName == "RootT.z") z = AnimationUtility.GetEditorCurve(clip, binding).Evaluate(0f);
            }
            return new Vector2(y, z);
        }
    }
}
