using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using YBR.Gameplay;
using YBR.Narrative;

namespace YBR.EditorTools
{
    /// <summary>
    /// Chapter 7's graybox castle, the Monkeys, the rock and the tree, for the 建模 session and Tripo to replace (docs/chapters/ch7_assets.md).
    /// Colliders: walls, gate, towers, kitchen walls and roof, stove, hearth, table, cupboard, cage, well, pillars, pail, rock and tree trunk solid. The Witch, the Monkeys and the Winkies solid (capsule, kinematic, ignored layer). Bedroll, broom, pot, loaf, clothes, straw, puddle, beam and bar not solid.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        static GameObject Ch7Solid(string name, Transform parent, Vector3 at, Vector3 size, string material) => Box(name, parent, at + Vector3.up * size.y * 0.5f, size, material);

        static GameObject Ch7Wall(string name, Transform parent, Vector3 at, Vector3 size, string material = "Ch7_Stone")
        {
            var wall = Ch7Solid(name, parent, at, size, material);
            wall.layer = k_HouseLayer;      // the camera stays this side of it
            return wall;
        }

        static GameObject Ch7Prop(string name, Transform parent, Vector3 at, Vector3 size, string material)
        {
            var prop = Box(name, parent, at + Vector3.up * size.y * 0.5f, size, material, false);
            prop.layer = k_IgnoreRaycastLayer;
            return prop;
        }

