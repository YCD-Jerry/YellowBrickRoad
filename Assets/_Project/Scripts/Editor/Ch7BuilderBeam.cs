using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace YBR.EditorTools
{
    public static partial class Ch0GrayboxBuilder
    {
        const string k_BeamDir = "Assets/_Project/Art/Graybox";

        /// <summary>
        /// N-234: the Witch's eye beam as light, not a box. From her eye a ribbon widening along its length, soft across, bright at the start and fading at the far
        /// end (a wide pale silver-blue glow with a narrow white core inside it, cool against the yellow stone so it reads in the sun), dust motes drifting in it, and a bright pale spot where it lands. WitchBoss turns
        /// the ribbon flat to the camera each frame and scales it (x the width, z the length); the spot is set apart from it. No colliders: it is light.
        /// </summary>
        static GameObject Ch7EyeBeam(Transform castle, out GameObject spot)
        {
            var mesh = BeamMesh();
            var shaft = BeamTexture("Ch7_EyeBeamShaft", 64, 256, (u, v) =>
            {
                float across = Mathf.Exp(-Mathf.Pow((u - 0.5f) / 0.22f, 2f));
                float along = 1f - Mathf.SmoothStep(0.7f, 1f, v);
                return across * along * Mathf.Lerp(1f, 0.55f, v);
            });
            var round = BeamTexture("Ch7_EyeBeamSpot", 128, 128, (u, v) =>
            {
                float r = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f;
                return Mathf.Pow(Mathf.Clamp01(1f - r), 1.8f);
            });

            var beam = new GameObject("EyeBeam") { layer = k_IgnoreRaycastLayer };
            beam.transform.SetParent(castle);
            void Layer(string name, float wide, Color color)
            {
                var part = new GameObject(name) { layer = k_IgnoreRaycastLayer };
                part.transform.SetParent(beam.transform, false);
                part.transform.localScale = new Vector3(wide, 1f, 1f);
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = part.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = Additive($"Ch7_EyeBeam{name}", shaft, color);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            Layer("Glow", 2.2f, new Color(0.62f, 0.84f, 1f, 0.8f));
            Layer("Core", 0.42f, new Color(0.9f, 0.97f, 1f, 1f));

            // Dust in the light: motes along the beam's length, drifting slowly.
            var dust = new GameObject("Dust") { layer = k_IgnoreRaycastLayer };
            dust.transform.SetParent(beam.transform, false);
            var motes = dust.AddComponent<ParticleSystem>();
            motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = motes.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.09f);
            main.startColor = new Color(0.9f, 0.97f, 1f, 1f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.maxParticles = 300;
            var emission = motes.emission;
            emission.rateOverTime = 130f;
            var shape = motes.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.position = new Vector3(0f, 0f, 0.5f);
            shape.scale = new Vector3(0.5f, 0.5f, 1f);
            var noise = motes.noise;
            noise.enabled = true;
            noise.strength = 0.12f;
            noise.frequency = 0.6f;
            var fade = motes.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var moteRenderer = dust.GetComponent<ParticleSystemRenderer>();
            moteRenderer.sharedMaterial = Additive("Ch7_EyeBeamDust", round, Color.white);
            moteRenderer.shadowCastingMode = ShadowCastingMode.Off;
            beam.SetActive(false);

            // Where it lands: a soft pale disc on the floor or wall.
            spot = GameObject.CreatePrimitive(PrimitiveType.Quad);
            spot.name = "EyeBeamSpot";
            spot.layer = k_IgnoreRaycastLayer;
            Object.DestroyImmediate(spot.GetComponent<Collider>());
            spot.transform.SetParent(castle);
            var spotRenderer = spot.GetComponent<MeshRenderer>();
            spotRenderer.sharedMaterial = Additive("Ch7_EyeBeamSpot", round, new Color(0.85f, 0.95f, 1f, 1f));
            spotRenderer.shadowCastingMode = ShadowCastingMode.Off;
            // No point light: on the tiled floor it lit whole tiles with hard edges (the per-object light limit); the disc carries it.
            spot.SetActive(false);
            return beam;
        }

        /// <summary>The ribbon: x across (-0.5..0.5 at the far end, a tenth of that at the eye), z along (0..1); u across, v along.</summary>
        /// <summary>The glow on her pupil (N-234): a soft round flare with a white middle, no collider; WitchBoss turns it to the camera.</summary>
        static GameObject Ch7EyeFlare(Transform castle)
        {
            var round = BeamTexture("Ch7_EyeFlare", 128, 128, (u, v) =>
            {
                float r = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f;
                float star = Mathf.Max(Mathf.Exp(-Mathf.Abs(u - 0.5f) * 40f), Mathf.Exp(-Mathf.Abs(v - 0.5f) * 40f)) * Mathf.Clamp01(1f - r);
                return Mathf.Clamp01(Mathf.Pow(Mathf.Clamp01(1f - r), 3f) + 0.6f * star);
            });
            var flare = GameObject.CreatePrimitive(PrimitiveType.Quad);
            flare.name = "EyeFlare";
            flare.layer = k_IgnoreRaycastLayer;
            Object.DestroyImmediate(flare.GetComponent<Collider>());
            flare.transform.SetParent(castle);
            var renderer = flare.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Additive("Ch7_EyeFlare", round, new Color(0.85f, 0.95f, 1f, 1f));
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            flare.SetActive(false);
            return flare;
        }

        static Mesh BeamMesh()
        {
            const string path = k_BeamDir + "/Ch7_EyeBeam.asset";
            const int steps = 12;
            var vertices = new Vector3[(steps + 1) * 2];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[steps * 12];
            for (int i = 0; i <= steps; i++)
            {
                float z = i / (float)steps, half = 0.5f * Mathf.Lerp(0.22f, 1f, Mathf.Pow(z, 0.7f));
                vertices[i * 2] = new Vector3(-half, 0f, z);
                vertices[i * 2 + 1] = new Vector3(half, 0f, z);
                uvs[i * 2] = new Vector2(0f, z);
                uvs[i * 2 + 1] = new Vector2(1f, z);
            }
            for (int i = 0, t = 0; i < steps; i++)
            {
                int a = i * 2;
                // Both faces: it is seen from either side.
                foreach (var (p, q, r) in new[] { (a, a + 2, a + 1), (a + 1, a + 2, a + 3), (a, a + 1, a + 2), (a + 1, a + 3, a + 2) })
                {
                    triangles[t++] = p;
                    triangles[t++] = q;
                    triangles[t++] = r;
                }
            }
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool made = mesh == null;
            mesh ??= new Mesh { name = "Ch7_EyeBeam" };
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.bounds = new Bounds(new Vector3(0f, 0f, 0.5f), new Vector3(1f, 1f, 1f));
            if (made)
                AssetDatabase.CreateAsset(mesh, path);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>A white picture whose alpha is <paramref name="alpha"/>(u, v), kept as an asset.</summary>
        static Texture2D BeamTexture(string name, int width, int height, System.Func<float, float, float> alpha)
        {
            string path = $"{k_BeamDir}/{name}.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            bool made = texture == null;
            if (made)
                texture = new Texture2D(width, height, TextureFormat.RGBA32, true) { name = name };
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(alpha((x + 0.5f) / width, (y + 0.5f) / height))));
            texture.SetPixels32(pixels);
            texture.Apply(true);
            if (made)
                AssetDatabase.CreateAsset(texture, path);
            EditorUtility.SetDirty(texture);
            return texture;
        }

        /// <summary>Additive light (URP Particles/Unlit): what is behind it shows through, brighter.</summary>
        static Material Additive(string name, Texture texture, Color color)
        {
            string path = $"{k_BeamDir}/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.One);
            material.SetInt("_ZWrite", 0);
            material.SetFloat("_Cull", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
