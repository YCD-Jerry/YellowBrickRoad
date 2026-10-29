using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YBR.EditorTools
{
    /// <summary>
    /// How a brick road meets a round brick plaza, the same way everywhere (the user, 2026-10-30: Chapter 2's old
    /// road meets its fork plaza right; "use the same way to fix every such place"). The road does not stop at the
    /// rim: it runs on under the plaza a little way, and the plaza is laid a little higher than the road's highest
    /// brick (its kerbs), so the plaza's outermost ring sits on the road's end. From above it is brick to brick with
    /// nothing between; from the side, the rim is one course of bricks standing a finger's width proud. Where a road
    /// stops at the rim instead, any curve or slant leaves a wedge of grass, and kerbs poke up through a plaza laid
    /// lower than them; both happened at Chapter 1's fork and on Chapter 2's main road.
    /// </summary>
    public static class PlazaJoin
    {
        /// <summary>How far a road runs on under the plaza past its rim (m).</summary>
        public const float Tuck = 0.35f;

        /// <summary>
        /// How far the road modules' kerbs stand above their bricks (m; SourceArt/blender/build/road_build.py: kerb
        /// bricks are BRICK_HEIGHT + 0.024 tall, centred 0.012 up, so their tops are 0.024 above the road's).
        /// </summary>
        public const float KerbRise = 0.024f;

        /// <summary>How far the plaza's top stands above the road's kerbs (m).</summary>
        public const float Clearance = 0.008f;

        /// <summary>The lift for a plaza that roads laid at `roadLift` run under: just above their kerbs.</summary>
        public static float PlazaLift(float roadLift) => roadLift + KerbRise + Clearance;

        /// <summary>
        /// A copy of a flat plaza mesh laid on the ground's own slope: every vertex raised or lowered by how far the
        /// ground under it differs from the ground at the plaza's centre (Chapter 2, 2026-10-30: the ground fell 4 cm
        /// one side and rose 4 cm the other; the flat disc floated over the grass on one side and the road cut a line
        /// across it on the other). `placed` is the plaza's transform, already where it goes; `groundAt` gives the
        /// ground's height at a world x, z. Plazas built brick by brick on the ground (Chapter 1's) already are.
        /// </summary>
        public static Mesh LaidOnGround(Mesh flat, Transform placed, System.Func<float, float, float> groundAt)
        {
            var laid = Object.Instantiate(flat);
            laid.name = flat.name + "_Laid";
            float centre = groundAt(placed.position.x, placed.position.z);
            var vertices = laid.vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                var world = placed.TransformPoint(vertices[i]);
                vertices[i].y += (groundAt(world.x, world.z) - centre) / Mathf.Max(0.0001f, placed.lossyScale.y);
            }
            laid.vertices = vertices;
            laid.RecalculateBounds();
            return laid;
        }

        /// <summary>
        /// The part of `line` from `Tuck` inside the plaza's rim on (the plaza at `centre`, `radius` across): its first
        /// point is exactly where the line crosses that inner circle, so every road runs the same way under the rim.
        /// Empty if the line never leaves the plaza.
        /// </summary>
        public static Vector2[] RoadFrom(Vector2[] line, Vector2 centre, float radius)
        {
            float start = Mathf.Max(0f, radius - Tuck);
            int first = System.Array.FindIndex(line, p => Vector2.Distance(p, centre) > start);
            if (first < 0)
                return System.Array.Empty<Vector2>();
            var road = new List<Vector2>();
            if (first > 0)
            {
                // Where the segment into the first point outside crosses the circle.
                var a = line[first - 1] - centre;
                var d = line[first] - line[first - 1];
                float qa = Vector2.Dot(d, d), qb = 2f * Vector2.Dot(a, d), qc = Vector2.Dot(a, a) - start * start;
                float t = (-qb + Mathf.Sqrt(Mathf.Max(0f, qb * qb - 4f * qa * qc))) / (2f * qa);
                road.Add(line[first - 1] + d * Mathf.Clamp01(t));
            }
            road.AddRange(line.Skip(first));
            return road.ToArray();
        }
    }
}