        static GameObject Ch7Air(string name, Transform parent, Vector3 at, string clip, bool active)
        {
            var voice = new GameObject(name);
            voice.transform.SetParent(parent);
            voice.transform.position = at;
            var source = voice.AddComponent<AudioSource>();
            source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioArt.Ch7Folder}/{clip}.ogg");
            if (source.clip == null)
                throw new System.Exception($"Chapter 7: no {clip}");
            source.loop = true;
            source.playOnAwake = true;      // it comes and goes with the time of day: playing again each time it wakes
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 26f;
            source.maxDistance = 60f;
            source.dopplerLevel = 0f;
            voice.AddComponent<YBR.Audio.AmbientLoop>().Configure(0.8f);
            voice.SetActive(active);
            return voice;
        }

        static void BuildCh7Castle(Ch7Director director, Transform parent, CameraLookDriver look, Transform player)
        {
            // The castle's air and the night yard, heard from the castle only (AMB-70, AMB-71).
            var yardMiddle = new Vector3(-205f, 3f, 0f);
            Set(director, "m_CastleAir", Ch7Air("CastleAir", parent, yardMiddle, "AMB-70_castle_a", true));
            Set(director, "m_NightAir", Ch7Air("NightAir", parent, yardMiddle, "AMB-71_night_yard_a", false));
            Mat("Ch7_Stone", new Color(0.38f, 0.35f, 0.33f));
            Mat("Ch7_StoneDark", new Color(0.22f, 0.2f, 0.2f));
            Mat("Ch7_Floor", new Color(0.46f, 0.42f, 0.34f));
            Mat("Ch7_Wood", new Color(0.4f, 0.28f, 0.17f));
            Mat("Ch7_Iron", new Color(0.15f, 0.15f, 0.17f));
            Mat("Ch7_Bread", new Color(0.72f, 0.5f, 0.24f));
            Mat("Ch7_Black", new Color(0.05f, 0.05f, 0.06f));
            Mat("Ch7_Pale", new Color(0.78f, 0.74f, 0.66f));
            Mat("Ch7_Monkey", new Color(0.32f, 0.22f, 0.14f));
            Mat("Ch7_MonkeyWing", new Color(0.2f, 0.16f, 0.13f));
            Mat("Ch7_Gold", new Color(0.95f, 0.72f, 0.2f));
            Mat("Ch7_Water", new Color(0.32f, 0.5f, 0.68f));
            Mat("Ch7_Mess", new Color(0.2f, 0.16f, 0.14f));
            Mat("Ch7_Clothes", new Color(0.3f, 0.42f, 0.56f));
            var glow = Mat("Ch7_Glow", new Color(1f, 0.88f, 0.5f));
            glow.EnableKeyword("_EMISSION");
            glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            glow.SetColor("_EmissionColor", new Color(1f, 0.82f, 0.4f) * 3f);
            EditorUtility.SetDirty(glow);

            var castle = new GameObject("WitchCastle").transform;
            castle.SetParent(parent);

            // ---- The yard: x -220 to -190, z -14 to 14; the gate in the east wall stays shut ----
            Box("YardFloor", castle, new Vector3(-205f, 0.01f, 0f), new Vector3(30f, 0.02f, 28f), "Ch7_Floor", false);
            Ch7Wall("WallNorth", castle, new Vector3(-205f, 0f, 14.5f), new Vector3(31f, 7f, 1f));
            Ch7Wall("WallSouth", castle, new Vector3(-205f, 0f, -14.5f), new Vector3(31f, 7f, 1f));
            Ch7Wall("WallWest", castle, new Vector3(-220.5f, 0f, 0f), new Vector3(1f, 7f, 30f));
            Ch7Wall("WallEastN", castle, new Vector3(-189.5f, 0f, 8.25f), new Vector3(1f, 7f, 12.5f));
            Ch7Wall("WallEastS", castle, new Vector3(-189.5f, 0f, -8.25f), new Vector3(1f, 7f, 12.5f));
            Ch7Wall("Gate", castle, new Vector3(-189.5f, 0f, 0f), new Vector3(0.8f, 5f, 4f), "Ch7_Wood");
            Ch7Wall("GateTop", castle, new Vector3(-189.5f, 5f, 0f), new Vector3(1f, 2f, 4f));
            foreach (var (x, z) in new[] { (-189.5f, 14.5f), (-189.5f, -14.5f), (-220.5f, 14.5f), (-220.5f, -14.5f) })
                Ch7Wall("Tower", castle, new Vector3(x, 0f, z), new Vector3(4f, 11f, 4f), "Ch7_StoneDark");

            // ---- The kitchen, against the north wall, with a door in its south side ----
            Ch7Wall("KitchenWest", castle, new Vector3(-212f, 0f, 9.5f), new Vector3(0.4f, 3.2f, 9f));
            Ch7Wall("KitchenEast", castle, new Vector3(-198f, 0f, 9.5f), new Vector3(0.4f, 3.2f, 9f));
            Ch7Wall("KitchenSouthW", castle, new Vector3(-209f, 0f, 5f), new Vector3(6.2f, 3.2f, 0.4f));
            Ch7Wall("KitchenSouthE", castle, new Vector3(-201f, 0f, 5f), new Vector3(6.2f, 3.2f, 0.4f));
            Ch7Wall("KitchenLintel", castle, new Vector3(-205f, 2.5f, 5f), new Vector3(1.8f, 0.7f, 0.4f));
            Ch7Wall("KitchenRoof", castle, new Vector3(-205f, 3.2f, 9.5f), new Vector3(14.4f, 0.3f, 9.4f), "Ch7_StoneDark");
            RoomZone6("KitchenZone", castle, new Vector3(-205f, 1.6f, 9.5f), new Vector3(13.6f, 3.2f, 8.6f), look, 2.6f, 25f);

            var stove = Ch7Solid("Stove", castle, new Vector3(-200f, 0f, 12.6f), new Vector3(1.6f, 0.9f, 1f), "Ch7_Iron");
            var pot = Ch7Prop("Pot", castle, new Vector3(-200f, 0.9f, 12.6f), new Vector3(0.5f, 0.35f, 0.5f), "Ch7_StoneDark");
            var hearth = Ch7Solid("Hearth", castle, new Vector3(-210.6f, 0f, 12.6f), new Vector3(1.8f, 1.5f, 1f), "Ch7_StoneDark");
            var fire = Ch7Prop("Fire", castle, new Vector3(-210.6f, 0.05f, 11.9f), new Vector3(0.7f, 0.35f, 0.4f), "Ch7_Glow");
            var hearthLight = new GameObject("HearthLight").AddComponent<Light>();
            hearthLight.transform.SetParent(castle);
            hearthLight.transform.position = new Vector3(-208.6f, 1.2f, 10.4f);
            hearthLight.type = LightType.Point;
            hearthLight.color = new Color(1f, 0.62f, 0.3f);
            hearthLight.range = 13f;
            hearthLight.intensity = 3f;
            var table = Ch7Solid("Table", castle, new Vector3(-205f, 0f, 10.6f), new Vector3(2.2f, 0.8f, 1f), "Ch7_Wood");
            var bread = Ch7Prop("BreadForLion", castle, new Vector3(-205.5f, 0.8f, 10.6f), new Vector3(0.32f, 0.14f, 0.18f), "Ch7_Bread");
            var loaf = Ch7Prop("LoafToKeep", castle, new Vector3(-204.4f, 0.8f, 10.9f), new Vector3(0.26f, 0.13f, 0.16f), "Ch7_Bread");
            var cupboard = Ch7Solid("Cupboard", castle, new Vector3(-211.2f, 0f, 7f), new Vector3(0.8f, 2f, 1.6f), "Ch7_Wood");
            var broom = Ch7Prop("Broom", castle, new Vector3(-199f, 0f, 6.2f), new Vector3(0.1f, 1.5f, 0.1f), "Ch7_Wood");
            var bed = Ch7Prop("Bedroll", castle, new Vector3(-200.4f, 0f, 8.8f), new Vector3(1.6f, 0.12f, 0.8f), "Ch7_Pale");
            // The pail that always stands by the kitchen door: she is afraid of water, and it is there (the outline).
            Ch7Solid("PailAtDoor", castle, new Vector3(-203.2f, 0f, 4.3f), new Vector3(0.4f, 0.42f, 0.4f), "Ch7_Wood");
            Ch7Prop("PailWater", castle, new Vector3(-203.2f, 0.42f, 4.3f), new Vector3(0.34f, 0.01f, 0.34f), "Ch7_Water");

            // Cover from her eye.
            foreach (var (x, z) in new[] { (-213f, -6f), (-207.5f, -1.5f), (-201f, 1f), (-210f, -11f), (-193f, -8f) })
                Ch7Solid("Pillar", castle, new Vector3(x, 0f, z), new Vector3(0.9f, 4f, 0.9f), "Ch7_Stone");

            // ---- The cage, in the yard, x -203 to -195, z -14 to -7.8 ----
            var cage = new GameObject("Cage").transform;
            cage.SetParent(castle);
            for (int i = 0; i <= 16; i++)
                Ch7Prop("Bar", cage, new Vector3(-203f + i * 0.5f, 0f, -7.8f), new Vector3(0.07f, 3f, 0.07f), "Ch7_Iron");
            for (int i = 0; i <= 12; i++)
            {
                Ch7Prop("Bar", cage, new Vector3(-203f, 0f, -13.8f + i * 0.5f), new Vector3(0.07f, 3f, 0.07f), "Ch7_Iron");
                Ch7Prop("Bar", cage, new Vector3(-195f, 0f, -13.8f + i * 0.5f), new Vector3(0.07f, 3f, 0.07f), "Ch7_Iron");
            }
            Ch7Prop("CageTop", cage, new Vector3(-199f, 3f, -10.8f), new Vector3(8.1f, 0.1f, 6.2f), "Ch7_Iron");
            // One box of air per side of bars, so nobody walks through them; the door is the middle of the front.
            Box("CageSolidW", cage, new Vector3(-203f, 1.5f, -10.8f), new Vector3(0.2f, 3f, 6.2f), null, true, false);
            Box("CageSolidE", cage, new Vector3(-195f, 1.5f, -10.8f), new Vector3(0.2f, 3f, 6.2f), null, true, false);
            Box("CageSolidNW", cage, new Vector3(-201.5f, 1.5f, -7.8f), new Vector3(3f, 3f, 0.2f), null, true, false);
            Box("CageSolidNE", cage, new Vector3(-196.5f, 1.5f, -7.8f), new Vector3(3f, 3f, 0.2f), null, true, false);
            var door = Box("CageDoor", cage, new Vector3(-199f, 1.5f, -7.8f), new Vector3(2f, 3f, 0.25f), "Ch7_Iron");

            // ---- The well in the yard: F in the castle's days draws a pail for the bag (WellDraw); in the fight the director's long way ----
            var well = new GameObject("Well").transform;
            well.SetParent(castle);
            well.position = Ch7Director.k_Well;
            var wellBody = Ch7Solid("WellBody", well, Ch7Director.k_Well, new Vector3(1.5f, 0.9f, 1.5f), "Ch7_Stone");
            Ch7Prop("WellWater", well, Ch7Director.k_Well + Vector3.up * 0.9f, new Vector3(1.1f, 0.01f, 1.1f), "Ch7_Water");
            Ch7Prop("PostL", well, Ch7Director.k_Well + new Vector3(-0.8f, 0.9f, 0f), new Vector3(0.1f, 1.3f, 0.1f), "Ch7_Wood");
            Ch7Prop("PostR", well, Ch7Director.k_Well + new Vector3(0.8f, 0.9f, 0f), new Vector3(0.1f, 1.3f, 0.1f), "Ch7_Wood");
            Ch7Prop("Drum", well, Ch7Director.k_Well + new Vector3(0f, 2.1f, 0f), new Vector3(1.6f, 0.14f, 0.14f), "Ch7_Wood");
            var pail = Ch7Prop("WellPail", well, Ch7Director.k_Well + Vector3.up * 1.15f, new Vector3(0.34f, 0.34f, 0.34f), "Ch7_Wood").transform;
            var pailWater = Ch7Prop("Filled", pail, pail.position + Vector3.up * 0.17f, Vector3.one * 0.8f, "Ch7_Water");
            pailWater.transform.localScale = new Vector3(0.85f, 0.03f, 0.85f);
            pailWater.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            var rope = Ch7Prop("Rope", well, Ch7Director.k_Well + Vector3.up * 1.6f, new Vector3(0.02f, 1f, 0.02f), "Ch7_Wood").transform;
            var drawSpot = Spot("DrawWater", well, Ch7Director.k_Well + Vector3.up, Ch7("ch7_prompt_draw"), 2.4f, wellBody.GetComponent<Renderer>());
            var wellDraw = well.gameObject.AddComponent<WellDraw>();
            wellDraw.Configure(drawSpot, pail, rope, pailWater, new Vector3(0f, 2.1f, 0f), YBR.Core.Loc.Get(YBR.Core.Loc.UI, "bag_full"), YBR.Core.Loc.Get(YBR.Core.Loc.UI, "ach_draw_water"));

            var spots = new GameObject("CastleSpots").transform;
            spots.SetParent(castle);
            Interactable S(string name, Vector3 at, string prompt, float radius, GameObject highlight) =>
                Spot(name, spots, at, Ch7(prompt), radius, highlight != null ? highlight.GetComponent<Renderer>() : null);
            Set(director, "m_ScrubPot", S("ScrubPot", pot.transform.position, "ch7_prompt_scrub", 2.2f, pot));
            Set(director, "m_Sweep", S("Sweep", broom.transform.position, "ch7_prompt_sweep", 2.2f, broom));
            Set(director, "m_FeedFire", S("FeedFire", fire.transform.position, "ch7_prompt_fire", 2.4f, fire));
            Set(director, "m_TakeBread", S("TakeBread", bread.transform.position, "ch7_prompt_bread", 2.2f, bread));
            Set(director, "m_KeepBread", S("KeepBread", loaf.transform.position, "ch7_prompt_keep", 2f, loaf));
            Set(director, "m_LoafKept", loaf);
            Set(director, "m_FeedLion", S("FeedLion", new Vector3(-199f, 1f, -7.4f), "ch7_prompt_feed", 2.6f, null));
            Set(director, "m_Sleep", S("Sleep", bed.transform.position, "ch7_prompt_sleep", 2.2f, bed));
            Set(director, "m_ReleaseLion", S("ReleaseLion", new Vector3(-199f, 1f, -7.4f), "ch7_prompt_release", 2.6f, door));
            Set(director, "m_Cupboard", S("Cupboard", cupboard.transform.position + Vector3.up, "ch7_prompt_cupboard", 2.4f, cupboard));
            Set(director, "m_DrawSpot", drawSpot);
            Set(director, "m_WellDraw", wellDraw);
            Set(director, "m_CageDoor", door);
            Set(director, "m_Hearth", hearthLight);

            var cap = Ch7Prop("GoldenCap", player, Vector3.zero, new Vector3(0.28f, 0.14f, 0.28f), "Ch7_Gold");
            cap.transform.SetLocalPositionAndRotation(new Vector3(0f, 1.5f, 0f), Quaternion.identity);
            Set(director, "m_Cap", cap);
            var kiss = Ch7Prop("KissGlow", player, Vector3.zero, new Vector3(0.05f, 0.05f, 0.015f), "Ch7_Glow");
            kiss.transform.SetLocalPositionAndRotation(new Vector3(0f, 1.27f, 0.09f), Quaternion.identity);
            var kissLight = new GameObject("KissLight").AddComponent<Light>();
            kissLight.transform.SetParent(kiss.transform, false);
            kissLight.type = LightType.Point;
            kissLight.range = 3f;
            kissLight.intensity = 2.5f;
            kissLight.color = new Color(1f, 0.9f, 0.6f);
            Set(director, "m_KissGlow", kiss);

            // ---- The people of the yard ----
            var yardPeople = new List<Transform>();
            foreach (var (x, z, yaw) in new[] { (-214f, 2f, 90f), (-214f, -2f, 90f), (-209f, -9f, 0f), (-192f, 8f, 270f), (-194f, 10.5f, 200f), (-216f, -9f, 60f) })
                yardPeople.Add(Ch7Person("YardWinkie", castle, new Vector3(x, 0f, z), yaw, 1.6f, "Ch7_WinkieCloth", "Ch7_WinkieSkin"));
            SetArray(director, "m_YardWinkies", yardPeople.Cast<Object>().ToArray());

            // ---- The Witch: small, an umbrella, two eyes and only one of them good ----
            var witch = Ch7Person("Witch", castle, new Vector3(-188f, 0f, 3.5f), 90f, 1.2f, "Ch7_Black", "Ch7_Pale");
            var head = witch.Find("Visual/Head");
            // In the head box's own units (it is scaled).
            Slab("GoodEye", head, new Vector3(-0.26f, 0.15f, 0.52f), new Vector3(0.26f, 0.26f, 0.08f), "Ch7_Glow");
            Slab("BlindEye", head, new Vector3(0.26f, 0.15f, 0.52f), new Vector3(0.26f, 0.26f, 0.08f), "Ch7_Pale");
            var umbrella = new GameObject("Umbrella").transform;
            umbrella.SetParent(witch, false);
            umbrella.localPosition = new Vector3(0.26f, 0.72f, 0.1f);
            Slab("Stick", umbrella, new Vector3(0f, 0f, 0.25f), new Vector3(0.04f, 0.04f, 0.8f), "Ch7_Black");
            Slab("Cloth", umbrella, new Vector3(0f, 0f, 0.42f), new Vector3(0.14f, 0.14f, 0.5f), "Ch7_StoneDark");
            foreach (var child in witch.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            Set(director, "m_Witch", witch);

            var bar = Box("BarGlow", castle, new Vector3(-205f, 0.03f, 0f), new Vector3(0.05f, 0.02f, 7f), "Ch7_Glow", false);
            bar.layer = k_IgnoreRaycastLayer;
            bar.SetActive(false);
            var beam = new GameObject("EyeBeam") { layer = k_IgnoreRaycastLayer };
            beam.transform.SetParent(castle);
            var beamBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(beamBox.GetComponent<Collider>());
            beamBox.name = "Light";
            beamBox.layer = k_IgnoreRaycastLayer;
            beamBox.transform.SetParent(beam.transform, false);
            beamBox.transform.localPosition = new Vector3(0f, 0f, 0.5f);       // pivot at the eye, length along +z
            beamBox.GetComponent<Renderer>().sharedMaterial = Mat("Ch7_Glow", Color.white);
            beam.SetActive(false);
            var boss = witch.gameObject.AddComponent<WitchBoss>();
            Set(boss, "m_Bar", bar.transform);
            Set(boss, "m_Beam", beam.transform);
            Set(boss, "m_Umbrella", umbrella);
            Set(director, "m_Boss", boss);
            Set(director, "m_Hearts", castle.gameObject.AddComponent<BattleHearts>());

            var puddle = Box("Puddle", castle, Vector3.zero, Vector3.one, "Ch7_Mess", false);
            puddle.layer = k_IgnoreRaycastLayer;
            puddle.SetActive(false);
            Set(director, "m_Puddle", puddle);
            var witchClothes = Box("WitchClothes", castle, Vector3.zero, new Vector3(0.5f, 0.14f, 0.4f), "Ch7_Black", false);
            witchClothes.layer = k_IgnoreRaycastLayer;
            witchClothes.SetActive(false);
            Set(director, "m_WitchClothes", witchClothes);
            Set(director, "m_PickShoe", S("PickShoe", Vector3.zero, "ch7_prompt_shoe", 2.4f, witchClothes));
            Set(director, "m_SweepOut", S("SweepOut", Vector3.zero, "ch7_prompt_sweep_out", 2.4f, puddle));
            Set(director, "m_Splash", Burst("Splash", castle, Mat("Ch7_Water", Color.white), Color.white, 0.04f, 0.12f, 0.4f, 0.9f, 7f, 1f));

            // ---- The Monkeys: ten and their King. Up in the air they trouble nobody ----
            var flock = new GameObject("Monkeys").transform;
            flock.SetParent(parent);
            Transform Monkey(string name, float height)
            {
                var monkey = Ch7Person(name, flock, new Vector3(-120f, 20f, 0f), 90f, height, "Ch7_Monkey", "Ch7_MonkeyWing");
                Transform legL = monkey.Find("Visual/LegL"), legR = monkey.Find("Visual/LegR");
                Transform Wing(string wingName, float side)
                {
                    var wing = new GameObject(wingName).transform;
                    wing.SetParent(monkey.Find("Visual"), false);
                    wing.localPosition = new Vector3(side * 0.16f * height, 0.72f * height, -0.08f * height);
                    Slab("Feathers", wing, new Vector3(side * 0.42f * height, 0f, 0f), new Vector3(0.84f * height, 0.03f, 0.42f * height), "Ch7_MonkeyWing");
                    return wing;
                }
                monkey.GetComponent<Ch7Stride>().Configure(legL, legR, Wing("WingL", -1f), Wing("WingR", 1f));
                foreach (var child in monkey.GetComponentsInChildren<Transform>())
                    child.gameObject.layer = k_IgnoreRaycastLayer;
                monkey.gameObject.SetActive(false);
                return monkey;
            }
            var monkeys = new List<Transform>();
            for (int i = 0; i < 10; i++)
                monkeys.Add(Monkey($"Monkey{i:00}", 1.25f));
            SetArray(director, "m_Monkeys", monkeys.Cast<Object>().ToArray());
            var king = Monkey("MonkeyKing", 1.5f);
            Slab("Crown", king.Find("Visual/Head"), new Vector3(0f, 0.65f, 0f), new Vector3(0.9f, 0.35f, 0.9f), "Ch7_Gold").layer = k_IgnoreRaycastLayer;
            Set(director, "m_King", king);

            // ---- The rock he was thrown on, the tree the clothes hang in (SM_DeadTree can come in here) ----
            var far = new GameObject("WhereTheyWereThrown").transform;
            far.SetParent(parent);
            Ch7Solid("TheRock", far, Ch7Director.k_RockSide + new Vector3(-2.2f, 0f, -1.6f), new Vector3(3.4f, 1.6f, 2.8f), "Ch7_Rock");
            var tree = new GameObject("TheTree").transform;
            tree.SetParent(far);
            tree.position = Ch7Director.k_TreeAt;
            var trunk = Box("Trunk", tree, Ch7Director.k_TreeAt + Vector3.up * 2.4f, new Vector3(0.7f, 4.8f, 0.7f), "Ch7_Wood");
            var branch = Box("Branch", tree, Ch7Director.k_TreeAt + new Vector3(1.1f, 3.8f, 0f), new Vector3(2.2f, 0.22f, 0.22f), "Ch7_Wood", false);
            branch.transform.rotation = Quaternion.Euler(0f, 0f, 16f);
            Set(director, "m_Tree", tree);
            Set(director, "m_TreeSolid", trunk.GetComponent<Collider>());
            var clothes = Box("Clothes", far, Ch7Director.k_TreeAt + new Vector3(1.4f, 3.1f, 0f), new Vector3(0.55f, 1f, 0.2f), "Ch7_Clothes", false);
            clothes.layer = k_IgnoreRaycastLayer;
            Set(director, "m_Clothes", clothes);
            Set(director, "m_StrawPile", Ch7Prop("StrawPile", far, Ch7Director.k_TreeAt + new Vector3(0.6f, 0f, -1.6f), new Vector3(1.8f, 0.45f, 1.3f), "Ch7_Straw"));
            Set(director, "m_ChopDeadTree", Spot("ChopTree", far, Ch7Director.k_TreeAt + Vector3.up, Ch7("ch7_prompt_chop"), 2.6f, trunk.GetComponent<Renderer>()));
            Set(director, "m_StuffClothes", Spot("StuffClothes", far, Ch7Director.k_TreeAt + Vector3.up, Ch7("ch7_prompt_stuff_clothes"), 2.6f, clothes.GetComponent<Renderer>()));
        }
    }
}
