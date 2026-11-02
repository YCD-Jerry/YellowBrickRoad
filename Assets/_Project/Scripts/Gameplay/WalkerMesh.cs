using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace YBR.Gameplay
{
    /// <summary>
    /// The NavMesh the people walk on (the user, 2026-11-02: the Scarecrow's legs went through a piece of wood). Every
    /// chapter baked one mesh for Toto's type, radius 0.2 and height 0.5, so a man 0.3 wide could put his centre 0.2 m
    /// from a post and walk under anything over 0.5 m. Toto keeps that mesh; everyone else gets this one from the same
    /// colliders. Both are baked on load, so scenes need no rebuild for it.
    /// </summary>
    public static class WalkerMesh
    {
        /// <summary>The agent type in ProjectSettings/NavMeshAreas.asset (NavAgents.Walker adds it).</summary>
        public const int k_TypeId = 7002;

        /// <summary>The widest body but the Lion's (the Tin Woodman 0.32), with a little for swinging arms.</summary>
        public const float k_Radius = 0.36f;

        /// <summary>True when the project has the type.</summary>
        public static bool Exists => NavMesh.GetSettingsByID(k_TypeId).agentTypeID == k_TypeId;

        /// <summary>A surface like `surface` for the walkers, on the same object; null if the type is missing.</summary>
        public static NavMeshSurface AddSurface(NavMeshSurface surface)
        {
            if (!Exists)
                return null;
            var walkers = surface.gameObject.AddComponent<NavMeshSurface>();
            walkers.agentTypeID = k_TypeId;
            walkers.collectObjects = surface.collectObjects;
            walkers.useGeometry = surface.useGeometry;
            walkers.layerMask = surface.layerMask;
            walkers.defaultArea = surface.defaultArea;
            walkers.center = surface.center;
            walkers.size = surface.size;
            walkers.ignoreNavMeshAgent = surface.ignoreNavMeshAgent;
            walkers.ignoreNavMeshObstacle = surface.ignoreNavMeshObstacle;
            return walkers;
        }

        /// <summary>A seam's link for the walkers as well (they would otherwise never cross it on foot).</summary>
        public static void AddLink(NavMeshLink link)
        {
            if (!Exists || link.agentTypeID == k_TypeId)
                return;
            foreach (var other in link.GetComponents<NavMeshLink>())
                if (other.agentTypeID == k_TypeId)
                    return;
            var copy = link.gameObject.AddComponent<NavMeshLink>();
            copy.agentTypeID = k_TypeId;
            copy.startPoint = link.startPoint;
            copy.endPoint = link.endPoint;
            copy.width = link.width;
            copy.bidirectional = link.bidirectional;
        }
    }
}
