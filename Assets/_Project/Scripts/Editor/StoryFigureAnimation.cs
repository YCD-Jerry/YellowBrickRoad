using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using YBR.Gameplay;

namespace YBR.EditorTools
{
    public static partial class Ch0GrayboxBuilder
    {
        const string k_StoryFigureController = "Assets/_Project/Art/Characters/StoryFigure.controller";
        static RuntimeAnimatorController s_StoryFigureController;

        // The director moves the roots by coroutine. HumanoidAnimator reads their actual
        // displacement, so approaching, leaving and stopping all drive the same in-place clips.
        static void ConfigureStoryFigureAnimation(GameObject root, GameObject visual)
        {
            var animator = visual.GetComponentInChildren<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman || !animator.avatar.isValid)
                throw new System.InvalidOperationException("Missing valid Humanoid avatar on " + root.name);
            if (s_StoryFigureController == null)
            {
                AnimationClip Clip(string path, string name) => AssetDatabase.LoadAllAssetsAtPath(path)
                    .OfType<AnimationClip>().First(c => c.name == name);
                // Shared clips, all Humanoid: Idle is Tripo's preset kept in its own file (the current Dorothy model has none).
                var idle = Clip(CharacterArt.DorothyFolder + "/Animations/A_Dorothy_Idle.fbx", "Idle");
                var walk = Clip(CharacterArt.DorothyFolder + "/Animations/A_Dorothy_Walk.fbx", "Walk");
                var run = Clip(CharacterArt.DorothyFolder + "/Animations/A_Dorothy_Run.fbx", "Run");
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(k_StoryFigureController)
                    ?? AnimatorController.CreateAnimatorControllerAtPath(k_StoryFigureController);
                var machine = controller.layers[0].stateMachine;
                foreach (var child in machine.states) machine.RemoveState(child.state);
                foreach (var tree in AssetDatabase.LoadAllAssetsAtPath(k_StoryFigureController).OfType<BlendTree>())
                    Object.DestroyImmediate(tree, true);
                foreach (var parameter in controller.parameters) controller.RemoveParameter(parameter);
                controller.AddParameter(CharacterArt.SpeedParam, AnimatorControllerParameterType.Float);
                var state = controller.CreateBlendTreeInController("Locomotion", out var blend);
                blend.blendType = BlendTreeType.Simple1D;
                blend.blendParameter = CharacterArt.SpeedParam;
                blend.useAutomaticThresholds = false;
                blend.children = new[] {
                    new ChildMotion { motion = idle, threshold = 0f, timeScale = 1f },
                    new ChildMotion { motion = walk, threshold = 1.1f, timeScale = 1f },   // Mixamo "Walking" travels 1.09 m/s on Dorothy's hips (clip_native_speed.cs)
                    // Companions catch up at 2.2-3.0 m/s (CompanionFollower per chapter): Mixamo "Running" travels
                    // 3.03 m/s at 1x, so between the two the blend keeps the planted foot about matched.
                    new ChildMotion { motion = run, threshold = 3f, timeScale = 1f }
                };
                machine.defaultState = state;
                CharacterArt.IkPass(controller);
                s_StoryFigureController = controller;
            }
            // Tripo's Witch avatar retargets these shared clips 180 degrees behind the root's
            // forward (unlike the Munchkin). Keep the director's forward as her animated facing.
            // Verified against front/three-quarter fixed-time Idle and Walk preview renders.
            if (root.name == "WitchOfTheNorth")
                visual.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            animator.runtimeAnimatorController = s_StoryFigureController;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var driver = root.GetComponent<HumanoidAnimator>() ?? root.AddComponent<HumanoidAnimator>();
            driver.Configure(animator);
            // Bows bend at the waist (BodyLean, StoryDirector.Bow), not the whole figure tipping like a plank.
            var lean = root.GetComponent<BodyLean>() ?? root.AddComponent<BodyLean>();
            lean.Configure(animator, root.transform);
        }
    }
}
