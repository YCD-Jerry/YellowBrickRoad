using System.Collections.Generic;
using UnityEngine;
using YBR.Gameplay;

namespace YBR.WorldMap
{
    /// <summary>
    /// Where each chapter lies on the big map (docs/BIGMAP_DESIGN.md 1.2): one table of turns and seam
    /// anchors in each chapter's own coordinates, and the poses chained from it so chapter N's road end
    /// lands on chapter N+1's road start. The builders (land frames, seam roads, tile poses) and the
    /// runtime (streaming, story gates) both read this, so the numbers live only here.
    /// </summary>
    public static class WorldLayout
    {
        public struct Chunk
        {
            public int Chapter;
            /// <summary>Turn about y from the chapter's own coordinates to the world's.</summary>
            public float Yaw;
            /// <summary>Which way the road runs, in the chapter's own coordinates (unit, flat).</summary>
            public Vector2 Travel;
            public bool HasEntry;
            /// <summary>Where the road comes in from the chapter before (own coordinates).</summary>
            public Vector2 Entry;
            public bool HasExit;
            /// <summary>Where the road goes on into the next chapter (own coordinates).</summary>
            public Vector2 Exit;
            /// <summary>Little room between this end of the road and what it comes from: a short straight, and bends kept closer (N-100: Chapter 4's bridge, Chapter 5's river).</summary>
            public bool ShortEntry, ShortExit;
        }

        /// <summary>Metres over which the hills flatten before a seam.</summary>
        public const float SeamBand = 20f;
        /// <summary>The straight the road runs on each side of a seam (twice this, so the curve is exactly straight for one stretch).</summary>
        public const float SeamStraight = 6f;

        /// <summary>
        /// Chapter 5 on the map, joined to Chapter 4 at the river (N-100, docs/BIGMAP_TWO_MAPS.md). Off until its tile exists, with Chapter 4's tile rebuilt to meet it:
        /// this flips Chapter 4's seam and the streamer's two groups together.
        /// </summary>
        public const bool FifthOnMap = false;

        public const int First = 1, Last = FifthOnMap ? 5 : 4;

        /// <summary>The second group of tiles (the user's second map, N-100): from here on the first group's tiles are let go and the seam shuts behind her.</summary>
        public const int SecondGroup = 4;

        /// <summary>Metres over which the hills flatten at a seam that has a story close by (Chapter 4's bridge stands 7 m from it).</summary>
        public const float ShortBand = 7f;

        // Chapter 1 runs south and is turned round; Chapters 2-4 run north and are only moved (their
        // directors compare z). Chapter 5 joins later at Chapter 4's river (design 1.6).
        static readonly Chunk[] k_Chunks =
        {
            new() { Chapter = 1, Yaw = 180f, Travel = new(0f, -1f), HasExit = true, Exit = new(4f, -180f) },
            new() { Chapter = 2, Yaw = 0f, Travel = new(0f, 1f), HasEntry = true, Entry = new(2f, -54f), HasExit = true, Exit = new(3f, 55f) },
            // Chapter 3's ground ends at z 60 (OzLand.GroundNorth), so its seam stands just inside it.
            new() { Chapter = 3, Yaw = 0f, Travel = new(0f, 1f), HasEntry = true, Entry = new(1f, -58f), HasExit = true, Exit = new(0f, 58f) },
            // Chapter 5's z + 47 = Chapter 4's z: the two rivers lie one on the other (ChapterFarViews.k_FieldFromCh4, and the seam's anchors keep it so).
            new() { Chapter = 4, Yaw = 0f, Travel = new(0f, 1f), HasEntry = true, Entry = new(1f, -66f), HasExit = FifthOnMap, Exit = new(0.5f, 30f), ShortExit = true },
            new() { Chapter = 5, Yaw = 0f, Travel = new(0f, 1f), HasEntry = true, Entry = new(0.5f, -17f), ShortEntry = true },
        };

        static Pose[] s_Poses;

        public static bool Has(int chapter) => chapter >= First && chapter <= Last;

        public static Chunk Get(int chapter) => k_Chunks[chapter - First];

        /// <summary>The tile scene's name for a chapter (its piece of the map without player, camera or HUD).</summary>
        public static string TileScene(int chapter) => $"Ch{chapter}_Tile";

        public const string WorldScene = "World";

        /// <summary>Where the World and its tiles live (loaded by path in the editor, by name in a build).</summary>
        public const string Folder = "Assets/_Project/Scenes/World";

        public static string TilePath(int chapter) => $"{Folder}/{TileScene(chapter)}.unity";

