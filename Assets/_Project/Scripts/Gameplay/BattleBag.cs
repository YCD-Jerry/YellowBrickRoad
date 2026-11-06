using YBR.Core;

namespace YBR.Gameplay
{
    /// <summary>
    /// What the fight with the Witch of the West will call, when it exists (the user, 2026-11-02; docs/chapters/ch7_battle_hooks.md).
    /// The battle isn't made yet, so nothing calls these. Each returns true if the player did have the thing, and takes care of
    /// the bag and the hidden achievement; the fight shows the achievement (UI key "ach_" + the id) when one is newly earned.
    /// </summary>
    public static class BattleBag
    {
        /// <summary>What came of pressing Use on the pail in the bag.</summary>
        public enum WaterUse { Later, TooFar, Thrown }

        /// <summary>
        /// Set by the fight for as long as it runs: says whether the pail goes over her now (N-170: the only way to throw it, nothing on screen says so).
        /// Anywhere else the pail is something for later, and stays in the bag.
        /// </summary>
        public static System.Func<WaterUse> InTheFight { get; set; }

        public static WaterUse UseWater() => InTheFight != null ? InTheFight() : WaterUse.Later;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => InTheFight = null;

        /// <summary>The fight begins: was she carrying bread? (Its achievement, "bread_carried", was dropped in N-195.)</summary>
        public static bool BringsBread(out bool newlyEarned)
        {
            bool has = Bag.Has(Bag.Bread);
            newlyEarned = false;   // "bread_carried" was dropped (N-195); the question stays for whoever asks it
            return has;
        }

        /// <summary>She eats the bread and is healed by the fight's own rule. Unlocks "bread_heal".</summary>
        public static bool EatBread(out bool newlyEarned)
        {
            bool had = Bag.Remove(Bag.Bread);
            newlyEarned = had && GameSettings.UnlockAchievement("bread_heal");
            return had;
        }

        /// <summary>She throws the pail she brought from the well: the fight skips the long way. Unlocks "water_witch".</summary>
        public static bool ThrowWater(out bool newlyEarned)
        {
            bool had = Bag.Remove(Bag.WaterBucket);
            newlyEarned = had && GameSettings.UnlockAchievement("water_witch");
            return had;
        }
    }
}
