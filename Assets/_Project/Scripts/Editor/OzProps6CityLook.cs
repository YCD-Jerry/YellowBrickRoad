using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using YBR.Gameplay;

namespace YBR.EditorTools
{
    /// <summary>
    /// How the Emerald City is lit (the user, 2026-11-05: raise its quality). Chapter 6's own sky, sun, haze, post and reflection probes, set after
    /// the shared OzLight and OzPost so the other chapters don't change. The look comes from ART-090 and ART-150: warm golden haze, green glass that
    /// glows, a soft sky, never navy. Book XI: "even the sky above the City had a green tint": _EC_Spectacled, raised by Ch6Director.Tint.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        const string k_City2ProbeDir = k_Ch6Art + "/CityProbes";

        /// <summary>The sky, the sun, the ambient and the haze of Chapter 6, over what OzLight set.</summary>
        static void City2Sky(Light sun)
        {
            sun.color = new Color(1f, 0.94f, 0.8f);
            sun.intensity = 2.7f;

            string path = k_MaterialDir + "/Ch6_Sky.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (sky == null)
            {
                sky = new Material(Shader.Find("YBR/OzEmeraldSky"));
                AssetDatabase.CreateAsset(sky, path);
            }
            sky.shader = Shader.Find("YBR/OzEmeraldSky");
            sky.SetFloat("_Exposure", 1f);
            sky.SetFloat("_Cirrus", 0.55f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            Shader.SetGlobalFloat("_EC_Spectacled", 0f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.7f, 0.76f);
            RenderSettings.ambientEquatorColor = new Color(0.8f, 0.76f, 0.58f);
            RenderSettings.ambientGroundColor = new Color(0.4f, 0.44f, 0.3f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.95f, 0.92f, 0.78f);
            RenderSettings.fogDensity = 0.0024f;
        }

        /// <summary>Post for the city: gentle contrast, hues that keep their colour, a soft glow on glass, only the far horizon blurred.</summary>
        static void City2Post(VolumeProfile profile)
        {
            if (profile.TryGet<ColorAdjustments>(out var adjustments))
            {
                adjustments.postExposure.Override(0.05f);
                adjustments.contrast.Override(14f);
            }
            if (profile.TryGet<Tonemapping>(out var tonemap))
                tonemap.mode.Override(TonemappingMode.Neutral);
            if (profile.TryGet<Bloom>(out var bloom))
            {
                bloom.threshold.Override(1f);
                bloom.intensity.Override(0.5f);
                bloom.scatter.Override(0.72f);
                bloom.tint.Override(new Color(1f, 0.95f, 0.82f));
            }
            if (profile.TryGet<SplitToning>(out var split))
            {
                split.shadows.Override(new Color(0.5f, 0.58f, 0.56f));
                split.highlights.Override(new Color(0.64f, 0.6f, 0.5f));
            }
            if (profile.TryGet<DepthOfField>(out var depth))
            {
                depth.gaussianStart.Override(140f);
                depth.gaussianEnd.Override(700f);
                depth.gaussianMaxRadius.Override(0.25f);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }

        /// <summary>A polished floor of green marble with rows of emeralds at the joints (Book XI), in place of the plain tiled one.</summary>
        static void City2Pave(Material floor)
        {
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(k_City2Art + "/T_EC_Pave_BaseColor.png");
            if (map == null)
                return;
            City2Texture(k_City2Art + "/T_EC_Pave_BaseColor.png", false, 2048);
            floor.shader = Shader.Find("YBR/OzCityStone");
            floor.SetTexture("_BaseMap", map);
            floor.SetTexture("_BumpMap", City2Texture(k_City2Art + "/T_EC_Pave_Normal.png", true, 2048));
            floor.SetFloat("_BumpScale", 1f);
            // Deeper than its map: lit by the sun and the whole sky, the map's own green read as pale mint against the walls.
            floor.SetColor("_BaseColor", new Color(0.56f, 0.68f, 0.6f));
            floor.SetFloat("_TileSize", 4.8f);
            floor.SetFloat("_Smoothness", 0.56f);
            floor.SetFloat("_Breakup", 0.12f);
            floor.SetFloat("_Metallic", 0f);
            floor.SetFloat("_Fade", 0f);
            floor.SetFloat("_Pale", 0f);
            floor.SetFloat("_Gems", 1f);
            floor.SetColor("_Emission", Color.black);
            floor.SetColor("_Glow", Color.black);
            floor.SetFloat("_FogAmount", 1f);
            floor.SetFloat("_Ao", 1f);
            EditorUtility.SetDirty(floor);
        }

        /// <summary>A texture with the import it needs: normal or colour, its size kept, sharp at a glancing angle.</summary>
        static Texture2D City2Texture(string path, bool normal, int size)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (importer.textureType != type || importer.maxTextureSize != size || importer.anisoLevel != 8)
                {
                    importer.textureType = type;
                    importer.maxTextureSize = size;
                    importer.anisoLevel = 8;
                    importer.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>
        /// Baked reflections, last thing before the scene is saved. With no probe the city's gold and polished stone reflected a black sky. One far probe
        /// serves as the scene's default; the road, the street and the square each have their own, boxed, so the floor reflects the walls that stand there.
        /// </summary>
        static void BakeCity2Probes(Transform parent)
        {
            if (!City2Ready)
                return;
            ProjectSetup.EnsureFolder(k_City2ProbeDir);
            // Only when the look has changed (ec2_round.ps1 -Probes leaves this file): rewriting them on every rebuild now and then met a file still
            // mapped, and Unity's modal 'Opening file failed' froze the editor for everyone. A stale reflection hurts nothing.
            const string k_RebakeMark = "Temp/ybr_rebake_probes";
            bool rebake = System.IO.File.Exists(k_RebakeMark);
            System.IO.File.Delete(k_RebakeMark);
            bool wasAsync = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;       // or the bake takes the flat cyan placeholder for the walls
            try
            {
                var root = new GameObject("CityProbes").transform;
                root.SetParent(parent, false);
                Cubemap Bake(string name, Vector3 at, Vector3 box, int importance, bool boxed)
                {
                    var go = new GameObject(name);
                    go.transform.SetParent(root, false);
                    go.transform.position = at;
                    var probe = go.AddComponent<ReflectionProbe>();
                    probe.mode = ReflectionProbeMode.Baked;
                    probe.resolution = 256;
                    probe.hdr = true;
                    probe.size = box;
                    probe.boxProjection = boxed;
                    probe.importance = importance;
                    probe.blendDistance = boxed ? 4f : 0f;
                    probe.nearClipPlane = 0.3f;
                    probe.farClipPlane = 1500f;
                    string path = $"{k_City2ProbeDir}/{name}.exr";
                    if ((rebake || AssetDatabase.LoadAssetAtPath<Cubemap>(path) == null) && !Lightmapping.BakeReflectionProbe(probe, path))
                    {
                        Debug.LogError($"[YBR] Could not bake {name}");
                        return null;
                    }
                    if (rebake)
                        AssetDatabase.ImportAsset(path);
                    var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(path);
                    probe.mode = ReflectionProbeMode.Custom;
                    probe.customBakedTexture = cube;
                    return cube;
                }
                var far = Bake("Probe_Far", new Vector3(0f, 30f, -40f), new Vector3(3000f, 1000f, 3000f), 0, false);
                if (far != null)
                {
                    RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
                    RenderSettings.customReflectionTexture = far;
                }
                Bake("Probe_Road", new Vector3(0f, 2.2f, -24f), new Vector3(120f, 60f, 44f), 1, true);
                Bake("Probe_Street", new Vector3(0f, 2.2f, 30f), new Vector3(30f, 50f, 46f), 2, true);
                Bake("Probe_Square", new Vector3(0f, 3f, 61f), new Vector3(50f, 60f, 22f), 2, true);
                // Inside: the floors reflect the room, not the sky. They bake with the palace's shell on, which is outside these walls anyway.
                if (City2GateIn)
                    Bake("Probe_GateRoom", new Vector3(0f, 2.2f, 4.4f), new Vector3(6.2f, 8f, 6.8f), 3, true);
                if (City2InsideIn)
                {
                    Bake("Probe_Hall", new Vector3(0f, 2.6f, 82f), new Vector3(19.6f, 11.4f, 19.2f), 3, true);
                    Bake("Probe_Guest", new Vector3(-14f, 1.8f, 77f), new Vector3(7.5f, 3.8f, 5.5f), 3, true);
                }
                if (City2ThroneIn)
                    Bake("Probe_Throne", new Vector3(0f, 3f, 105f), new Vector3(23.6f, 18.6f, 23.6f), 3, true);
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = wasAsync;
            }
        }
    }
}
