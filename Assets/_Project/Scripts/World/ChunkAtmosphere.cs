using UnityEngine;
using UnityEngine.Rendering;

namespace YBR.WorldMap
{
    /// <summary>
    /// A chapter's light, fog, sky and grading, copied by TileExport from the chapter's own scene so the World
    /// can put them on when the chapter begins (docs/BIGMAP_DESIGN.md 1.5). The sun's turn is in the chapter's
    /// own coordinates, so a turned tile (Chapter 1) keeps the light it was built with.
    /// </summary>
    public class ChunkAtmosphere : MonoBehaviour
    {
        [Header("Sun")]
        public Quaternion SunRotation = Quaternion.Euler(50f, -30f, 0f);
        public Color SunColor = Color.white;
        public float SunIntensity = 1f;
        public float ShadowStrength = 1f;

        [Header("Ambient")]
        public AmbientMode AmbientMode = AmbientMode.Flat;
        public Color AmbientLight = Color.gray;
        public Color AmbientSky = Color.gray;
        public Color AmbientEquator = Color.gray;
        public Color AmbientGround = Color.gray;
        public float AmbientIntensity = 1f;

        [Header("Fog")]
        public bool Fog = true;
        public FogMode FogMode = FogMode.Exponential;
        public Color FogColor = Color.gray;
        public float FogDensity = 0.006f;
        public float FogStart = 0f;
        public float FogEnd = 300f;

        [Header("Sky and grading")]
        public Material Skybox;
        public CameraClearFlags ClearFlags = CameraClearFlags.Skybox;
        public Color Background = new(0.62f, 0.78f, 0.95f);
        public VolumeProfile Profile;
    }
}
