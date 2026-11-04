using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using YBR.Gameplay;

namespace YBR.Narrative
{
    /// <summary>
    /// Where everyone stood when a stretch of story began, to go back to when it goes wrong (N-55: "go back" on the death page). Figures are put back by the
    /// way they move: the player's controller by Teleport, an agent by Warp, anything else by its transform. Only ever used under the black: nobody sees them moved.
    /// The chapter resets its own story state; this keeps only places, parents and what was active.
    /// </summary>
    public sealed class RewindPoint
    {
        readonly struct Place
        {
            public readonly Transform Who, Parent;
            public readonly Vector3 Position;
            public readonly Quaternion Rotation;
            public readonly bool Active, AgentOn;

            public Place(Transform who)
            {
                Who = who;
                Parent = who.parent;
                Position = who.position;
                Rotation = who.rotation;
                Active = who.gameObject.activeSelf;
                AgentOn = who.TryGetComponent<NavMeshAgent>(out var agent) && agent.enabled;
            }
        }

        readonly List<Place> m_Places = new();

        public RewindPoint(params Transform[] who)
        {
            foreach (var each in who)
                if (each != null)
                    m_Places.Add(new Place(each));
        }

        public void Restore()
        {
            foreach (var place in m_Places)
            {
                var who = place.Who;
                if (who == null)
                    continue;
                who.gameObject.SetActive(place.Active);
                who.SetParent(place.Parent, true);
                if (who.TryGetComponent<PlayerController>(out var player))
                {
                    player.Teleport(place.Position, place.Rotation);
                    continue;
                }
                bool hasAgent = who.TryGetComponent<NavMeshAgent>(out var agent);
                if (hasAgent)
                    agent.enabled = false;
                who.SetPositionAndRotation(place.Position, place.Rotation);
                if (hasAgent && place.AgentOn)
                {
                    agent.enabled = true;
                    if (agent.isOnNavMesh)
                        agent.Warp(place.Position);
                }
            }
        }
    }
}
