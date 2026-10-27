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
        /// <summary>Figures with motion sets of their own (Characters/Name/Animations/A_Name_*.fbx), by name; rebuilt with the shared one.</summary>
        static readonly System.Collections.Generic.Dictionary<string, RuntimeAnimatorController> s_FigureControllers = new();

        /// <summary>
        /// Idle / Walk / Run blended by Speed at 0, 1.1 and 3.0 m/s (Walk and Run are Mixamo's: Walking travels
        /// 1.09 m/s on Dorothy's hips, Running 3.03 m/s, so the planted foot stays about matched), IK pass on.
        /// Rebuilt in place, so scenes keep pointing at the same asset.
        /// </summary>
        static AnimatorController Locomotion(string path, AnimationClip idle, AnimationClip walk, AnimationClip run)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path) ?? AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            foreach (var child in machine.states) machine.RemoveState(child.state);
            foreach (var tree in AssetDatabase.LoadAllAssetsAtPath(path).OfType<BlendTree>())
                Object.DestroyImmediate(tree, true);
            foreach (var parameter in controller.parameters) controller.RemoveParameter(parameter);
            controller.AddParameter(CharacterArt.SpeedParam, AnimatorControllerParameterType.Float);
            var state = controller.CreateBlendTreeInController("Locomotion", out var blend);
            blend.blendType = BlendTreeType.Simple1D;
            blend.blendParameter = CharacterArt.SpeedParam;
            blend.useAutomaticThresholds = false;
            blend.children = new[] {
                new ChildMotion { motion = idle, threshold = 0f, timeScale = 1f },
                new ChildMotion { motion = walk, threshold = 1.1f, timeScale = 1f },
                new ChildMotion { motion = run, threshold = 3f, timeScale = 1f },
            };
            machine.defaultState = state;
            CharacterArt.IkPass(controller);
            return controller;
        }

        /// <summary>
        /// The figure's own controller when its model's folder has A_Name_Idle/Walk/Run.fbx (the Scarecrow's and
        /// the Tin Woodman's motion sets, a36eb0c), else null. Their clips get the sunken-body lift, like Dorothy's.
        /// </summary>
        static RuntimeAnimatorController FigureController(GameObject visual)
        {
            var modelPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(visual);
            if (string.IsNullOrEmpty(modelPath))
                return null;
            string folder = modelPath.Substring(0, modelPath.LastIndexOf('/'));
            string file = System.IO.Path.GetFileNameWithoutExtension(modelPath);
            if (!file.StartsWith("SK_"))
                return null;
            string name = file.Substring(3);
            if (s_FigureControllers.TryGetValue(name, out var cached))
                return cached;
            AnimationClip Clip(string kind)
            {
                string path = $"{folder}/Animations/A_{name}_{kind}.fbx";
                if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
                    return null;
                CharacterArt.LiftSunkenBody(importer);
                return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
            }
            var idle = Clip("Idle");
            var walk = Clip("Walk");
            var run = Clip("Run");
            RuntimeAnimatorController controller = null;
            if (idle != null && walk != null && run != null)
                controller = Locomotion($"{folder}/{name}.controller", idle, walk, run);
            s_FigureControllers[name] = controller;
            return controller;
        }

        // The director moves the roots by coroutine. HumanoidAnimator reads their actual
        // displacement, so approaching, leaving and stopping all drive the same in-place clips.
        static void ConfigureStoryFigureAnimation(GameObject root, GameObject visual)
        {
            var animator = visual.GetComponentInChildren<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman || !animator.avatar.isValid)
                throw new System.InvalidOperationException("Missing valid Humanoid avatar on " + root.name);
            if (s_StoryFigureController == null)
            {
                s_FigureControllers.Clear();
                AnimationClip Clip(string path, string name) => AssetDatabase.LoadAllAssetsAtPath(path)
                    .OfType<AnimationClip>().First(c => c.name == name);
                // Shared clips, all Humanoid: Idle is Tripo's preset kept in its own file (the current Dorothy model has none).
                var idle = Clip(CharacterArt.DorothyFolder + "/Animations/A_Dorothy_Idle.fbx", "Idle");
                var walk = Clip(CharacterArt.DorothyFolder + "/Animations/A_Dorothy_Walk.fbx", "Walk");
                var run = Clip(CharacterArt.DorothyFolder + "/Animations/A_Dorothy_Run.fbx", "Run");
                s_StoryFigureController = Locomotion(k_StoryFigureController, idle, walk, run);
            }
            // Tripo's Witch avatar retargets these shared clips 180 degrees behind the root's
            // forward (unlike the Munchkin). Keep the director's forward as her animated facing.
            // Verified against front/three-quarter fixed-time Idle and Walk preview renders.
            if (root.name == "WitchOfTheNorth")
                visual.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            // A figure's own motion set when it has one (the Scarecrow, the Tin Woodman), else the shared clips.
            animator.runtimeAnimatorController = FigureController(visual) ?? s_StoryFigureController;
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
