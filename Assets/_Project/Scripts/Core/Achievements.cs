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
            /// <summary>The chapter a player sees on the page before earning it (G-1); -1 if unset.</summary>
            public readonly int Chapter;

            public Entry(string id, int chapter = -1)
            {
                Id = id;
                Chapter = chapter;
                NameKey = "ach_" + id;
                LineKey = "ach_" + id + "_line";
            }
        }

        public static readonly Entry[] All =
        {
            new("toto_waits", 0),      // Prologue: held on to the stick, not throwing it, until Toto barked and barked (Ch0Director.WaitToThrow)
            new("door_dog", 1),        // Chapter 1: locked the door with Toto still inside
            new("draw_water", 2),      // Chapter 2's well: drew a pail of water for the bag (WellDraw)
            new("area_ahead", 2),      // Chapter 2: walked the wrong road to its end ("Let's explore the area ahead of us later!")
            new("oil_spare", 3),       // Chapter 3: oiled the Tin Woodman once more, when he was already free
            new("kalidah_dare", 4),    // Chapter 4: stood still and stared a Kalidah in the face, and was knocked flat ("Asking for It")
            new("kalidah_caught", 4),  // Chapter 4: never chopped the tree, and a Kalidah came over it (N-55)
            new("poppy_sniff", 5),     // Chapter 5: smelled the big bloom by the bank, and Toto sneezed
            new("green_penny", 6),     // Chapter 6: tried to buy a green lemonade with no green penny, and the child gave her one
            new("shoes_kept", 7),      // The Witch asks for the silver shoes and Dorothy keeps them (N-196, Ch7DirectorWitch)
            new("shoes_given", 7),     // Dorothy gives them, and the Witch strikes her anyway (N-196)
            new("bread_heal", 7),      // The Witch's fight: ate the bread to get better (BattleBag; the fight isn't made yet)
            new("water_witch", 7),     // The Witch's fight: threw the pail she had drawn long before (BattleBag). Named "有备而来" / "Water at the Ready" since N-195; "bread_carried" was dropped then, saves that have it keep it unseen
        };
    }
}
