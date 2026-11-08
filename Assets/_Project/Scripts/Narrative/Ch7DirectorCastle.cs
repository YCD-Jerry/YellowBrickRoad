using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Localization;
using UnityEngine.Playables;
using YBR.Audio;
using YBR.Gameplay;

namespace YBR.Narrative
{
    /// <summary>Chapter 7 from the Winged Monkeys on: the Monkeys, the castle's days and nights, the rescue, the Golden Cap. The fight with the Witch is Ch7DirectorWitch.</summary>
    public partial class Ch7Director
    {
        [Header("The Witch and the Monkeys")]
        [SerializeField] Transform m_Witch;
        [SerializeField] Transform[] m_Monkeys;
        [SerializeField] Transform m_King;
        [SerializeField] GameObject m_KissGlow;
        [Header("Where they were thrown")]
        [SerializeField] GameObject m_Clothes, m_ClothesHung, m_ClothesDown, m_TinWrecked;
        [SerializeField] Renderer[] m_TreeSway;
        [SerializeField] GameObject m_StrawPile;
        [SerializeField] Transform m_Tree;
        [SerializeField] Collider m_TreeSolid;
        [SerializeField] Interactable m_ChopDeadTree;
        [Tooltip("N-277: the hidden emerald in the tree's crown and its glint: it can only be taken once the tree is down (the F test is flat, so standing it would answer from the ground under it).")]
        [SerializeField] Interactable m_TreeEmerald;
        [SerializeField] GameObject m_TreeEmeraldGlint;
        [SerializeField] Interactable m_StuffClothes;
        [Header("The castle")]
        [SerializeField] Interactable m_ScrubPot;
        [SerializeField] Interactable m_Sweep;
        [SerializeField] Interactable m_FeedFire;
        [SerializeField] Interactable m_TakeBread;
        [Tooltip("N-254: the heel of bread on the kitchen table: gone from it once she takes it.")]
        [SerializeField] GameObject m_BreadForLion;
        [SerializeField] Interactable m_KeepBread;
        [SerializeField] GameObject m_LoafKept;
        [SerializeField] Interactable m_FeedLion;
        [SerializeField] Interactable m_Sleep;
        [SerializeField] Interactable m_ReleaseLion;
        [SerializeField] Interactable m_Cupboard;
        [Tooltip("Her sunbonnet or the Golden Cap, one at a time.")]
        [SerializeField] DorothyCap m_Hats;
        [Header("The night sky (N-194): stars and moon, and the sky behind them")]
        [SerializeField] GameObject m_NightSky;
        [SerializeField] Material m_NightSkybox;
        [SerializeField] GameObject m_DayClouds;
        Material m_DaySkybox;
        [Tooltip("The cupboard's doors, north then south: shut as built, they swing open when she finds the Cap.")]
        [SerializeField] Transform[] m_CupboardDoors;
        Quaternion[] m_CupboardShut;
        [SerializeField] WellDraw m_WellDraw;
        [SerializeField] Interactable m_DrawSpot;
        [SerializeField] GameObject m_CageDoor;
        [SerializeField] GameObject m_CageLock;
        [SerializeField] GameObject m_WitchCap;
        [Tooltip("N-238: the pages for the Monkeys coming at the charm and flying them to the Emerald City; empty, N7_Lost stands in.")]
        [SerializeField] Texture2D m_MonkeysComeArt, m_FlyArt;
        [SerializeField] GameObject[] m_Gifts;
        [SerializeField] GameObject m_OldAxe;
        [SerializeField] Transform[] m_YardWinkies;
        [SerializeField] Light m_Hearth;

        static LocalizedString WitchName => L("ch7_spk_witch");
        static LocalizedString KingName => L("ch7_spk_king");
        static LocalizedString WinkieName => L("ch7_spk_winkie");

        Transform TalkBodyOfOthers(string role) => role switch
        {
            "witch" => m_Witch,
            "king" => m_King,
            "winkie" => m_YardWinkies != null && m_YardWinkies.Length > 0 ? m_YardWinkies[0] : null,
            _ => null,
        };

        // ---- Where things are ----

