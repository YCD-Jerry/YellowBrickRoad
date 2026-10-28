using System.Collections.Generic;
using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// The lie of the land in Chapter 1's Munchkin meadow: gentle rolling hills, flat round the farmhouse
    /// and the Munchkin's house, with a sunken channel for the brook. Plain math, so the scene builder
    /// (ground mesh, where plants stand) and the roads (bent onto it at load) agree to the centimetre.
    /// </summary>
    public static class OzLand
    {
        /// <summary>Where the brook bends, north to south-east (x, z).</summary>
        public static readonly Vector2[] BrookBends =
        {
            new(10f, 34f), new(13f, 18f), new(11f, 4f), new(15f, -6f), new(24f, -12f), new(36f, -16f), new(52f, -19f),
        };

        // A real cut in the meadow (the user, 2026-10-27: "it should be sunken, I should step into water"):
        // a flat bed under the stream, banks rising over the last metres to the meadow.
        const float k_BrookDepth = 0.65f;
        const float k_BrookBed = 0.5f;
        const float k_BrookBank = 2.2f;

        /// <summary>How far the water stands above the brook's bed (m); about a child's shin.</summary>
        public const float BrookWater = 0.3f;

        static Vector2[] s_Brook;
        static Rect s_BrookBox;

        /// <summary>The brook's course, smoothed and sampled every couple of metres.</summary>
        public static Vector2[] Brook
        {
            get
            {
                if (s_Brook == null)
                {
                    var points = new List<Vector2>();
                    foreach (var p in CatmullRom(BrookBends, 2f))
                        points.Add(p);
                    s_Brook = points.ToArray();
                    var min = s_Brook[0];
                    var max = s_Brook[0];
                    foreach (var p in s_Brook)
                    {
                        min = Vector2.Min(min, p);
                        max = Vector2.Max(max, p);
                    }
                    s_BrookBox = Rect.MinMaxRect(min.x - k_BrookBank, min.y - k_BrookBank, max.x + k_BrookBank, max.y + k_BrookBank);
                }
                return s_Brook;
            }
        }

        /// <summary>Ground height at (x, z), in the land frame being built (none: the chapter's own scene).</summary>
        public static float Height(float x, float z) => Height(x, z, Frame);

        /// <summary>Ground height at (x, z) in a chapter's frame on the big map: the hills flatten towards its seams.</summary>
        public static float Height(float x, float z, in LandFrame frame) =>
            (frame.IsNone ? Hills(x, z) : Hills(x, z) * frame.HillScale(z)) - BrookDip(x, z);

        /// <summary>
        /// The land frame the builders are working in: none for a chapter's own scene, a tile's while TileExport
        /// builds it (docs/BIGMAP_DESIGN.md 1.4). At run time the roads and grass pass their tile's frame instead.
        /// </summary>
        public static LandFrame Frame { get; private set; }

        /// <summary>Build in `frame` until the result is disposed.</summary>
        public static System.IDisposable UseFrame(LandFrame frame) => new FrameScope(frame);

        sealed class FrameScope : System.IDisposable
        {
            readonly LandFrame m_Before;
            public FrameScope(LandFrame frame)
            {
                m_Before = Frame;
                Frame = frame;
            }
            public void Dispose() => Frame = m_Before;
        }

        /// <summary>
        /// The ground mesh is Height sampled on a grid of 1 m squares from west to east and south to north (the
        /// house at the origin). It reaches far south, where the yellow brick road runs on through the Munchkins'
        /// farms (the user, 2026-10-27: the road two or three times longer, with fields round it as in ART-120c).
        /// </summary>
        public const int GroundWest = -70, GroundEast = 70, GroundSouth = -190, GroundNorth = 60;

        /// <summary>The farms along the yellow brick road south of the meadow (x, z): a round house in a flat yard each.</summary>
        public static readonly Vector2[] FarmYards =
        {
            new(-8f, -68f), new(19.5f, -86f), new(-8f, -100f), new(18.5f, -118f), new(-7.5f, -136f), new(14.5f, -152f),
        };

        static float[] s_Grid;
        static readonly Dictionary<LandFrame, float[]> s_FrameGrids = new();

        /// <summary>
        /// The ground mesh's own surface at (x, z): Height at the grid's corners, cut into the mesh's
        /// triangles. What stands on the ground (the roads above all) sits on this, not on Height, or it
        /// sinks into the mesh wherever the land dips between two grid lines.
        /// </summary>
        public static float GroundHeight(float x, float z) => GroundHeight(x, z, Frame);

        /// <summary>The ground mesh's surface at (x, z) in a chapter's frame on the big map (see Height).</summary>
        public static float GroundHeight(float x, float z, in LandFrame frame)
        {
            if (x < GroundWest || z < GroundSouth || x >= GroundEast || z >= GroundNorth)
                return Height(x, z, frame);
            const int row = GroundEast - GroundWest + 1;
            const int rows = GroundNorth - GroundSouth + 1;
            float[] grid;
            if (frame.IsNone)
            {
                if (s_Grid == null)
                    s_Grid = SampleGrid(frame, row, rows);
                grid = s_Grid;
            }
            else if (!s_FrameGrids.TryGetValue(frame, out grid))
            {
                grid = SampleGrid(frame, row, rows);
                s_FrameGrids[frame] = grid;
            }
            float gx = x - GroundWest, gz = z - GroundSouth;
            int ci = (int)gx, cj = (int)gz;
            float fx = gx - ci, fz = gz - cj;
            int a = cj * row + ci;
            float h00 = grid[a], h10 = grid[a + 1], h01 = grid[a + row], h11 = grid[a + row + 1];
            // Each square is split corner (i+1, j) to corner (i, j+1), as the mesh's triangles are.
            return fx + fz <= 1f
                ? h00 + fx * (h10 - h00) + fz * (h01 - h00)
                : h11 + (1f - fx) * (h01 - h11) + (1f - fz) * (h10 - h11);
        }

        static float[] SampleGrid(in LandFrame frame, int row, int rows)
        {
            var grid = new float[row * rows];
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < row; i++)
                    grid[j * row + i] = Height(GroundWest + i, GroundSouth + j, frame);
            return grid;
        }

        /// <summary>The hills alone, before the brook's channel is cut.</summary>
        public static float Hills(float x, float z)
        {
            float h = 1.5f * Mathf.Sin(0.085f * x + 0.7f) * Mathf.Cos(0.07f * z - 0.4f)
                + 0.9f * Mathf.Sin(0.12f * (x + z) + 1.3f)
                + 0.45f * Mathf.Sin(0.21f * x - 0.17f * z + 2.1f)
                + 0.25f * Mathf.Sin(0.33f * z + 0.09f * x);
            // Flat yards: round the farmhouse (and the paths' fork), and round the Munchkin's house.
            float house = Mathf.Sqrt(x * x + z * z);
            float munchkin = Vector2.Distance(new Vector2(x, z), new Vector2(-24f, 22f));
            float plaza = Vector2.Distance(new Vector2(x, z), new Vector2(0f, -11f));
            float farms = 1f;
            foreach (var yard in FarmYards)
                farms *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.5f, 10f, Vector2.Distance(new Vector2(x, z), yard)));
            return h * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(12f, 24f, house))
                * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3f, 6f, plaza))
                * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.5f, 11f, munchkin))
                * farms;
        }

        /// <summary>How far the brook's channel lowers the ground at (x, z).</summary>
        public static float BrookDip(float x, float z)
        {
            var brook = Brook;
            var p = new Vector2(x, z);
            if (!s_BrookBox.Contains(p))
                return 0f;
            float distance = DistanceToPolyline(p, brook, out _);
            if (distance >= k_BrookBank)
                return 0f;
            return k_BrookDepth * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_BrookBed, k_BrookBank, distance)));
        }

        /// <summary>Planar distance from p to a polyline, and the arc length of the nearest point on it.</summary>
        public static float DistanceToPolyline(Vector2 p, IReadOnlyList<Vector2> line, out float along)
        {
            float best = float.MaxValue;
            along = 0f;
            float run = 0f;
            for (int i = 0; i + 1 < line.Count; i++)
            {
                var a = line[i];
                var ab = line[i + 1] - a;
                float length = ab.magnitude;
                float t = length > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / (length * length)) : 0f;
                float d = Vector2.Distance(p, a + ab * t);
                if (d < best)
                {
                    best = d;
                    along = run + t * length;
                }
                run += length;
            }
            return best;
        }

        /// <summary>A Catmull-Rom curve through the points, sampled about every `spacing` metres.</summary>
        public static IEnumerable<Vector2> CatmullRom(IReadOnlyList<Vector2> points, float spacing)
        {
            for (int i = 0; i + 1 < points.Count; i++)
            {
                var p0 = points[Mathf.Max(i - 1, 0)];
                var p1 = points[i];
                var p2 = points[i + 1];
                var p3 = points[Mathf.Min(i + 2, points.Count - 1)];
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(p1, p2) / spacing));
                for (int s = 0; s < steps; s++)
                {
                    float t = (float)s / steps;
                    float t2 = t * t;
                    float t3 = t2 * t;
                    yield return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
                }
            }
            yield return points[points.Count - 1];
        }
    }
}
