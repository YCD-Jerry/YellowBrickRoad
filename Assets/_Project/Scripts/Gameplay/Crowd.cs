using System.Collections.Generic;
using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Keeps scripted walkers (the story figures, moved by their directors rather than by physics) from
    /// walking through Toto, Dorothy and one another: they bend round anyone in their way, and no step
    /// ever ends inside someone.
    /// </summary>
    public static class Crowd
    {
        /// <summary>How close two people's middles may come.</summary>
        public const float Clearance = 0.6f;

        /// <summary>Where `walker` goes next, moving `step` metres towards `point` round the others.</summary>
        public static Vector3 Step(Transform walker, Vector3 point, float step, IEnumerable<Transform> others)
        {
            var from = walker.position;
            var offset = point - from;
            var flat = new Vector3(offset.x, 0f, offset.z);
            float flatDistance = flat.magnitude;
            if (flatDistance < 0.0001f)
                return Vector3.MoveTowards(from, point, step);
            var heading = flat / flatDistance;

            // Bend round whoever stands ahead, the more the closer they are.
            var steer = heading;
            const float reach = Clearance * 2.5f;
            foreach (var other in others)
            {
                if (!InTheWay(walker, other))
                    continue;
                var away = Flat(from - other.position);
                float distance = away.magnitude;
                if (distance < 0.0001f || distance > reach || Vector3.Dot(heading, away) >= 0f)
                    continue;
                away /= distance;
                var side = Vector3.Cross(Vector3.up, away);
                if (Vector3.Dot(side, heading) < 0f)
                    side = -side;
                float weight = 1f - distance / reach;
                steer += (side * 1.5f + away * 0.5f) * weight;
            }
            var next = from + steer.normalized * Mathf.Min(step, flatDistance);
            next.y = Mathf.MoveTowards(from.y, point.y, Mathf.Abs(offset.y) / flatDistance * step + 0.0001f);

            // Never end up inside anyone.
            foreach (var other in others)
            {
                if (!InTheWay(walker, other))
                    continue;
                var away = Flat(next - other.position);
                float distance = away.magnitude;
                if (distance >= Clearance)
                    continue;
                away = distance > 0.0001f ? away / distance : Vector3.Cross(Vector3.up, heading);
                next += away * (Clearance - distance);
            }
            return next;
        }

        static bool InTheWay(Transform walker, Transform other) =>
            other != null && other != walker && other.gameObject.activeInHierarchy && !other.IsChildOf(walker);

        static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);
    }
}