        public static readonly Vector3 k_MonkeyStand = new(-60f, 0f, 0f);
        public static readonly Vector3 k_RockSide = new(-76.5f, 0f, -10.5f);
        // N-237: the tree is in the castle's yard, in the open corner west of the kitchen (it falls west, onto where the maze sinks); the Monkeys fly the
        // Scarecrow here as they fly the Lion.
        public static readonly Vector3 k_TreeAt = new(-217f, 0f, 10f);
        public static readonly Vector3 k_CastleGate = new(-192f, 0f, 0f);
        public static readonly Vector3 k_Cage = new(-199f, 0f, -11f);
        public static readonly Vector3 k_KitchenDoor = new(-205f, 0f, 3.2f);
        public static readonly Vector3 k_Well = new(-194f, 0f, -2f);

        void ArrangeOthers(Stage stage)
        {
            bool castle = stage is Stage.Castle or Stage.Witch or Stage.Rescue or Stage.Home;
            foreach (var spot in new[] { m_ScrubPot, m_Sweep, m_FeedFire, m_TakeBread, m_KeepBread, m_FeedLion, m_Sleep, m_ReleaseLion, m_Cupboard, m_ChopDeadTree, m_StuffClothes, m_DrawSpot })
                if (spot != null)
                    spot.enabled = false;
            if (m_WellDraw != null)
                m_WellDraw.enabled = stage == Stage.Castle;
            foreach (var monkey in m_Monkeys)
                monkey.gameObject.SetActive(false);
            m_King.gameObject.SetActive(false);
            m_KissGlow.SetActive(false);
            m_Hats.Wear(false);
            OpenCupboard(false);
            m_LoafKept.SetActive(stage == Stage.Castle && !Bag.Has(Bag.Bread));
            OpenCage(stage == Stage.Home);
            GiveGifts(stage == Stage.Home);
            m_WitchCap.SetActive(stage == Stage.Monkeys);
            m_Hearth.enabled = castle;
            bool jobsDone = stage != Stage.Castle;
            KitchenLooks(jobsDone, jobsDone, jobsDone);
            foreach (var winkie in m_YardWinkies)
                winkie.gameObject.SetActive(stage is Stage.Castle or Stage.Rescue or Stage.Home);
            m_Witch.gameObject.SetActive(stage is Stage.Wolves or Stage.Crows or Stage.Bees or Stage.Winkies or Stage.Monkeys or Stage.Castle or Stage.Witch);
            m_Witch.localScale = Vector3.one;
            ResetWitchFight();

            // The tree stands until he fells it, and the clothes hang on it from the Monkeys till then.
            bool fallen = stage == Stage.Home;
            m_Tree.localRotation = fallen ? Quaternion.Euler(0f, 0f, 88f) : Quaternion.identity;
            m_TreeSolid.enabled = !fallen;
            TreeStill(fallen);
            TreeEmeraldDown(fallen);
            ClothesDown(false);
            m_TinWrecked.SetActive(false);
            bool thrown = stage is Stage.Castle or Stage.Witch or Stage.Rescue;
            m_Clothes.SetActive(thrown);
            m_StrawPile.SetActive(thrown);

            switch (stage)
            {
                case Stage.Monkeys:
                    Put(m_Player.transform, k_MonkeyStand, Ch7Layout.West);
                    Put(m_Toto.transform, k_MonkeyStand + new Vector3(0.8f, 0f, -1f), Ch7Layout.West);
                    Put(m_Scarecrow, k_MonkeyStand + new Vector3(0.6f, 0f, 2.2f), Ch7Layout.West);
                    Put(m_TinMan, k_MonkeyStand + new Vector3(-2.4f, 0f, -2.6f), Ch7Layout.West);
                    Put(m_Lion, k_MonkeyStand + new Vector3(3f, 0f, -3.4f), Ch7Layout.West);
                    break;
                case Stage.Castle:
                    Put(m_Player.transform, k_CastleGate, Ch7Layout.West);
                    Put(m_Toto.transform, k_CastleGate + new Vector3(0.6f, 0f, -1.1f), Ch7Layout.West);
                    m_Witch.position = OnGround(k_CastleGate + new Vector3(-3.4f, 0f, 0f));
                    m_Witch.rotation = Quaternion.Euler(0f, Ch7Layout.East, 0f);
                    break;
                case Stage.Witch:
                    Put(m_Player.transform, k_KitchenDoor, 180f);
                    Put(m_Toto.transform, k_KitchenDoor + new Vector3(1.4f, 0f, 0.3f), 180f);
                    m_Witch.position = OnGround(k_KitchenDoor + new Vector3(0f, 0f, -3.4f));
                    m_Witch.rotation = Quaternion.identity;
                    break;
                case Stage.Rescue:
                    Put(m_Player.transform, k_KitchenDoor, 180f);
                    Put(m_Toto.transform, k_KitchenDoor + new Vector3(1.4f, 0f, 0.3f), 180f);
                    break;
                case Stage.Home:
                    Put(m_Player.transform, k_KitchenDoor + new Vector3(0f, 0f, 3f), 0f);
                    Put(m_Toto.transform, k_KitchenDoor + new Vector3(1.2f, 0f, 2.6f), 0f);
                    Put(m_Scarecrow, k_KitchenDoor + new Vector3(3f, 0f, -2f), 0f);
                    Put(m_TinMan, k_KitchenDoor + new Vector3(-3f, 0f, -2f), 0f);
                    Put(m_Lion, k_KitchenDoor + new Vector3(0f, 0f, -5f), 0f);
                    break;
            }
            if (stage is Stage.Castle or Stage.Witch or Stage.Rescue)
            {
                // The Monkeys' work as they left it, whichever way the stage was reached.
                BreakTheTin();
                m_Scarecrow.gameObject.SetActive(false);
                CageTheLion();
            }
            else
            {
                m_TinMan.gameObject.SetActive(true);
                MakeWhole(m_TinMan, m_TinFollower);
                MakeWhole(m_Lion, m_LionFollower);
                MakeWhole(m_Scarecrow, m_ScarecrowFollower);
            }
        }

