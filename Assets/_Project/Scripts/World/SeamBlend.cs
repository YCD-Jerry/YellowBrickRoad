using System;
using System.Collections.Generic;
using UnityEngine;

namespace YBR.WorldMap
{
    /// <summary>
    /// One blend across each seam of the big map (the user, 2026-10-30: 「每一章之间都有一点明显的拼接，尤其是第二第三章
    /// 之间草地颜色都不一样」): within <see cref="Band"/> metres either side of a seam, the ground's colour, the grass
    /// roots' colour, the fog and the sky light go from the chapter before to the chapter after by the same weight of
    /// world z, half and half on the seam itself. The ground strips (<see cref="GroundTint"/>) and the atmosphere
    /// (<see cref="WorldAtmosphere"/>) read it here; the grass shader reads the same thing from shader globals.
    /// </summary>
    public static class SeamBlend
    {
        /// <summary>Metres either side of a seam over which everything blends.</summary>
        public const float Band = 35f;

        /// <summary>Ground strips are this wide.</summary>
        public const float Strip = 2f;

        static readonly Dictionary<int, Color> s_Ground = new();
        static readonly int k_SeamZ = Shader.PropertyToID("_YBR_SeamZ");
        static readonly int k_Before = Shader.PropertyToID("_YBR_SeamBefore");
        static readonly int k_After = Shader.PropertyToID("_YBR_SeamAfter");
        static readonly int k_Band = Shader.PropertyToID("_YBR_SeamBand");
        static readonly Vector4[] s_Z = new Vector4[4];
        static readonly Vector4[] s_BeforeColors = new Vector4[4];
        static readonly Vector4[] s_AfterColors = new Vector4[4];

        /// <summary>A chapter's ground colour arrived or changed: every strip recolours.</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Ground.Clear();
            Changed = null;
            Push();
        }

        /// <summary>0 well before the seam, 1 well after, ½ on it (smooth at both ends).</summary>
        public static float Weight(float z, float seamZ) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(seamZ - Band, seamZ + Band, z));

        /// <summary>The seam between a chapter and the one after it, in world z (false if there is none).</summary>
        public static bool SeamAfter(int chapter, out float z)
        {
            z = 0f;
            if (!WorldLayout.Has(chapter) || !WorldLayout.Has(chapter + 1))
                return false;
            z = WorldLayout.EntryWorldZ(chapter + 1);
            return true;
        }

        public static void SetGround(int chapter, Color color)
        {
            if (s_Ground.TryGetValue(chapter, out var had) && had == color)
                return;
            s_Ground[chapter] = color;
            Push();
            Changed?.Invoke();
        }

        public static void RemoveGround(int chapter)
        {
            if (!s_Ground.Remove(chapter))
                return;
            Push();
            Changed?.Invoke();
        }

        /// <summary>
        /// The ground colour at world z for a point of this chapter's tile whose own colour is <paramref name="own"/>:
        /// blended with the neighbour's near a seam, once the neighbour's colour is known.
        /// </summary>
        public static Color GroundAt(int chapter, float z, Color own)
        {
            if (SeamAfter(chapter - 1, out float before) && z < before + Band && s_Ground.TryGetValue(chapter - 1, out var previous))
                return Color.Lerp(previous, own, Weight(z, before));
            if (SeamAfter(chapter, out float after) && z > after - Band && s_Ground.TryGetValue(chapter + 1, out var next))
                return Color.Lerp(own, next, Weight(z, after));
            return own;
        }

        /// <summary>The grass shader's copy: each seam's z with the colours either side (an unknown side switches it off).</summary>
        static void Push()
        {
            int s = 0;
            for (int n = WorldLayout.First; n < WorldLayout.Last && s < 4; n++, s++)
            {
                bool on = SeamAfter(n, out float z) & s_Ground.TryGetValue(n, out var a) & s_Ground.TryGetValue(n + 1, out var b);
                s_Z[s] = new Vector4(on ? z : 1e7f, 0f, 0f, 0f);
                s_BeforeColors[s] = on ? (Vector4)a : Vector4.one;
                s_AfterColors[s] = on ? (Vector4)b : Vector4.one;
            }
            for (; s < 4; s++)
                s_Z[s] = new Vector4(1e7f, 0f, 0f, 0f);
            Shader.SetGlobalVectorArray(k_SeamZ, s_Z);
            Shader.SetGlobalVectorArray(k_Before, s_BeforeColors);
            Shader.SetGlobalVectorArray(k_After, s_AfterColors);
            Shader.SetGlobalFloat(k_Band, s_Ground.Count > 0 ? Band : 0f);
        }
    }
}
