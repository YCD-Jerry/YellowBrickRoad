using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using YBR.Narrative;

namespace YBR.EditorTools
{
    public static partial class Ch0GrayboxBuilder
    {
        const string k_NightSkybox = "Assets/_Project/Art/Graybox/Materials/Ch7_NightSkybox.mat";
        const string k_NightStarsMat = "Assets/_Project/Art/Graybox/Materials/Ch7_NightStars.mat";
        const string k_NightStarsMesh = "Assets/_Project/Art/Graybox/Ch7_NightStars.asset";
        const int k_Stars = 320;
        const float k_SkyRadius = 300f;

        /// <summary>
        /// N-194 ⑤: the nights in the Witch's yard get a sky: deep blue instead of the day's sky, a few hundred stars and the moon (one mesh, YBR/Ch7NightSky), over the castle
        /// in the west-south-west so it shows above the wall from the yard. Off by day; Ch7Director.NightAir turns it on. No collider: it is the sky.
        /// </summary>
        static void Ch7Night(Ch7Director director, Transform castle, Vector3 centre)
        {
            var skybox = AssetDatabase.LoadAssetAtPath<Material>(k_NightSkybox);
            if (skybox == null)
            {
                skybox = new Material(Shader.Find("Skybox/Procedural"));
                AssetDatabase.CreateAsset(skybox, k_NightSkybox);
            }
            skybox.shader = Shader.Find("Skybox/Procedural");
            skybox.SetFloat("_SunDisk", 0f);
            skybox.SetFloat("_SunSize", 0f);
            skybox.SetFloat("_AtmosphereThickness", 0.55f);
            skybox.SetColor("_SkyTint", new Color(0.22f, 0.3f, 0.62f));
            skybox.SetColor("_GroundColor", new Color(0.05f, 0.05f, 0.08f));
            skybox.SetFloat("_Exposure", 0.16f);
            EditorUtility.SetDirty(skybox);

            var stars = AssetDatabase.LoadAssetAtPath<Material>(k_NightStarsMat);
            if (stars == null)
            {
                stars = new Material(Shader.Find("YBR/Ch7NightSky"));
                AssetDatabase.CreateAsset(stars, k_NightStarsMat);
            }
            stars.shader = Shader.Find("YBR/Ch7NightSky");
            EditorUtility.SetDirty(stars);

            // Fixed seed: the same sky every build. More stars high up than low, none under 8 degrees where the haze and the walls are.
            var random = new System.Random(1900);
            var vertices = new List<Vector3>();
            var corners = new List<Vector2>();
            var info = new List<Vector3>();
            var triangles = new List<int>();
            void Quad(Vector3 at, float half, float phase, float moon)
            {
                int first = vertices.Count;
                foreach (var corner in new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f) })
                {
                    vertices.Add(at);
                    corners.Add(corner);
                    info.Add(new Vector3(half, phase, moon));
                }
                triangles.AddRange(new[] { first, first + 2, first + 1, first, first + 3, first + 2 });
            }
            Vector3 Sky(float azimuth, float elevation)
            {
                float a = azimuth * Mathf.Deg2Rad, e = elevation * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e)) * k_SkyRadius;
            }
            for (int i = 0; i < k_Stars; i++)
            {
                float azimuth = (float)random.NextDouble() * 360f;
                float elevation = Mathf.Rad2Deg * Mathf.Asin(Mathf.Lerp(Mathf.Sin(8f * Mathf.Deg2Rad), 1f, (float)random.NextDouble()));
                // Most faint, a few bright.
                float bright = Mathf.Pow((float)random.NextDouble(), 3f);
                Quad(Sky(azimuth, elevation), Mathf.Lerp(0.0028f, 0.0065f, bright), (float)random.NextDouble(), 0f);
            }
            // The moon, west-south-west and 32 degrees up: over the castle's west wall from the yard.
            Quad(Sky(245f, 32f), 0.05f, 0f, 1f);

            var mesh = new Mesh { name = "Ch7_NightStars" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, corners);
            mesh.SetUVs(1, info);
            mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (k_SkyRadius * 2.2f));
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(k_NightStarsMesh);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                mesh = existing;
                EditorUtility.SetDirty(mesh);
            }
            else
                AssetDatabase.CreateAsset(mesh, k_NightStarsMesh);

            var night = new GameObject("NightSky");
            night.transform.SetParent(castle, true);
            night.transform.SetPositionAndRotation(centre, Quaternion.identity);
            var scale = castle.lossyScale;
            night.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            night.layer = 2;
            night.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = night.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = stars;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            night.SetActive(false);
            Set(director, "m_NightSky", night);
            Set(director, "m_NightSkybox", skybox);
            // The day's clouds are lit by the sun's colour, white on a night sky: they go at night.
            var clouds = GameObject.Find("Environment/Clouds");
            if (clouds != null)
                Set(director, "m_DayClouds", clouds);
        }

        const string k_ChoreArt = "Assets/_Project/Art/UI/Chores";

        /// <summary>N-194 ②: GPT's dirty pot, clean pot and rag (ART queue, transparent PNGs), readable so the panel can rub one into the other. Until all three are in, the pot is drawn.</summary>
        static void Ch7ChoreArt(Ch7Director director)
        {
            // The kitchen behind each job (commander's review of N-194), in Ch7ChorePanel.Kind's order; blurred game shots, so no mipmaps and no need to read them.
            var backdrops = new Object[4];
            int found = 0;
            foreach (var (kind, i) in new[] { ("Scrub", 0), ("Sweep", 1), ("Stoke", 2), ("Trash", 3) })
            {
                string at = $"{k_ChoreArt}/T_ChoreBg_{kind}.png";
                if (AssetImporter.GetAtPath(at) is TextureImporter backdrop)
                {
                    if (backdrop.mipmapEnabled || backdrop.maxTextureSize < 2048)
                    {
                        backdrop.mipmapEnabled = false;
                        backdrop.maxTextureSize = 2048;
                        backdrop.SaveAndReimport();
                    }
                    backdrops[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(at);
                    found++;
                }
            }
            SetArray(director, "m_ChoreBackdrops", backdrops);
            Debug.Log($"[YBR] Chapter 7: {found} of 4 job backdrops");
            // GPT's sack, broom, dustpan and the bin's two layers (ART-331..334), in that order; a missing one stays drawn. Mipmapped: they are shown smaller than drawn.
            var props = new Object[5];
            int propsFound = 0;
            foreach (var (name, i) in new[] { ("Sack", 0), ("Broom", 1), ("Dustpan", 2), ("BinBack", 3), ("BinFront", 4) })
            {
                string at = $"{k_ChoreArt}/T_Chore_{name}.png";
                if (AssetImporter.GetAtPath(at) is TextureImporter prop)
                {
                    if (!prop.alphaIsTransparency || !prop.mipmapEnabled)
                    {
                        prop.alphaIsTransparency = true;
                        prop.mipmapEnabled = true;
                        prop.SaveAndReimport();
                    }
                    props[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(at);
                    propsFound++;
                }
            }
            SetArray(director, "m_ChoreProps", props);
            Debug.Log($"[YBR] Chapter 7: {propsFound} of 5 job pictures (sack, broom, dustpan, bin back, bin front)");

            // N-228's parts (ART-350's stove, fires and logs; ART-349's rubbish made into heaps; the beads and glint cut from the target pictures until ART-346/348): read in the director's order.
            var taskNames = new[] { "Hearth", "Fire0", "Fire1", "Fire2", "Fire3", "Log1", "Log2", "Log3", "BeadLit", "BeadDark", "Glint", "Rubbish1", "Rubbish2", "Rubbish3", "Rubbish4",
                "Stain1", "Stain2", "Stain3", "Stain4", "Stain5", "Stain6", "Done" };
            var task = new System.Collections.Generic.List<Object>();
            foreach (var name in taskNames)
            {
                string at = $"{k_ChoreArt}/Task/T_Task_{name}.png";
                // Kept at their own size (not stretched to a power of two): the panel sizes each part by its width over its height.
                // The stains are read pixel by pixel (the patches take their shape from them).
                bool readable = name.StartsWith("Stain");
                if (AssetImporter.GetAtPath(at) is TextureImporter part && (!part.alphaIsTransparency || !part.mipmapEnabled || part.wrapMode != TextureWrapMode.Clamp || part.npotScale != TextureImporterNPOTScale.None || part.isReadable != readable))
                {
                    part.isReadable = readable;
                    part.npotScale = TextureImporterNPOTScale.None;
                    part.alphaIsTransparency = true;
                    part.mipmapEnabled = true;
                    part.wrapMode = TextureWrapMode.Clamp;
                    part.SaveAndReimport();
                }
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(at);
                task.Add(texture);       // a missing one stays as a gap, so every later part keeps its place
            }
            SetArray(director, "m_ChoreTaskArt", task.ToArray());
            Debug.Log($"[YBR] Chapter 7: {task.FindAll(t => t != null).Count} of {taskNames.Length} job parts (N-228)");

            var names = new[] { "T_Chore_PotDirty", "T_Chore_PotClean", "T_Chore_Rag" };
            var art = new Object[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string path = $"{k_ChoreArt}/{names[i]}.png";
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                {
                    Debug.Log($"[YBR] Chapter 7: no {path} yet, the scrubbing pot stays drawn");
                    return;
                }
                if (!importer.isReadable || !importer.alphaIsTransparency || importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.isReadable = true;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }
                art[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            SetArray(director, "m_ScrubArt", art);
        }
    }
}
