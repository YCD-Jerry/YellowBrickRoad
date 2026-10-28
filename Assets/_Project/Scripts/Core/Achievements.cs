namespace YBR.Core
{
    /// <summary>
    /// Every achievement in the game, in the order the achievements page lists them: the id saved by
    /// <see cref="GameSettings.UnlockAchievement"/>, and the UI table keys for its name and the line
    /// under it. Add a row here when a chapter gains one.
    /// </summary>
    public static class Achievements
    {
        public readonly struct Entry
        {
            public readonly string Id;
            public readonly string NameKey;
            public readonly string LineKey;

            public Entry(string id)
            {
                Id = id;
                NameKey = "ach_" + id;
                LineKey = "ach_" + id + "_line";
            }
        }

        public static readonly Entry[] All =
        {
            new("door_dog"),        // Chapter 1: locked the door with Toto still inside
            new("area_ahead"),      // Chapter 2: walked the wrong road to its end ("Let's explore the area ahead of us later!")
            new("kalidah_dare"),    // Chapter 4: stood still and stared a Kalidah in the face, and was knocked flat ("Asking for It")
        };
    }
}
