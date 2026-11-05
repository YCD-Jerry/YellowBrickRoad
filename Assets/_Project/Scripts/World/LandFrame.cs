using System;
using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Where a chapter's piece of land meets its neighbours on the big map (docs/BIGMAP_DESIGN.md 1.4), in the
    /// chapter's own coordinates: the hills fade to flat ground over the last <see cref="Band"/> metres before
    /// each seam, so two chapters' grounds, roads and grass meet at height 0. The default frame has no seams
    /// and changes nothing (every chapter's own scene is built with it).
    /// </summary>
    [Serializable]
    public struct LandFrame : IEquatable<LandFrame>
    {
        public bool HasSouth;
        public float South;
        public bool HasNorth;
        public float North;
        public float Band;
        /// <summary>The north seam's own band, when it isn't Band (0: Band).</summary>
        public float BandNorth;

        public static readonly LandFrame None = default;

        public bool IsNone => !HasSouth && !HasNorth;

        /// <summary>How much of the hills is left at z: 1 inside the chapter, falling to 0 on a seam and beyond it.</summary>
        public float HillScale(float z)
        {
            float k = 1f;
            if (HasSouth)
                k *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(South, South + Band, z));
            if (HasNorth)
                k *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(North, North - (BandNorth > 0f ? BandNorth : Band), z));
            return k;
        }

        /// <summary>How much of the hills the north seam alone leaves at z.</summary>
        public float NorthScale(float z) =>
            HasNorth ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(North, North - (BandNorth > 0f ? BandNorth : Band), z)) : 1f;

        /// <summary>Whether z lies between the seams (a margin past them counts as outside).</summary>
        public bool Contains(float z, float margin = 0f) =>
            (!HasSouth || z >= South + margin) && (!HasNorth || z <= North - margin);

        public bool Equals(LandFrame other) =>
            HasSouth == other.HasSouth && HasNorth == other.HasNorth && South == other.South && North == other.North && BandNorth == other.BandNorth && Band == other.Band;

        public override bool Equals(object obj) => obj is LandFrame other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(HasSouth, South, HasNorth, North, Band, BandNorth);
    }
}
