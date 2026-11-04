using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace YBR.EditorTools
{
    /// <summary>
    /// Import settings, materials and Animator controller for the rigged characters built in Blender
    /// (Toto: SourceArt/blender/build/toto_tripo.py and toto_anim.py). Re-run after re-exporting a model.
    /// </summary>
    public static class CharacterArt
    {
        public const string TotoFolder = "Assets/_Project/Art/Characters/Toto";
        public const string TotoModelPath = TotoFolder + "/SK_Toto.fbx";
        public const string TotoControllerPath = TotoFolder + "/Toto.controller";
        const string k_TotoMaterialDir = TotoFolder + "/Materials";
        const string k_TotoCoatTexture = TotoFolder + "/Textures/T_TotoCoat_BaseColor.png";

        // Dorothy: Tripo Smart Mesh P2.0, rigged by Tripo on the Mixamo skeleton, Humanoid avatar. The model
        // file carries the Idle take; Walk and Run come from their own exports of the same rig (in place).
        public const string DorothyFolder = "Assets/_Project/Art/Characters/Dorothy";
        public const string DorothyModelPath = DorothyFolder + "/SK_Dorothy.fbx";
        /// <summary>The same girl in her Oz clothes (ART-130: gingham, pink sunbonnet, silver shoes).</summary>
        public const string DorothyOzModelPath = DorothyFolder + "/SK_DorothyOz.fbx";
        const string k_DorothyOzMaterialPath = DorothyFolder + "/Materials/M_DorothyOz.mat";
        const string k_DorothyOzTexture = DorothyFolder + "/Textures/T_DorothyOz_BaseColor.png";
        /// <summary>The same girl in Kansas (ART-189: faded print dress, old boots, braids, no bonnet), for the prologue.</summary>
        public const string DorothyKansasModelPath = DorothyFolder + "/SK_DorothyKansas.fbx";
        const string k_DorothyKansasMaterialPath = DorothyFolder + "/Materials/M_DorothyKansasPrint.mat";
        const string k_DorothyKansasTexture = DorothyFolder + "/Textures/T_DorothyKansas_BaseColor.jpg";
        public const string DorothyControllerPath = DorothyFolder + "/Dorothy.controller";
        const string k_DorothyMaterialPath = DorothyFolder + "/Materials/M_DorothyKansas.mat";
        const string k_DorothyTexture = DorothyFolder + "/Textures/T_Dorothy_BaseColor.png";
        /// <summary>Tripo normalises the model to 1 unit tall; Dorothy is a twelve-year-old of about 1.45 m
        /// (user decision 2026-10-27; the Witch and Munchkins were sized to stand level with her).</summary>
        const float k_DorothyHeight = 1.45f;

        /// <summary>
        /// The one reference avatar for every Mixamo clip (2026-10-28, docs/reviews/gait-20261028): X Bot downloaded
        /// from Mixamo With Skin in T-pose. Mixamo's no-skin clip files carry no T-pose, so an avatar built from one
        /// of them takes a bent first frame (or a stale skeleton left in a reused .meta) as its reference, and every
        /// figure retargeted from it walked with bent, uneven knees, sank or floated. Each clip copies this avatar.
        /// </summary>
        public const string MixamoReferencePath = "Assets/_Project/Art/Characters/Mixamo/XBot_TPose.fbx";
        /// <summary>Mixamo clips that loop (by the name after A_Name_); the rest play once (Throw, Chop, PickUp...).</summary>
        static readonly HashSet<string> k_LoopingClips = new() { "Idle", "Walk", "Jog", "Run", "Run2", "Run3", "SitIdle", "ReachLoop", "KneelReachDown", "CarryIdle", "CarryToto", "WashIdle", "ClimbDown" };
        /// <summary>Mixamo clips that lie on the ground the whole time: their file keeps the root at standing height,
        /// so the body hovered 0.76 m up (A_Dorothy_Sleep, 2026-10-28). Root Y is based on the feet instead, Unity's
        /// own setting for such clips (not a height offset).</summary>
        static readonly HashSet<string> k_LyingClips = new() { "Sleep" };
        /// <summary>Mixamo clips that use only part of their file (by the name after A_Name_): first and last frame at
        /// 30 fps, frame 0 the file's first. The prologue's story moves (docs/chapters/ch0_asset_needs.md, ANI-0-1..5) cut
        /// from longer Mixamo takes, two of them from the same "Pull Plant" file (2026-10-28).</summary>
        static readonly Dictionary<string, (float first, float last)> k_ClipFrames = new()
        {
            { "KneelDown", (29f, 64f) },        // "Kneeling Down": the 1.2 s it takes to go down, not the idle around it
            { "StandUpHolding", (4f, 44f) },    // "Standing" (kneel to stand): the rise
            { "Stumble", (0f, 59f) },           // "Stumble Backwards": slips and sits down hard; the sitting after is cut
            { "ReachLoop", (25f, 50f) },        // "Pull Plant", kneeling: the hand low by the ground, looping
            { "KneelReachDown", (25f, 50f) },   // the same, at the trapdoor's edge
            { "PullUp", (55f, 85f) },           // "Pull Plant": the tug up
            { "OpenHatch", (55f, 130f) },       // Aunt Em, "Opening A Lid": bent down at the trapdoor, then the lift
        };

        /// <summary>Clip files imported for Dorothy, all in Animations/. Idle is Tripo's preset on the first
        /// (nine-year-old) model; Walk, Jog, Run and Throw are Mixamo clips (2026-10-27: "Walking" (the plain one; "Happy Walk" bounced too much for the Witch and the Munchkins, who share it), "Jogging",
        /// "Running" in place, and "Throw", downloaded without skin from X Bot); Throw plays once, the rest loop.
        /// Every clip file keeps its own avatar, since none shares the current model's proportions (the
        /// twelve-year-old model from 2026-10-27 carries no animation of its own).</summary>
        static readonly string[] k_DorothyClips = { "Idle", "Walk", "Jog", "Run", "Throw" };
        public const string ThrowTrigger = "Throw";

        /// <summary>
        /// Locomotion: clip, the travel speed (m/s) it is blended at, and its playback rate. She always runs
        /// when she moves (the user's choice, 2026-10-27): a light jog at walking pace, a full run when she
        /// sprints. Walk stays imported for the other figures.
        /// </summary>
        static readonly (string clip, float speed, float rate, float offset)[] k_DorothyLocomotion =
            { ("Idle", 0f, 1f, 0f), ("Walk", 1.4f, 1.28f, 0f), ("Run", 4.2f, 1.30f, 0f) };
        // Thresholds are PlayerController's walk/run speeds; rates = threshold / the clip's native travel speed on
        // Dorothy (hips 0.716 m), measured through the Animator with D:/GameDev/_eval/clip_native_speed.cs
        // (2026-10-28: Mixamo "Walking" 1.09 m/s, "Running" 2.99 m/s), so the planted foot doesn't slide. The
        // "Jogging" file stays imported but is out of the tree: the player only ever moves at walk or run speed
        // and its in-between blend made her look either timid or swaggering (the user, 2026-10-28).
        // Run3 (2026-10-28, commander): Mixamo's female "Run Forward", in place, arm space 44, instead of "Running"
        // (Run, kept imported, still used by the story figures): its heel rises to 0.39 m, not 0.57, so her shoes
        // stay inside the skirt, at about the same stride (native ~2.94 m/s). "Slow Run" (Run2) was tried first: its
        // stride needs 2.5x playback at 4.2 m/s. Offset: Run3's left-foot contact comes 0.08 of a cycle later than
        // Walk's, so the blend keeps the feet in step.
        // Back to Run the same evening (the user: "just let her sprint in the most ordinary way"; Run3's legs looked
        // bent from below). The bend was the skirt bones carrying the thigh skin inside the dress, now fixed in
        // figure_build; Run3 and Run2 stay imported. Rate 1.30, not 1.40: through the controller at 1.40 her planted
        // foot moved back at 4.53 m/s while she ran at 4.2 (dorothy_loco_check.cs).

        // Animator parameters, shared with CompanionAnimator.
        public const string SpeedParam = "Speed";
        public const string AnimSpeedParam = "AnimSpeed";
        public const string SitParam = "Sit";
        public const string WagParam = "Wag";

        /// <summary>
        /// Tripo's coat texture reads dark brown; the tint takes it toward the book's black dog, and the
        /// smoothness gives the coat its silky sheen.
        /// </summary>
        static readonly Dictionary<string, (Color tint, float smoothness, string texture)> k_TotoMaterials = new()
        {
            { "M_TotoCoat", (new Color(0.62f, 0.6f, 0.62f), 0.35f, k_TotoCoatTexture) },
        };

        [MenuItem("YBR/Setup/5. Import Characters")]
        public static void Import()
        {
            ImportToto();
            ImportMixamoClips();
            ImportDorothy();
            Debug.Log("[YBR] Characters imported.");
        }

        public static bool TotoAvailable => AssetDatabase.LoadAssetAtPath<GameObject>(TotoModelPath) != null;
        public static bool DorothyAvailable => AssetDatabase.LoadAssetAtPath<GameObject>(DorothyModelPath) != null;

        static void ImportDorothy()
        {
            if (AssetImporter.GetAtPath(DorothyModelPath) is not ModelImporter model)
            {
                Debug.LogWarning("[YBR] Missing model " + DorothyModelPath);
                return;
            }

            ProjectSetup.EnsureFolder(DorothyFolder + "/Materials");
            var material = GetOrCreateMaterial(k_DorothyMaterialPath, Color.white, 0.2f, k_DorothyTexture);
            HumanoidImport(model, null, "Idle", material);
            ArmsClearOfSkirt(model);
            if (AssetImporter.GetAtPath(DorothyOzModelPath) is ModelImporter oz)
            {
                HumanoidImport(oz, null, "Idle", GetOrCreateMaterial(k_DorothyOzMaterialPath, Color.white, 0.2f, k_DorothyOzTexture));
                ArmsClearOfSkirt(oz);
            }
            if (AssetImporter.GetAtPath(DorothyKansasModelPath) is ModelImporter kansas)
            {
                HumanoidImport(kansas, null, "Idle", GetOrCreateMaterial(k_DorothyKansasMaterialPath, Color.white, 0.2f, k_DorothyKansasTexture));
                ArmsClearOfSkirt(kansas);
            }
            // Her clip files (k_DorothyClips and the story clips) are Mixamo's, imported by ImportMixamoClips
            // against the one X Bot T-pose avatar.
            BuildDorothyController();
        }

        /// <summary>
        /// The arm's "Down-Up" muscle reaches only this far down on Dorothy's avatars (Unity's default is -60).
        /// Muscle values are fractions of the range, so every arm-down pose of every retargeted clip hangs a sixth less low
        /// (a hanging arm about 8 degrees further out); HandSkirtGuard turns an arm out further only while it would sink in, and her hands stay clear of the bell skirt and
        /// apron (user, 2026-10-30: "his hands clip into the skirt while just walking"). Raised arms are unchanged.
        /// </summary>
        const float k_DorothyArmDownLimit = -50f;

        static void ArmsClearOfSkirt(ModelImporter importer)
        {
            var description = importer.humanDescription;
            var human = description.human;
            bool changed = false;
            for (int i = 0; i < human.Length; i++)
            {
                if (human[i].humanName != "LeftUpperArm" && human[i].humanName != "RightUpperArm")
                    continue;
                int bone = (int)(human[i].humanName == "LeftUpperArm" ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                // Limit axes follow the muscle order: x twist, y front-back, z down-up.
                Vector3 Default(System.Func<int, float> get) => new(
                    get(HumanTrait.MuscleFromBone(bone, 0)), get(HumanTrait.MuscleFromBone(bone, 1)), get(HumanTrait.MuscleFromBone(bone, 2)));
                var min = Default(HumanTrait.GetMuscleDefaultMin);
                min.z = k_DorothyArmDownLimit;
                var limit = human[i].limit;
                if (!limit.useDefaultValues && limit.min == min)
                    continue;
                limit.useDefaultValues = false;
                limit.min = min;
                limit.max = Default(HumanTrait.GetMuscleDefaultMax);
                limit.center = Vector3.zero;
                human[i].limit = limit;
                changed = true;
            }
            if (!changed)
                return;
            description.human = human;
            importer.humanDescription = description;
            importer.SaveAndReimport();
        }

        /// <summary>
        /// Every Mixamo clip file in Characters/*/Animations (A_*.fbx whose skeleton is Mixamo's: "mixamorig" bones;
        /// the Tripo animal clips of the Lion and the Kalidah are left alone) is imported Humanoid, Copy From Other
        /// Avatar = the X Bot T-pose reference, one clip named after the file (A_Dorothy_Walk -> "Walk"), in place,
        /// no height offset. Run docs/reviews/gait-20261028/gait_diag.cs after any change.
        /// </summary>
        public static void ImportMixamoClips()
        {
            if (AssetImporter.GetAtPath(MixamoReferencePath) is not ModelImporter reference)
            {
                Debug.LogError("[YBR] Missing the Mixamo reference " + MixamoReferencePath);
                return;
            }
            reference.globalScale = 1f;
            reference.useFileScale = true;
            reference.importCameras = false;
            reference.importLights = false;
            reference.animationType = ModelImporterAnimationType.Human;
            reference.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            reference.sourceAvatar = null;
            reference.importAnimation = false;
            reference.materialImportMode = ModelImporterMaterialImportMode.None;
            reference.SaveAndReimport();
            var avatar = AssetDatabase.LoadAllAssetsAtPath(MixamoReferencePath).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isHuman || !avatar.isValid)
            {
                Debug.LogError("[YBR] The X Bot reference did not build a Humanoid avatar: " + MixamoReferencePath);
                return;
            }

            var paths = AssetDatabase.FindAssets("A_ t:Model", new[] { "Assets/_Project/Art/Characters" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.Contains("/Animations/A_") && p.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
                .Distinct()
                .ToArray();
            foreach (string path in paths)
            {
                if (!IsMixamoFile(path) || AssetImporter.GetAtPath(path) is not ModelImporter importer)
                    continue;
                string file = System.IO.Path.GetFileNameWithoutExtension(path);
                string clipName = file.Substring(file.LastIndexOf('_') + 1);
                importer.globalScale = 1f;
                importer.useFileScale = true;
                importer.importCameras = false;
                importer.importLights = false;
                importer.isReadable = false;
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                importer.sourceAvatar = avatar;
                importer.importAnimation = true;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                var takes = importer.importedTakeInfos;
                if (takes.Length == 0)
                {
                    Debug.LogWarning("[YBR] No take in " + path);
                    continue;
                }
                var take = takes[0];
                importer.clipAnimations = new[]
                {
                    new ModelImporterClipAnimation
                    {
                        name = clipName,
                        takeName = take.name,
                        firstFrame = k_ClipFrames.TryGetValue(clipName, out var cut) ? take.startTime * take.sampleRate + cut.first : take.startTime * take.sampleRate,
                        lastFrame = k_ClipFrames.TryGetValue(clipName, out var cut2) ? take.startTime * take.sampleRate + cut2.last : take.stopTime * take.sampleRate,
                        loopTime = k_LoopingClips.Contains(clipName),
                        lockRootRotation = true,
                        lockRootHeightY = true,
                        lockRootPositionXZ = true,
                        keepOriginalOrientation = true,
                        keepOriginalPositionY = !k_LyingClips.Contains(clipName),
                        keepOriginalPositionXZ = true,
                        heightOffset = 0f,
                        heightFromFeet = k_LyingClips.Contains(clipName),
                    },
                };
                importer.SaveAndReimport();
            }
            Debug.Log($"[YBR] Mixamo clips imported against {MixamoReferencePath}.");
        }

        /// <summary>A Mixamo export: its skeleton's bones are named mixamorig:*.</summary>
        static bool IsMixamoFile(string assetPath)
        {
            var bytes = System.IO.File.ReadAllBytes(System.IO.Path.GetFullPath(assetPath));
            var needle = System.Text.Encoding.ASCII.GetBytes("mixamorig");
            for (int i = 0, n = bytes.Length - needle.Length; i <= n; i++)
            {
                int k = 0;
                while (k < needle.Length && bytes[i + k] == needle[k])
                    k++;
                if (k == needle.Length)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// One looping, in-place humanoid clip per file (Tripo writes a single take). Clips share the model's
        /// avatar; every file's embedded material is remapped to the one textured material.
        /// </summary>
        static void HumanoidImport(ModelImporter importer, Avatar source, string clipName, Material material)
        {
            // figure_build.py already sizes the model to her height in metres; the clip files (Mixamo's X Bot)
            // are only retargeted, so their scale doesn't change hers.
            importer.globalScale = importer.assetPath == DorothyModelPath || importer.assetPath == DorothyOzModelPath || importer.assetPath == DorothyKansasModelPath ? 1f : k_DorothyHeight;
            importer.useFileScale = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.isReadable = false;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = source == null ? ModelImporterAvatarSetup.CreateFromThisModel : ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = source;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            foreach (var embedded in AssetDatabase.LoadAllAssetsAtPath(importer.assetPath).OfType<Material>())
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embedded.name), material);

            var takes = importer.importedTakeInfos;
            if (takes.Length > 0)
            {
                var take = takes[0];
                importer.clipAnimations = new[]
                {
                    new ModelImporterClipAnimation
                    {
                        name = clipName,
                        takeName = take.name,
                        firstFrame = take.startTime * take.sampleRate,
                        lastFrame = take.stopTime * take.sampleRate,
                        loopTime = clipName != "Throw",
                        lockRootRotation = true,
                        lockRootHeightY = true,
                        lockRootPositionXZ = true,
                        keepOriginalOrientation = true,
                        keepOriginalPositionY = true,
                        keepOriginalPositionXZ = true,
                    },
                };
            }
            importer.SaveAndReimport();

            // A bone mapping kept from an earlier skeleton (the first Tripo Dorothy, in centimetres) no longer
            // fits a new one: Unity then builds a non-human avatar and no clip moves her. Map afresh.
            var avatar = AssetDatabase.LoadAllAssetsAtPath(importer.assetPath).OfType<Avatar>().FirstOrDefault();
            if (source == null && (avatar == null || !avatar.isHuman))
            {
                importer.humanDescription = new HumanDescription();
                importer.SaveAndReimport();
                avatar = AssetDatabase.LoadAllAssetsAtPath(importer.assetPath).OfType<Avatar>().FirstOrDefault();
                if (avatar == null || !avatar.isHuman)
                    Debug.LogError("[YBR] No Humanoid avatar for " + importer.assetPath);
            }
            LiftSunkenBody(importer);
        }

        /// <summary>
        /// Clears the height offset an earlier version patched into Mixamo clips. Their sinking (body at RootT.y 0)
        /// and floating (2.06) came from wrong reference avatars, not from the clips; with every clip copying the X
        /// Bot T-pose avatar the body stands at about 1 (docs/reviews/gait-20261028), so nothing is patched in.
        /// Kept by name because StoryFigureAnimation calls it for the companions' motion sets.
        /// </summary>
        internal static void LiftSunkenBody(ModelImporter importer)
        {
            var clips = importer.clipAnimations;
            if (clips.Length == 0 || clips.All(c => Mathf.Approximately(c.heightOffset, 0f)))
                return;
            for (int c = 0; c < clips.Length; c++)
                clips[c].heightOffset = 0f;
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        static AnimationClip DorothyClip(string name)
        {
            string path = $"{DorothyFolder}/Animations/A_Dorothy_{name}.fbx";
            var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => c.name == name);
            if (clip == null)
                Debug.LogWarning("[YBR] Dorothy has no clip " + name);
            return clip;
        }

        /// <summary>IK pass on the base layer, so FootGrounder can set the feet on the ground.</summary>
        public static void IkPass(AnimatorController controller)
        {
            var layers = controller.layers;
            layers[0].iKPass = true;
            controller.layers = layers;
            EditorUtility.SetDirty(controller);
        }

        /// <summary>Locomotion blend tree by travel speed (HumanoidAnimator sets "Speed").</summary>
        static void BuildDorothyController()
        {
            // Rebuilt in place, not deleted: scenes (and other figures' copies) keep pointing at the same asset.
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(DorothyControllerPath)
                ?? AnimatorController.CreateAnimatorControllerAtPath(DorothyControllerPath);
            var machine = controller.layers[0].stateMachine;
            foreach (var state in machine.states)
                machine.RemoveState(state.state);
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(DorothyControllerPath).OfType<BlendTree>())
                AssetDatabase.RemoveObjectFromAsset(sub);
            foreach (var parameter in controller.parameters)
                controller.RemoveParameter(parameter);
            controller.AddParameter(SpeedParam, AnimatorControllerParameterType.Float);
            var locomotion = controller.CreateBlendTreeInController("Locomotion", out var tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = SpeedParam;
            tree.useAutomaticThresholds = false;
            var children = new List<ChildMotion>();
            foreach (var (clip, speed, rate, offset) in k_DorothyLocomotion)
                children.Add(new ChildMotion { motion = DorothyClip(clip), threshold = speed, timeScale = rate, cycleOffset = offset, directBlendParameter = SpeedParam });
            tree.children = children.ToArray();
            controller.layers[0].stateMachine.defaultState = locomotion;
            IkPass(controller);

            // The prologue's stick throw, when its clip is in: from anywhere on the trigger, back to moving after.
            var throwClip = AssetDatabase.LoadAllAssetsAtPath($"{DorothyFolder}/Animations/A_Dorothy_Throw.fbx")
                .OfType<AnimationClip>().FirstOrDefault(c => c.name == "Throw");
            if (throwClip != null)
            {
                controller.AddParameter(ThrowTrigger, AnimatorControllerParameterType.Trigger);
                var throwState = machine.AddState("Throw");
                throwState.motion = throwClip;
                var into = machine.AddAnyStateTransition(throwState);
                into.AddCondition(AnimatorConditionMode.If, 0f, ThrowTrigger);
                into.duration = 0.1f;
                into.canTransitionToSelf = false;
                // Back to moving once the follow-through settles (about 1.5 s of the 2.2 s clip).
                var back = throwState.AddTransition(locomotion);
                back.hasExitTime = true;
                back.exitTime = 0.68f;
                back.duration = 0.25f;
            }
            AssetDatabase.SaveAssets();
        }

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
                var material = GetOrCreateMaterial($"{k_TotoMaterialDir}/{pair.Key}.mat", pair.Value.tint, pair.Value.smoothness, pair.Value.texture);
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

        static Material GetOrCreateMaterial(string path, Color color, float smoothness, string texturePath = null)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            if (texturePath != null)
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Idle from the model, then the clips baked on his skeleton (BeastGaitBake), each at the speed it is true at. Sit and Wag are states of their own.</summary>
        internal static void FillTotoLocomotion(BlendTree tree)
        {
            tree.children = new ChildMotion[0];
            tree.AddChild(Clip("Idle"), 0f);
            foreach (var gait in YBR.Gameplay.CompanionAnimator.Gaits)
                tree.AddChild(Clip(gait.Clip), gait.Stride / gait.Cycle);
        }

        static AnimationClip Clip(string name)
        {
            var baked = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{TotoFolder}/Toto_{name}.anim");
            if (baked != null)
                return baked;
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
            FillTotoLocomotion(tree);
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