        void MakeWhole(Transform who, CompanionFollower follower)
        {
            who.SetParent(m_Home != null && m_Home.TryGetValue(who, out var home) ? home : who.parent, true);
            if (who.TryGetComponent<NavMeshAgent>(out var agent))
            {
                if (!agent.enabled)
                {
                    agent.enabled = true;
                    if (NavMesh.SamplePosition(who.position, out var hit, 4f, agent.areaMask))
                        agent.Warp(hit.position);
                }
            }
            follower.enabled = true;
            follower.Stay();
            if (who.TryGetComponent<BeastFootPlant>(out var plant))
                plant.enabled = true;
        }

        Dictionary<Transform, Transform> m_Home;

        void Lift(Transform who, CompanionFollower follower)
        {
            m_Home ??= new Dictionary<Transform, Transform>();
            if (!m_Home.ContainsKey(who))
                m_Home[who] = who.parent;
            follower.enabled = false;
            if (who.TryGetComponent<NavMeshAgent>(out var agent))
                agent.enabled = false;
            // It holds each paw at the height it last stood on: carried, that's the sky, and it would keep them there in the cage (N-169).
            if (who.TryGetComponent<BeastFootPlant>(out var plant))
                plant.enabled = false;
        }

        void NightSky(bool night)
        {
            if (m_NightSky == null)
                return;
            if (m_DaySkybox == null)
                m_DaySkybox = RenderSettings.skybox;
            m_NightSky.SetActive(night);
            if (m_DayClouds != null)
                m_DayClouds.SetActive(!night);
            RenderSettings.skybox = night ? m_NightSkybox : m_DaySkybox;
        }

        void BreakTheTin()
        {
            Lift(m_TinMan, m_TinFollower);
            m_TinMan.SetPositionAndRotation(k_RockSide, Quaternion.Euler(0f, 40f, 0f));
            // On his back on the rocks, dented: the 建模 session's wreck in his place.
            m_TinMan.gameObject.SetActive(false);
            m_TinWrecked.SetActive(true);
        }

        /// <summary>N-277: up in the crown it can't be taken and doesn't glint; down in the leaves it does and can.</summary>
        void TreeEmeraldDown(bool down)
        {
            if (m_TreeEmerald != null)
                m_TreeEmerald.enabled = down;
            if (m_TreeEmeraldGlint != null)
                m_TreeEmeraldGlint.SetActive(down);
        }

