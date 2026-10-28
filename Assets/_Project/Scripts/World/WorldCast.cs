using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace YBR.WorldMap
{
    /// <summary>
    /// Dorothy's companions on the big map (docs/BIGMAP_DESIGN.md 3.5): one of each, kept in the World scene
    /// so they walk on when the chapter they joined in is unloaded. A chapter's director adopts a companion
    /// the moment he joins; a tile that loads later with its own copy loses the copy, and its director
    /// rebinds to the one already walking (StoryDirector.BindCast). Nothing here runs in a chapter's own scene.
    /// </summary>
    public static class WorldCast
    {
        static readonly Dictionary<CastRole, Transform> s_Members = new();

        /// <summary>Someone joined or a copy was dropped: directors rebind their companion fields.</summary>
        public static event Action Changed;

        /// <summary>Who already walks with Dorothy when a chapter starts (design 3.4).</summary>
        public static IReadOnlyList<CastRole> PartyAt(int chapter) => chapter switch
        {
            <= 2 => new[] { CastRole.Toto },
            3 => new[] { CastRole.Toto, CastRole.Scarecrow },
            4 => new[] { CastRole.Toto, CastRole.Scarecrow, CastRole.TinWoodman },
            _ => new[] { CastRole.Toto, CastRole.Scarecrow, CastRole.TinWoodman, CastRole.Lion },
        };

        public static Transform Get(CastRole role) =>
            s_Members.TryGetValue(role, out var member) && member != null ? member : null;

        public static bool Has(CastRole role) => Get(role) != null;

        public static T Get<T>(CastRole role) where T : Component
        {
            var member = Get(role);
            return member != null ? member.GetComponentInChildren<T>(true) : null;
        }

        /// <summary>A new World: nobody has joined yet.</summary>
        public static void Clear() => s_Members.Clear();

        /// <summary>Someone who lives in the World scene from the start (Toto).</summary>
        public static void Register(CastRole role, Transform member) => s_Members[role] = member;

        /// <summary>
        /// He walks with her from now on: moved out of the chapter's tile into the World scene, and every other
        /// copy of him in loaded tiles dropped. Does nothing outside the World (a chapter's own scene).
        /// </summary>
        public static void Adopt(CastRole role, Transform member)
        {
            if (WorldRig.Instance == null || member == null)
                return;
            if (Get(role) == member)
                return;
            member.SetParent(null, true);
            SceneManager.MoveGameObjectToScene(member.gameObject, WorldRig.Instance.gameObject.scene);
            if (!member.TryGetComponent<CastMember>(out var tag))
                tag = member.gameObject.AddComponent<CastMember>();
            tag.Configure(role);
            s_Members[role] = member;
            foreach (var chunk in ChunkRoot.All)
                DropCopies(chunk, role, member);
            Changed?.Invoke();
        }

        /// <summary>A tile woke: drop its copies of anyone already walking, adopt those the story says walk already.</summary>
        internal static void SettleTile(ChunkRoot chunk)
        {
            var party = PartyAt(WorldStory.Current);
            foreach (var tag in chunk.GetComponentsInChildren<CastMember>(true))
            {
                if (tag == null)
                    continue;
                if (Has(tag.Role))
                    DropCopies(chunk, tag.Role, Get(tag.Role));
                else if (Contains(party, tag.Role) && !WorldStory.IsDone(chunk.Chapter))
                    Adopt(tag.Role, tag.transform);
            }
        }

        static void DropCopies(ChunkRoot chunk, CastRole role, Transform keep)
        {
            if (chunk == null)
                return;
            foreach (var tag in chunk.GetComponentsInChildren<CastMember>(true))
            {
                if (tag == null || tag.Role != role || tag.transform == keep)
                    continue;
                tag.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(tag.gameObject);
            }
        }

        static bool Contains(IReadOnlyList<CastRole> roles, CastRole role)
        {
            foreach (var r in roles)
                if (r == role)
                    return true;
            return false;
        }
    }
}
