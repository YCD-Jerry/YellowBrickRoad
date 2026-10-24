using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace YBR.EditorTools
{
    /// <summary>
    /// Import settings, materials and Animator controller for the rigged characters built in Blender
    /// (SourceArt/blender/build/toto_build.py and toto_anim.py). Re-run after re-exporting a model.
    /// </summary>
    public static class CharacterArt
    {
        public const string TotoFolder = "Assets/_Project/Art/Characters/Toto";
        public const string TotoModelPath = TotoFolder + "/SK_Toto.fbx";
        public const string TotoControllerPath = TotoFolder + "/Toto.controller";
        const string k_TotoMaterialDir = TotoFolder + "/Materials";

        // Animator parameters, shared with CompanionAnimator.
        public const string SpeedParam = "Speed";
        public const string AnimSpeedParam = "AnimSpeed";
        public const string SitParam = "Sit";
        public const string WagParam = "Wag";

        /// <summary>Clip name, and the travel speed (m/s) it is blended at. Sit and Wag are states of their own.</summary>
        static readonly (string clip, float speed)[] k_Locomotion = { ("Idle", 0f), ("Walk", 0.5f), ("Run", 1.8f) };

        /// <summary>Base colors match toto_build.py; smoothness gives the black coat its silky sheen.</summary>
        static readonly Dictionary<string, (Color color, float smoothness)> k_TotoMaterials = new()
        {
            { "M_TotoFur", (new Color(0.035f, 0.035f, 0.04f), 0.38f) },
            { "M_TotoFurSheen", (new Color(0.065f, 0.063f, 0.07f), 0.5f) },
            { "M_TotoEye", (new Color(0.035f, 0.02f, 0.012f), 0.92f) },
            { "M_TotoNose", (new Color(0.02f, 0.02f, 0.022f), 0.65f) },
        };

        [MenuItem("YBR/Setup/5. Import Characters")]
        public static void Import()
        {
            ImportToto();
            Debug.Log("[YBR] Characters imported.");
        }

        public static bool TotoAvailable => AssetDatabase.LoadAssetAtPath<GameObject>(TotoModelPath) != null;

        static void ImportToto()
        {
            if (AssetImporter.GetAtPath(TotoModelPath) is not ModelImporter importer)
            {
                Debug.LogWarning("[YBR] Missing model " + TotoModelPath);
                return;
            }

            ProjectSetup.EnsureFolder(k_TotoMaterialDir);
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.bakeAxisConversion = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.isReadable = false;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            foreach (var pair in k_TotoMaterials)
            {
                var material = GetOrCreateMaterial($"{k_TotoMaterialDir}/{pair.Key}.mat", pair.Value.color, pair.Value.smoothness);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), material);
            }

            // One looping clip per Blender action; takes are named "Toto_Rig|<Action>".
            var clips = new List<ModelImporterClipAnimation>();
            foreach (var take in importer.importedTakeInfos)
            {
                string name = take.name.Substring(take.name.LastIndexOf('|') + 1);
                clips.Add(new ModelImporterClipAnimation
                {
                    name = name,
                    takeName = take.name,
                    firstFrame = take.startTime * take.sampleRate,
                    lastFrame = take.stopTime * take.sampleRate,
                    loopTime = true,
                    loopPose = false,
                    keepOriginalPositionY = true,
                    keepOriginalOrientation = true,
                    keepOriginalPositionXZ = true,
                });
            }
            importer.clipAnimations = clips.ToArray();
            importer.SaveAndReimport();

            BuildTotoController();
        }

        static Material GetOrCreateMaterial(string path, Color color, float smoothness)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        static AnimationClip Clip(string name)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(TotoModelPath))
                if (asset is AnimationClip clip && clip.name == name)
                    return clip;
            Debug.LogWarning("[YBR] Toto has no clip " + name);
            return null;
        }

        /// <summary>
        /// Locomotion blend tree (Idle, Walk, Run by travel speed, played faster above a run), plus Sit
        /// and Wag states the story switches on with bools.
        /// </summary>
        static void BuildTotoController()
        {
            AssetDatabase.DeleteAsset(TotoControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(TotoControllerPath);
            controller.AddParameter(SpeedParam, AnimatorControllerParameterType.Float);
            controller.AddParameter(new AnimatorControllerParameter { name = AnimSpeedParam, type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            controller.AddParameter(SitParam, AnimatorControllerParameterType.Bool);
            controller.AddParameter(WagParam, AnimatorControllerParameterType.Bool);

            var machine = controller.layers[0].stateMachine;
            var locomotion = controller.CreateBlendTreeInController("Locomotion", out var tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = SpeedParam;
            tree.useAutomaticThresholds = false;
            foreach (var (clip, speed) in k_Locomotion)
                tree.AddChild(Clip(clip), speed);
            locomotion.speedParameter = AnimSpeedParam;
            locomotion.speedParameterActive = true;
            machine.defaultState = locomotion;

            var sit = machine.AddState("Sit");
            sit.motion = Clip("Sit");
            var wag = machine.AddState("Wag");
            wag.motion = Clip("Wag");

            void Transition(AnimatorState from, AnimatorState to, string param, bool value, float seconds)
            {
                var t = from.AddTransition(to);
                t.hasExitTime = false;
                t.duration = seconds;
                t.hasFixedDuration = true;
                t.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, param);
            }

            Transition(locomotion, sit, SitParam, true, 0.35f);
            Transition(sit, locomotion, SitParam, false, 0.3f);
            Transition(locomotion, wag, WagParam, true, 0.2f);
            Transition(wag, locomotion, WagParam, false, 0.25f);
            Transition(sit, wag, WagParam, true, 0.3f);
            AssetDatabase.SaveAssets();
        }
    }
}