        /// <summary>A fallen tree lying still: the wind bends trunk and leaves about their origin, standing or not.</summary>
        void TreeStill(bool still)
        {
            var block = new MaterialPropertyBlock();
            foreach (var renderer in m_TreeSway)
            {
                renderer.GetPropertyBlock(block);
                block.SetFloat("_YBR_WindStill", still ? 1f : 0f);
                renderer.SetPropertyBlock(block);
            }
        }

        /// <summary>The north door turns one way on its hinge, the south the other (the 建模 session's model).</summary>
        void OpenCupboard(bool open)
        {
            if (m_CupboardDoors == null || m_CupboardDoors.Length < 2)
                return;
            m_CupboardShut ??= new[] { m_CupboardDoors[0].localRotation, m_CupboardDoors[1].localRotation };
            m_CupboardDoors[0].localRotation = m_CupboardShut[0] * Quaternion.Euler(0f, open ? -90f : 0f, 0f);
            m_CupboardDoors[1].localRotation = m_CupboardShut[1] * Quaternion.Euler(0f, open ? 90f : 0f, 0f);
        }

        void ClothesDown(bool down)
        {
            m_ClothesHung.SetActive(!down);
            m_ClothesDown.SetActive(down);
        }

        /// <summary>The door swings out on its hinge and stays there, solid; the padlock is gone.</summary>
        void OpenCage(bool open)
        {
            m_CageDoor.transform.localRotation = Quaternion.Euler(0f, open ? 105f : 0f, 0f);
            m_CageLock.SetActive(!open);
        }

        void GiveGifts(bool given)
        {
            foreach (var gift in m_Gifts)
                gift.SetActive(given);
            m_OldAxe.SetActive(!given);
        }

        void CageTheLion()
        {
            Lift(m_Lion, m_LionFollower);
            m_Lion.gameObject.SetActive(true);
            // On the cage's floor, 0.22 m up.
            m_Lion.SetPositionAndRotation(k_Cage + Vector3.up * 0.22f, Quaternion.identity);
        }

        // ---- 3: the Winged Monkeys ----