        /// <summary>The chapter's land frame: hills flatten towards each seam it has.</summary>
        public static LandFrame Frame(int chapter)
        {
            var c = Get(chapter);
            var frame = new LandFrame { Band = SeamBand };
            // Entry and exit are ends of the road; which is south depends on the way it runs.
            if (c.ShortEntry)
                frame.Band = ShortBand;
            if (c.ShortExit)
                frame.BandNorth = ShortBand;
            void Seam(Vector2 at, bool isStart)
            {
                bool south = (c.Travel.y > 0f) == isStart;
                if (south)
                {
                    frame.HasSouth = true;
                    frame.South = at.y;
                }
                else
                {
                    frame.HasNorth = true;
                    frame.North = at.y;
                }
            }
            if (c.HasEntry)
                Seam(c.Entry, true);
            if (c.HasExit)
                Seam(c.Exit, false);
            return frame;
        }

        /// <summary>The chapter's pose on the map: world = position + rotation * own.</summary>
        public static Pose PoseOf(int chapter)
        {
            if (s_Poses == null)
            {
                s_Poses = new Pose[k_Chunks.Length];
                for (int i = 0; i < k_Chunks.Length; i++)
                {
                    var rotation = Quaternion.Euler(0f, k_Chunks[i].Yaw, 0f);
                    var position = Vector3.zero;
                    if (i > 0)
                    {
                        var before = k_Chunks[i - 1];
                        var joint = s_Poses[i - 1].position + s_Poses[i - 1].rotation * Flat(before.Exit);
                        position = joint - rotation * Flat(k_Chunks[i].Entry);
                    }
                    s_Poses[i] = new Pose(position, rotation);
                }
            }
            return s_Poses[chapter - First];
        }

        /// <summary>The seam's world z where chapter N's road comes in (the route runs north).</summary>
        public static float EntryWorldZ(int chapter)
        {
            var c = Get(chapter);
            if (!c.HasEntry)
                return float.NegativeInfinity;
            var p = PoseOf(chapter);
            return (p.position + p.rotation * Flat(c.Entry)).z;
        }

        /// <summary>The chapter whose stretch of the map holds world z.</summary>
        public static int ChapterAt(float worldZ)
        {
            int chapter = First;
            for (int n = First + 1; n <= Last; n++)
                if (worldZ >= EntryWorldZ(n))
                    chapter = n;
            return chapter;
        }

        /// <summary>
        /// A road's bends with straight ends added at the chapter's seams: bends nearer a seam than twice
        /// the straight are dropped, then the anchor and two points along the road's way, 6 m apart, so the
        /// Catmull-Rom curve runs exactly straight over the last 6 m and the next chapter's road picks it up.
        /// Bends that do not reach a seam (side roads) come back unchanged.
        /// </summary>
        public static Vector2[] SeamRoad(int chapter, IReadOnlyList<Vector2> bends, bool toEntry = true, bool toExit = true)
        {
            var c = Get(chapter);
            // A bend kept just past the straight's far end made a kink (the user, 2026-10-28: "断层", between
            // Chapters 2 and 3). Bends are dropped by how far along the road they lie, not how far away they are,
            // so the curve has at least 6 m to ease into the straight.
            const float clear = 3f * SeamStraight;
            var points = new List<Vector2>(bends);
            if (c.HasEntry && toEntry)
            {
                points.RemoveAll(p => Vector2.Dot(p - c.Entry, c.Travel) < (c.ShortEntry ? k_ShortClear : clear));
                if (c.ShortEntry)
                    points.InsertRange(0, new[] { c.Entry, c.Entry + c.Travel * k_ShortStraight });
                else
                    points.InsertRange(0, new[] { c.Entry, c.Entry + c.Travel * SeamStraight, c.Entry + c.Travel * 2f * SeamStraight });
            }
            if (c.HasExit && toExit)
            {
                points.RemoveAll(p => Vector2.Dot(c.Exit - p, c.Travel) < (c.ShortExit ? k_ShortClear : clear));
                if (c.ShortExit)
                    points.AddRange(new[] { c.Exit - c.Travel * k_ShortStraight, c.Exit });
                else
                    points.AddRange(new[] { c.Exit - c.Travel * 2f * SeamStraight, c.Exit - c.Travel * SeamStraight, c.Exit });
            }
            return points.ToArray();
        }

        const float k_ShortStraight = 3f, k_ShortClear = 5f;

        static Vector3 Flat(Vector2 p) => new(p.x, 0f, p.y);
    }
}
