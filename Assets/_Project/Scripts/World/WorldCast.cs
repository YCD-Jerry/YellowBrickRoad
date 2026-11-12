using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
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
        public const string TinAxeMaterial = "Assets/_Project/Art/Graybox/Materials/Ch3_TinAxeTripo.mat";
        public const string TinAxeModel = "Assets/_Project/Art/Props/SM_TinAxe.fbx";
        static AsyncOperationHandle<Material> s_TinAxeMaterial;
        static AsyncOperationHandle<GameObject> s_TinAxeModel;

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
        public static void Clear()
        {
            s_Members.Clear();
            if (s_TinAxeMaterial.IsValid())
                Addressables.Release(s_TinAxeMaterial);
            if (s_TinAxeModel.IsValid())
                Addressables.Release(s_TinAxeModel);
            s_TinAxeMaterial = default;
            s_TinAxeModel = default;
        }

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
            // He survives the tile that loaded him. Keep the axe's small asset pack alive with him.
            if (role == CastRole.TinWoodman && Application.platform == RuntimePlatform.WebGLPlayer &&
                !Application.CanStreamedLevelBeLoaded(WorldLayout.WorldScene) && !s_TinAxeMaterial.IsValid())
            {
                s_TinAxeMaterial = Addressables.LoadAssetAsync<Material>(TinAxeMaterial);
                s_TinAxeModel = Addressables.LoadAssetAsync<GameObject>(TinAxeModel);
            }
            member.SetParent(null, true);
            // A copy SettleTile put away for a later chapter (N-288) is the one who walks now.
            member.gameObject.SetActive(true);
            SceneManager.MoveGameObjectToScene(member.gameObject, WorldRig.Instance.gameObject.scene);
            if (!member.TryGetComponent<CastMember>(out var tag))
                tag = member.gameObject.AddComponent<CastMember>();
            tag.Configure(role);
            s_Members[role] = member;
            foreach (var chunk in ChunkRoot.All)
                DropCopies(chunk, role, member);
            Changed?.Invoke();
        }

        /// <summary>What becomes of a tile's copy of a companion when the tile wakes or the story jumps (SettleTile).</summary>
        public enum CopyFate
        {
            /// <summary>He is the tile's own and has not joined yet (on his pole, rusted, in the trees): he stays.</summary>
            Keep,
            /// <summary>Someone already walks as him: the copy goes.</summary>
            Drop,
            /// <summary>The story says he walks already and this tile's chapter isn't over: this copy is the one.</summary>
            Adopt,
            /// <summary>A later chapter's copy of someone who joins before then: put away until he joins or the story skips to it (N-288).</summary>
            Hide,
        }

        /// <summary>
        /// The rule SettleTile follows, alone so it can be tested. `tile` is the copy's tile's chapter, `current` the story's,
        /// `walking` whether someone already walks as him, `tileDone` whether the copy's chapter is over.
        /// </summary>
        public static CopyFate FateOf(CastRole role, int tile, int current, bool walking, bool tileDone)
        {
            if (walking)
                return CopyFate.Drop;
            if (Contains(PartyAt(current), role) && !tileDone)
                return CopyFate.Adopt;
            // The Lion in Chapter 5's tile while Chapter 4 is still on, the Scarecrow in Chapter 3's during Chapters 1 and 2:
            // they stood on the road ahead of her as a second one (N-288, the user, 2026-11-10).
            if (tile > current && Contains(PartyAt(tile), role))
                return CopyFate.Hide;
            return CopyFate.Keep;
        }

        /// <summary>A tile woke: drop its copies of anyone already walking, adopt those the story says walk already, put away later chapters' copies of those not yet joined.</summary>
        internal static void SettleTile(ChunkRoot chunk)
        {
            foreach (var tag in chunk.GetComponentsInChildren<CastMember>(true))
            {
                if (tag == null)
                    continue;
                switch (FateOf(tag.Role, chunk.Chapter, WorldStory.Current, Has(tag.Role), WorldStory.IsDone(chunk.Chapter)))
                {
                    case CopyFate.Drop:
                        DropCopies(chunk, tag.Role, Get(tag.Role));
                        break;
                    case CopyFate.Adopt:
                        Adopt(tag.Role, tag.transform);
                        break;
                    case CopyFate.Hide:
                        tag.gameObject.SetActive(false);
                        break;
                }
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