        IEnumerator TheMonkeys()
        {
            yield return m_Hud.ShowNarration(null, L("ch7_page_cap"));
            yield return m_Hud.FadeTo(0f, 1f);
            yield return Monologue((WitchName, L("ch7_witch_chant")));
            AudioDirector.PlayFlat("SFX-98", 0.8f);
            m_Hud.ClearObjective();
            Sound?.PlayMusic(k_RaidTune, 1.5f);
            StartCoroutine(DayTo(1f, 0.35f, 3f));
            yield return new WaitForSeconds(2f);
            // She can run; there is nowhere to run to.
            SetPlayerControl(true);
            m_Toto.Follow(m_Player.transform);
            m_Hud.SetObjective(L("ch7_obj_run"));

            var flight = new Queue<Transform>(m_Monkeys);
            Transform[] Take(int count)
            {
                var some = new Transform[count];
                for (int i = 0; i < count; i++)
                {
                    some[i] = flight.Dequeue();
                    some[i].gameObject.SetActive(true);
                    some[i].position = new Vector3(-120f + i * 3f, 18f + i, -12f + i * 8f);
                }
                StartCoroutine(Wings(some, 9f));
                AudioDirector.PlayAt("SFX-96", m_Player.transform.position + new Vector3(-10f, 8f, 0f), 0.9f);
                return some;
            }

            // Some of the Monkeys seized the Tin Woodman and dropped him on the rocks.
            yield return Carry(m_TinMan, m_TinFollower, Take(3), k_RockSide + Vector3.up * 2.2f, 3f, 2.2f);
            BreakTheTin();
            AudioDirector.PlayAt("SFX-12", k_RockSide + Vector3.up, 1f);
            m_CameraFx.Shake(0.06f, 0.3f);

            // Others caught the Scarecrow, and pulled the straw out of his clothes and head.
            yield return Carry(m_Scarecrow, m_ScarecrowFollower, Take(3), k_TreeAt + new Vector3(0f, 3.4f, -0.6f), 3f, 2.2f);
            AudioDirector.PlayAt("SFX-62_corn_rustle", k_TreeAt + Vector3.up * 3f, 1f);
            m_Scarecrow.gameObject.SetActive(false);
            m_Clothes.SetActive(true);
            m_StrawPile.SetActive(true);

            // The Lion they tied round with a rope and flew off with to the castle.
            yield return Carry(m_Lion, m_LionFollower, Take(4), m_Lion.position + new Vector3(-110f, 22f, 0f), 2.6f, 6f);
            m_Lion.gameObject.SetActive(false);

            // The King comes for her, and his hand stops.
            m_King.gameObject.SetActive(true);
            m_King.position = m_Player.transform.position + new Vector3(-30f, 14f, 6f);
            Mark(m_King);
            StartCoroutine(Wings(new[] { m_King }, 5f));
            while (PlanarDistance(m_King.position, m_Player.transform.position) > 2.1f)
            {
                var hover = m_Player.transform.position + (m_King.position - m_Player.transform.position).WithoutY().normalized * 2f;
                m_King.position = Vector3.MoveTowards(m_King.position, hover, 7.5f * Time.deltaTime);
                m_King.LookAt(new Vector3(m_Player.transform.position.x, m_King.position.y, m_Player.transform.position.z));
                yield return null;
            }
            Unmark(m_King);
            SetPlayerControl(false);
            m_Hud.ClearObjective();
            var feet = m_King.position;
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                m_King.position = new Vector3(feet.x, Mathf.Lerp(feet.y, 0f, t / 0.8f), feet.z);
                yield return null;
            }
            yield return Face(m_Player.transform, m_King.position, 0.4f);
            m_Toto.MoveTo(m_Player.transform.position + m_Player.transform.right * 0.9f - m_Player.transform.forward * 0.3f, true);
            m_KissGlow.SetActive(true);
            AudioDirector.PlayFlat("SFX-25", 0.7f);
            Sound?.PlayMusic(null, 1.5f);
            yield return Conversation((KingName, L("ch7_king_dare")));
            yield return m_Hud.FadeTo(1f, 1.2f);
            yield return m_Hud.ShowNarration(null, L("ch7_page_set_down"));
        }

