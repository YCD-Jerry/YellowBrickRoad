using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace YBR.EditorTools
{
    /// <summary>
    /// Fair-weather clouds for every chapter's sky (ART-136/137: big white cumulus over Oz; the procedural
    /// sky, OzSky.mat, has none and stays as it is). Each cloud is a cluster of flattened spheres, lit white
    /// with a little glow so the shaded underside stays soft. Far out and high up, on the ignored layer: no
    /// collider, no shadows cast or received, never in the NavMesh. Called once by each chapter's builder.
    /// </summary>
    public static class OzClouds
    {
        const string k_MaterialPath = "Assets/_Project/Art/Graybox/Materials/OzCloud.mat";
        const int k_IgnoreRaycast = 2;

        /// <summary>
        /// `count` clouds in a ring `radius` metres round `parent`'s origin (give or take a fifth),
        /// `height` metres up (give or take a quarter). The same seed makes the same sky.
        /// </summary>
        public static Transform Build(Transform parent, int seed, float radius, float height, int count)
        {
            var root = new GameObject("Clouds") { layer = k_IgnoreRaycast }.transform;
            root.SetParent(parent, false);
            var material = CloudMaterial();
            var random = new System.Random(seed);
            float Range(float min, float max) => min + (max - min) * (float)random.NextDouble();

            for (int c = 0; c < count; c++)
            {
                float angle = (c + Range(-0.35f, 0.35f)) / count * Mathf.PI * 2f;
                float distance = radius * Range(0.8f, 1.2f);
                var cloud = new GameObject("Cloud") { layer = k_IgnoreRaycast }.transform;
                cloud.SetParent(root, false);
                cloud.SetLocalPositionAndRotation(new Vector3(Mathf.Cos(angle) * distance, height * Range(0.75f, 1.25f), Mathf.Sin(angle) * distance),
                    Quaternion.Euler(0f, Range(0f, 360f), 0f));
                float size = Range(34f, 56f);
                // A flat-bottomed heap (cumulus): a long low base and rounder puffs piled on top, tallest in the middle.
                int puffs = random.Next(9, 14);
                for (int p = 0; p < puffs; p++)
                {
                    float along = Range(-0.55f, 0.55f) * size;
                    float across = Range(-0.2f, 0.2f) * size;
                    float bulk = size * Range(0.35f, 0.6f) * (1f - 0.5f * Mathf.Abs(along) / size);
                    var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    puff.name = "Puff";
                    Object.DestroyImmediate(puff.GetComponent<Collider>());
                    puff.layer = k_IgnoreRaycast;
                    puff.transform.SetParent(cloud, false);
                    float middle = 1f - Mathf.Abs(along) / (0.55f * size);
                    puff.transform.localPosition = new Vector3(along, bulk * 0.25f + Range(0f, 0.35f) * size * middle * middle, across);
                    puff.transform.localScale = new Vector3(bulk * 1.3f, bulk * 0.7f, bulk);
                    var renderer = puff.GetComponent<Renderer>();
                    renderer.sharedMaterial = material;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }
            }
            return root;
        }

        static Material CloudMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(k_MaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, k_MaterialPath);
            }
            material.SetColor("_BaseColor", new Color(0.97f, 0.97f, 0.99f));
            material.SetFloat("_Smoothness", 0f);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.SetColor("_EmissionColor", new Color(0.42f, 0.44f, 0.5f));      // the shaded side stays light
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