        /// <summary>A few Monkeys come down, pick someone up from just above the head, and bear him there. Nobody touches: they hold the air above him, the figures are boxes.</summary>
        IEnumerator Carry(Transform who, CompanionFollower follower, Transform[] monkeys, Vector3 to, float comeSeconds, float carrySeconds)
        {
            float height = who == m_Lion ? 2.6f : 2.5f;
            Vector3 Above(int i) => who.position + new Vector3((i - (monkeys.Length - 1) * 0.5f) * 1.1f, height, 0f);
            var from = new Vector3[monkeys.Length];
            for (int i = 0; i < monkeys.Length; i++)
                from[i] = monkeys[i].position;
            for (float t = 0f; t < comeSeconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / comeSeconds);
                for (int i = 0; i < monkeys.Length; i++)
                    monkeys[i].position = Vector3.Lerp(from[i], Above(i), k);
                yield return null;
            }
            Lift(who, follower);
            var start = who.position;
            for (float t = 0f; t < carrySeconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / carrySeconds);
                who.position = Vector3.Lerp(start, to, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 2f);
                for (int i = 0; i < monkeys.Length; i++)
                    monkeys[i].position = Above(i);
                yield return null;
            }
            // Off they fly, their work done.
            foreach (var monkey in monkeys)
                StartCoroutine(FlyOff(monkey));
        }

        IEnumerator FlyOff(Transform monkey)
        {
            var from = monkey.position;
            var to = from + new Vector3(-50f, 30f, 0f);
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                monkey.position = Vector3.Lerp(from, to, t / 3f);
                yield return null;
            }
            monkey.gameObject.SetActive(false);
        }

        // ---- 4: the castle, the quietest part of the game ----

        IEnumerator TheCastle()
        {
            SetDay(0.75f);
            yield return m_Hud.FadeTo(0f, 1f);
            // With the road cut this is the chapter's first live picture, so the title goes here (N-91, N-193).
            if (k_RoadCut)
                yield return OpeningTitle(L("ch7_title"), 7);
            yield return Conversation((WitchName, L("ch7_witch_kiss")), (WitchName, L("ch7_witch_mind")));
            yield return WalkTo(m_Witch, k_KitchenDoor + new Vector3(5.5f, 0f, -1.5f), 1.2f, false, false);

            // The days: three jobs, any order. The well and the loaf are there for whoever looks.
            SetPlayerControl(true);
            m_KeepBread.enabled = m_LoafKept.activeSelf;
            m_KeepBread.Interacted += OnKeepBread;
            m_DrawSpot.Interacted += OnDrawSpot;
            // N-195: she can draw again with a pail already in the bag; whether she sees why is up to her.
            m_DrawSpot.enabled = true;
            yield return TheThreeJobs();
            SetPlayerControl(false);
            m_Hud.ClearObjective();

            // The nights: she is afraid of the dark, so the yard is empty. A heel of bread across it, to the Lion, who will not pull her cart.
            yield return m_Hud.FadeTo(1f, 1.2f);
            m_Witch.gameObject.SetActive(false);
            SetDay(0.04f);
            NightAir(true);
            m_Hearth.intensity *= 1.5f;
            yield return m_Hud.ShowNarration(null, L("ch7_page_night"));
            yield return m_Hud.FadeTo(0f, 1.2f);
            SetPlayerControl(true);
            m_Hud.SetObjective(L("ch7_obj_bread"));
            if (m_BreadForLion != null)
                m_BreadForLion.SetActive(true);
            yield return WaitForInteract(m_TakeBread, L("ch7_hint_bread"));
            if (m_BreadForLion != null)
                m_BreadForLion.SetActive(false);     // N-254: in her hands now, not on the table
            m_Hud.SetObjective(L("ch7_obj_lion"));
            yield return WaitForInteract(m_FeedLion, L("ch7_hint_lion"));
            SetPlayerControl(false);
            yield return Conversation((Dorothy, L("ch7_dor_cage")), (LionName, L("ch7_lion_cage")));
            SetPlayerControl(true);
            m_Hud.SetObjective(L("ch7_obj_sleep"));
            yield return WaitForInteract(m_Sleep, L("ch7_hint_sleep"));
            SetPlayerControl(false);
            m_Hud.ClearObjective();
            m_KeepBread.Interacted -= OnKeepBread;
            m_DrawSpot.Interacted -= OnDrawSpot;
            m_Hearth.intensity /= 1.5f;
            NightAir(false);
            yield return m_Hud.FadeTo(1f, 1.5f);
        }

        void OnDrawSpot(Interactable _) => AudioDirector.PlayAt("SFX-103", k_Well, 0.8f);

        void OnKeepBread(Interactable _)
        {
            if (!Bag.Add(Bag.Bread))
                return;
            m_LoafKept.SetActive(false);
            m_KeepBread.enabled = false;
        }

        // ---- 6: the rescue ----

        IEnumerator TheRescue()
        {
            yield return m_Hud.FadeTo(0f, 1f);
            SetPlayerControl(true);
            m_Hud.SetObjective(L("ch7_obj_release"));
            yield return WaitForInteract(m_ReleaseLion, L("ch7_hint_release"));
            SetPlayerControl(false);
            m_Hud.ClearObjective();
            yield return m_Hud.FadeTo(1f, 0.5f);
            OpenCage(true);
            MakeWhole(m_Lion, m_LionFollower);
            Put(m_Lion, k_Cage + new Vector3(0f, 0f, 5.5f), 0f);
            Put(m_Player.transform, k_Cage + new Vector3(-2.2f, 0f, 8f), 90f);
            Put(m_Toto.transform, k_Cage + new Vector3(-3f, 0f, 7.2f), 90f);
            m_Lion.rotation = Quaternion.Euler(0f, 270f, 0f);
            yield return m_Hud.FadeTo(0f, 0.5f);
            yield return Conversation((Dorothy, L("ch7_dor_free")), (LionName, L("ch7_lion_free")), (WinkieName, L("ch7_winkie_free")));
            yield return Conversation((LionName, L("ch7_lion_friends")), (Dorothy, L("ch7_dor_friends")));
            yield return m_Hud.FadeTo(1f, 0.8f);
            yield return m_Hud.ShowNarration(null, new[] { L("ch7_page_smith") }, new[] { m_SmithArt });

            // The tree, the next day: he is whole, and the axe is his.
            m_TinWrecked.SetActive(false);
            m_TinMan.gameObject.SetActive(true);
            MakeWhole(m_TinMan, m_TinFollower);
            var stand = k_TreeAt + new Vector3(0f, 0f, -1.15f);
            Put(m_TinMan, k_TreeAt + new Vector3(2f, 0f, -5f), 0f);
            Put(m_Player.transform, k_TreeAt + new Vector3(-1.5f, 0f, -6f), 0f);
            Put(m_Toto.transform, k_TreeAt + new Vector3(-2.5f, 0f, -6.5f), 0f);
            Put(m_Lion, k_TreeAt + new Vector3(-5f, 0f, -7f), 0f);
            m_TinMan.rotation = Quaternion.identity;
            ViewOn(m_TinMan);
            SetDay(1f);
            yield return m_Hud.FadeTo(0f, 0.8f);
            SteerAs(m_TinMan, reach: true);
            m_Hud.SetObjective(L("ch7_obj_chop"));
            yield return WaitForInteract(m_ChopDeadTree, L("ch7_hint_chop"));
            m_Hud.ClearObjective();
            EndSteering();
            m_TinFollower.MoveTo(stand, false);
            yield return WaitUntilOrTimeout(() => m_TinFollower.HasArrived, 6f);
            m_TinFollower.Stay();
            yield return Face(m_TinMan, k_TreeAt, 0.3f);
            // He looks at the wood, whoever is talking (N-132), until it is down.
            var facing = TalkFacing.Of(m_TinMan);
            facing.Attend(new Vector3(k_TreeAt.x, m_TinMan.position.y + 1.05f, k_TreeAt.z));
            yield return ChopOnce();
            yield return ChopOnce();
            // It falls away from him, and the clothes come down with it.
            AudioDirector.PlayAt("SFX-56_fall", k_TreeAt, 0.9f);
            m_TreeSolid.enabled = false;
            yield return RotateLocal(m_Tree, Quaternion.Euler(0f, 0f, 88f), 1.3f);
            TreeStill(true);
            TreeEmeraldDown(true);
            facing.EndAttend();
            m_Clothes.transform.position = k_TreeAt + new Vector3(2.2f, 0.15f, 0f);
            ClothesDown(true);
            m_StuffClothes.transform.position = m_Clothes.transform.position + Vector3.up * 0.6f;
            ViewOnDorothy();
            SetPlayerControl(true);
            m_Hud.SetObjective(L("ch7_obj_clothes"));
            yield return WaitForInteract(m_StuffClothes, L("ch7_hint_clothes"));
            SetPlayerControl(false);
            m_Hud.ClearObjective();
            yield return m_Hud.FadeTo(1f, 0.5f);
            m_Clothes.SetActive(false);
            m_StrawPile.SetActive(false);
            MakeWhole(m_Scarecrow, m_ScarecrowFollower);
            Put(m_Scarecrow, m_Clothes.transform.position + new Vector3(0f, -0.15f, -1.4f), 300f);
            yield return m_Hud.FadeTo(0f, 0.5f);
            yield return Conversation((ScarecrowName, L("ch7_sc_whole")), (Dorothy, L("ch7_dor_whole")));
            yield return m_Hud.FadeTo(1f, 0.8f);
            GiveGifts(true);
            yield return m_Hud.ShowNarration(null, L("ch7_page_gifts"));
            // Back in the yard: the Winkies ask him to stay.
            Put(m_Player.transform, k_CastleGate + new Vector3(-6f, 0f, 0f), 270f);
            Put(m_Toto.transform, k_CastleGate + new Vector3(-6f, 0f, -1.1f), 270f);
            Put(m_TinMan, k_CastleGate + new Vector3(-8f, 0f, 1.6f), 90f);
            Put(m_Scarecrow, k_CastleGate + new Vector3(-5f, 0f, 2.2f), 270f);
            Put(m_Lion, k_CastleGate + new Vector3(-6f, 0f, -4f), 270f);
            m_YardWinkies[0].position = k_CastleGate + new Vector3(-10.4f, 0f, 1f);
            m_YardWinkies[0].rotation = Quaternion.Euler(0f, 90f, 0f);
            yield return m_Hud.FadeTo(0f, 0.8f);
            yield return Conversation((WinkieName, L("ch7_winkie_king")), (TinMan, L("ch7_tin_oz")));
            yield return m_Hud.FadeTo(1f, 0.8f);
        }

        /// <summary>One chop at the tree, as in Chapter 4: the clip over his own controller, the sound when the blade lands.</summary>
        IEnumerator ChopOnce()
        {
            var animator = m_TinMan.GetComponentInChildren<Animator>();
            if (m_ChopClip == null || animator == null || animator.avatar == null)
            {
                yield return Bow(m_TinMan, 34f, 0.6f);
                AudioDirector.PlayAt("SFX-56_chop", k_TreeAt + Vector3.up, 0.9f);
                yield break;
            }
            var graph = PlayableGraph.Create("TinChopTree7");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(graph, "Chop", animator);
            var mixer = AnimationMixerPlayable.Create(graph, 2);
            var own = AnimatorControllerPlayable.Create(graph, animator.runtimeAnimatorController);
            own.SetFloat("Speed", 0f);
            var clip = AnimationClipPlayable.Create(graph, m_ChopClip);
            clip.SetApplyFootIK(true);
            clip.SetSpeed(1.25f);
            graph.Connect(own, 0, mixer, 0);
            graph.Connect(clip, 0, mixer, 1);
            output.SetSourcePlayable(mixer);
            graph.Play();
            float length = m_ChopClip.length / 1.25f;
            bool bit = false;
            for (float t = 0f; t < length; t += Time.deltaTime)
            {
                float w = Mathf.Clamp01(Mathf.Min(t, length - t) / 0.15f);
                mixer.SetInputWeight(0, 1f - w);
                mixer.SetInputWeight(1, w);
                if (!bit && t >= m_ChopHit / 1.25f)
                {
                    bit = true;
                    AudioDirector.PlayAt("SFX-56_chop", k_TreeAt + Vector3.up, 0.9f);
                }
                yield return null;
            }
            graph.Destroy();
        }

        // ---- 7: the Golden Cap, and home ----

        IEnumerator TheCap()
        {
            yield return m_Hud.FadeTo(0f, 0.8f);
            SetPlayerControl(true);
            m_Hud.SetObjective(L("ch7_obj_cupboard"));
            yield return WaitForInteract(m_Cupboard, L("ch7_hint_cupboard"));
            SetPlayerControl(false);
            m_Hud.ClearObjective();
            OpenCupboard(true);
            // "I will wear it, instead of my sunbonnet."
            m_Hats.Wear(true);
            yield return Monologue((Dorothy, L("ch7_dor_cap")));
            yield return m_Hud.FadeTo(1f, 0.8f);
            // N-238: every page has a picture and the charm is read as a page, so the screen is not black and empty between them (the charm was a line
            // spoken on black, then two pages with no picture). The wings come between the charm and the Monkeys' page.
            yield return m_Hud.ShowNarration(null, new[] { L("ch7_page_lost"), L("ch7_page_lining"), L("ch7_dor_chant") }, new[] { m_LostArt, m_LostArt, m_LostArt });
            // N-201: no King's story (Gayelette and Quelala are cut); the Monkeys come at the charm and she has them fly everyone home.
            AudioDirector.PlayFlat("SFX-98", 0.8f);
            AudioDirector.PlayFlat("SFX-95", 0.6f);
            yield return m_Hud.ShowNarration(null, new[] { L("ch7_page_monkeys_come"), L("ch7_page_fly") },
                new[] { m_MonkeysComeArt != null ? m_MonkeysComeArt : m_LostArt, m_FlyArt != null ? m_FlyArt : m_LostArt });
        }
    }

    static class Ch7VectorExtensions
    {
        public static Vector3 WithoutY(this Vector3 v)
        {
            v.y = 0f;
            return v;
        }
    }
}
