using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;

namespace YBR.Narrative
{
    /// <summary>
    /// Chapter 1, "The Munchkins" (until 2026-10-31 "The First Day in Oz"; docs/chapters/ch1_first_day_in_oz.md, book chapter II and the
    /// start of III): Dorothy wakes in the landed house, opens the door and the gray turns to colour,
    /// meets the Munchkins and the Witch of the North, gets the silver shoes, the slate and the kiss,
    /// gets ready, locks the door and finds the yellow brick road. Steps 1-0 to 1-10 follow the script.
    /// </summary>
    public class Ch1Director : StoryDirector
    {
        [Header("The house")]
        [SerializeField] Transform m_House;
        [SerializeField] Transform m_Door;
        [SerializeField] Ch1DoorLight m_DoorLight;
        [Tooltip("Where she stands, and which way she looks, when the light of the door falls back.")]
        [SerializeField] Transform m_DoorReveal;
        [SerializeField] Collider m_DoorShut;
        [SerializeField] Interactable m_DoorInside;
        [SerializeField] Interactable m_DoorOutside;
        [Tooltip("Outside the door, to open it again if Toto got shut in.")]
        [SerializeField] Interactable m_DoorReopen;
        [Tooltip("Outside the shut door, once the story has moved on: open it again, at any time.")]
        [SerializeField] Interactable m_DoorAgain;
        [SerializeField] Interactable m_Washstand;
        [SerializeField] Interactable m_Cupboard;
        [SerializeField] Interactable m_TableShoes;
        [SerializeField] GameObject m_ShoesOnTable;
        [SerializeField] Interactable m_BasketPickup;
        [SerializeField] GameObject m_Basket;
        [SerializeField] GameObject m_Bread;

        [Header("Outside")]
        [SerializeField] Interactable[] m_LookAround;           // flowers, birds, brook
        [SerializeField] Transform[] m_Birds;                   // the songbirds, framed while she watches them
        [Tooltip("Where they stand when she meets them: the Witch, the three Munchkins, then Toto.")]
        [SerializeField] Transform[] m_CastStands;
        [SerializeField] Interactable m_Corner;
        [SerializeField] GameObject m_WitchFeet;
        [SerializeField] GameObject m_CornerShoes;
        [SerializeField] Transform m_RoadStart;
        [SerializeField] RoadPath m_Road;
        [SerializeField] float m_RoadHalfWidth = 1.4f;
        [Tooltip("How far she walks down the yellow brick road before the chapter closes: out of the meadow and in among the Munchkins' farms (ART-120c), not just onto the bricks.")]
        [SerializeField] float m_RoadWalk = 80f;

        [Header("The Witch of the North and the Munchkins")]
        [SerializeField] Transform m_Witch;
        [SerializeField] GameObject m_Slate;
        [Tooltip("The little smoke the slate comes and goes in.")]
        [SerializeField] ParticleSystem m_SlateSmoke;
        [SerializeField] Transform[] m_Munchkins;
        [Tooltip("Where the Witch and the Munchkins come out of the trees (they walk up to Dorothy from that side).")]
        [SerializeField] Transform m_TreeLine;
        [Tooltip("The wisp of smoke the Witch of the North leaves as she goes.")]
        [SerializeField] ParticleSystem m_WitchSmoke;
        [Tooltip("Munchkins at home by their doors (a Talk spot each, on the figure), out once she sets off down the road.")]
        [SerializeField] Interactable[] m_Villagers;

        [Header("Dorothy's Oz clothes")]
        [SerializeField] Renderer m_DorothyBody;
        [SerializeField] Material m_GinghamDress;
        [Tooltip("Old pink box for the sunbonnet; empty once the Oz-clothes model (with its bonnet) is in.")]
        [SerializeField] GameObject m_Bonnet;
        [Tooltip("Dorothy in her Oz clothes (gingham, sunbonnet, silver shoes): swapped in for the Kansas model at the washstand.")]
        [SerializeField] GameObject m_DorothyOz;

        [Header("Storybook illustrations (ART queue; empty until painted)")]
        [SerializeField] Texture2D m_IntroArt;
        [SerializeField] Texture2D m_KissArt;
        [Tooltip("The Witch of the North kissing Dorothy's forehead (ART-211), the page that replaced the acted kiss.")]
        [SerializeField] Texture2D m_KissCutArt;

        static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        static LocalizedString L(string key) => Loc.Get(Loc.Ch1, key);
        static LocalizedString Witch => UI("spk_witch_north");
        static LocalizedString Munchkin => UI("spk_munchkin");

        /// <summary>"A Munchkin" says it: whichever stands nearest her.</summary>
        Transform NearestMunchkin
        {
            get
            {
                Transform nearest = null;
                float best = float.MaxValue;
                foreach (var one in m_Munchkins)
                    if (one != null && one.gameObject.activeInHierarchy && m_Player != null && Vector3.Distance(one.position, m_Player.transform.position) < best)
                    {
                        best = Vector3.Distance(one.position, m_Player.transform.position);
                        nearest = one;
                    }
                return nearest;
            }
        }

        public override Transform TalkBodyOf(string role) => role switch
        {
            "witch_north" => m_Witch,
            "munchkin" => NearestMunchkin,
            _ => base.TalkBodyOf(role),
        };

        protected override IEnumerable<Transform> Bystanders
        {
            get
            {
                var all = new List<Transform> { m_Toto.transform, m_Player.transform, m_Witch };
                all.AddRange(m_Munchkins);
                return all;
            }
        }

        IEnumerator Start()
        {
            // This chapter's own things first: on the big map the tile wakes long before its turn.
            DisableInteractions();
            m_Witch.gameObject.SetActive(false);
            foreach (var m in m_Munchkins)
                m.gameObject.SetActive(false);
            m_Slate.SetActive(false);
            m_ShoesOnTable.SetActive(false);
            m_Basket.SetActive(false);
            if (!m_VillagersOut && m_Villagers != null)
                foreach (var spot in m_Villagers)
                    spot.transform.parent.gameObject.SetActive(false);
            // Its turn (on the big map Chapter 1 is where the road begins; in its own scene this does nothing).
            if (InWorld)
                yield return WaitForTurn();

            OpeningBlack();
            SetPlayerControl(false);
            m_Toto.Stay();
            if (InWorld && WorldMap.WorldRig.Instance.Basket != null)
                WorldMap.WorldRig.Instance.Basket.SetActive(false);    // she takes it from the cupboard later on
            if (m_Bonnet != null)
                m_Bonnet.SetActive(false);
            // Gray until the door opens, if Kansas is gray (ColorGrade.GrayKansas).
            m_Grade.SetSaturation(m_Grade.BaseSaturation);
            // Otherwise the room is dim until the door opens.
            if (!ColorGrade.GrayKansas)
                m_DoorLight.Dim(m_Grade.GetComponent<UnityEngine.Rendering.Volume>());

            yield return LocalizationSettings.InitializationOperation;
            Sound?.SetAmbience(AudioDirector.Ambience.Kansas);
            Sound?.SetIndoors(true);

            // 1-0 Title and the jolt that wakes her.
            yield return OpeningTitle(L("ch1_title"), 1);
            yield return m_Hud.ShowNarration(null, new[] { L("ch1_intro_1"), L("ch1_intro_2") }, new[] { null, m_IntroArt });

            // 1-1 Beside her bed. Toto puts his cold little nose in her face and whines.
            yield return OpeningFadeIn(1.5f);
            AudioDirector.PlayAt("SFX-08", m_Toto.transform.position, 0.8f);
            SetPlayerControl(true);     // the room is hers as soon as it can be seen (D-6); the line moves on by itself
            var totoIndoors = StartCoroutine(TotoCloseIndoors());
            m_Toto.Follow(m_Player.transform);
            m_Hud.SetObjective(L("ch1_obj_door"));
            StartCoroutine(Musing(4.5f, (Dorothy, L("ch1_dor_001"))));
            var totoAtDoor = StartCoroutine(TotoAtTheDoor());
            yield return WaitForInteract(m_DoorInside, L("ch1_hint_door"));
            StopCoroutine(totoAtDoor);
            m_Toto.Follow(m_Player.transform);

            // 1-2 The door opens and the light floods in (gray Kansas: the colour does). Dorothy keeps walking and looking
            // round the whole time: the player takes in Oz as it settles.
            AudioDirector.PlayAt("SFX-11_door_open", m_Door.position);
            StartCoroutine(RotateLocal(m_Door, Quaternion.Euler(0f, 100f, 0f), Ch1DoorLight.k_DoorSeconds));
            m_DoorShut.gameObject.SetActive(false);      // its collider and Toto's NavMesh obstacle
            StartCoroutine(InsideTheDoorOpens());
            if (ColorGrade.GrayKansas)
            {
                yield return new WaitForSeconds(0.4f);
                Sound?.PlayMusic("MUS-02", 2.5f);
                AudioDirector.PlayFlat("SFX-25", 0.9f);
                yield return m_Grade.FadeTo(0f, 2.2f);
            }
            else
                yield return ThroughTheDoor();
            m_Hud.ClearObjective();
            Sound?.SetIndoors(false);
            Sound?.SetAmbience(AudioDirector.Ambience.Oz);      // the meadow's breeze and birds take over from Kansas
            // She can move, so the lines move on by themselves rather than wait for Space.
            yield return Musing(4.5f,
                (Dorothy, L("ch1_dor_002")),
                (null, L("ch1_narr_reveal_1")));

            // 1-3 Look around, one thing at a time (the user's pacing, 2026-10-27): the flowers, then the
            // brook, then the birds. While she watches the birds the Witch and the Munchkins arrive behind
            // her; she turns round from the tree and there they are.
            int seen = 0;
            m_Hud.SetObjective(L("ch1_obj_look"), s => string.Format(s, seen));
            foreach (var (spot, line) in new[] { ("Flowers", "ch1_dor_003"), ("Brook", "ch1_dor_005") })
            {
                var target = LookSpot(spot);
                if (target == null)
                    continue;
                yield return WaitForInteract(target, L("ch1_hint_look"));
                yield return Musing(4.5f, (Dorothy, L(line)));
                seen++;
                m_Hud.RefreshObjective();
            }
            var birds = LookSpot("Birds");
            if (birds != null)
            {
                yield return WaitForInteract(birds, L("ch1_hint_look"));
                AudioDirector.PlayAt("SFX-32", BirdsCentre(birds.transform.position + Vector3.up * 3.8f), 0.7f);   // one of them answers
            }
            seen++;
            m_Hud.RefreshObjective();
            m_Hud.ClearObjective();

            // 1-4 Little bells: three Munchkins and a little old woman are suddenly there.
            var totoListens = StartCoroutine(TotoListens());
            yield return MeetTheWitch(birds != null ? BirdsCentre(birds.transform.position + Vector3.up * 2.4f) : (Vector3?)null);
            // 1-5 The feet under the house, the silver shoes.
            yield return TheSilverShoes();
            // 1-6 No way home; the slate; the kiss; she vanishes.
            yield return TheWayToOz();
            StopCoroutine(totoListens);
            if (m_TotoAnim != null)
                m_TotoAnim.SetSitting(false);
            m_Toto.Follow(m_Player.transform);

            // 1-7 Getting ready, in the user's order (N-75: "first the shoes, then the clothes, last the bread"), one lit at a time.
            yield return Musing(4.5f, (null, L("ch1_narr_ready")));
            int ready = 0;
            m_Hud.SetObjective(L("ch1_obj_ready"), s => string.Format(s, ready));
            foreach (var (target, hint) in new[] { (m_TableShoes, "ch1_hint_shoes"), (m_Washstand, "ch1_hint_dress"), (m_Cupboard, "ch1_hint_bread") })
            {
                yield return WaitForInteract(target, L(hint));
                yield return GetReady(target);
                ready++;
                m_Hud.RefreshObjective();
            }
            m_Hud.ClearObjective();

            // 1-8 The bread goes into the basket and the basket into her hand, then out and lock the door.
            // Hanging from her right hand by its handle, swinging out clear of her skirt (CarriedBasket). On the
            // big map it is the World's one basket, carried on down the road; the cupboard's stays in the tile.
            var basket = m_Basket;
            if (InWorld && WorldMap.WorldRig.Instance.Basket != null)
                basket = WorldMap.WorldRig.Instance.Basket;
            basket.SetActive(true);
            var carried = basket.GetComponent<CarriedBasket>();
            if (carried == null)
                carried = basket.AddComponent<CarriedBasket>();
            carried.Hold(m_Hand, m_Player.transform);
            StartCoroutine(Musing(4.5f, (Dorothy, L("ch1_dor_021"))));
            yield return LockTheDoor();
            StartCoroutine(DoorAtAnyTime());
            StartCoroutine(Villagers());

            // 1-9 Three paths; the yellow brick one.
            m_Hud.SetObjective(L("ch1_obj_road"));
            m_Hud.RoadGuide.Follow(m_Road, m_RoadWalk);
            m_Hud.ShowTutorial(UI("ui_tut_follow"));
            yield return FindTheRoad();
            m_Hud.HideTutorial();
            m_Hud.ClearObjective();
            AudioDirector.PlayAt("SFX-25", m_Player.transform.position, 0.6f);
            m_Hud.SetObjective(UI("hud_follow_road"));
            m_Hud.RoadGuide.Follow(m_Road, m_RoadWalk);
            yield return Musing(4.5f, (Dorothy, L("ch1_dor_022")));
            yield return WaitUntilOrTimeout(() => AlongRoad(m_Player.transform.position) > m_RoadWalk, 240f);
            m_Hud.ClearObjective();
            StopCoroutine(totoIndoors);
            m_Toto.Spread = 1f;

            // 1-10 And on again: she just keeps walking the yellow brick road, no pages (N-76). In this chapter's own scene
            // there is no road on, so there it fades to the next scene.
            if (!InWorld)
            {
                SetPlayerControl(false);
                yield return m_Hud.FadeTo(1f, 1.8f);
                Sound?.PlayMusic(null, 3f);
            }
            yield return EndChapter(1, L("ch1_end_card"));
            // On the big map she walks on into Chapter 2 herself: a word to send the player on up the road (the
            // commander, 2026-10-31). She can walk, so the lines move on by themselves.
            if (InWorld)
            {
                yield return Musing(4.5f, (Dorothy, L("ch1_dor_onward")));
                // The chapter over and the road ahead: once, the word about the map (N-284). Pressing M any time before makes it unneeded.
                if (ChapterFlow.MapHintWanted)
                {
                    ChapterFlow.MapHintDone();
                    m_Hud.ShowHint(UI("hud_map_hint"), 6f);
                }
            }
        }

        // ---- 1-4 ----

        /// <summary>How close the camera comes behind Dorothy while she watches the birds (m).</summary>
        const float k_BirdWatchRadius = 1.8f;

        /// <summary>How fast the Witch and the Munchkins come in from the trees (m/s), how near she must be before the Witch speaks (m), and how far from the birds she has left them (m).</summary>
        const float k_CastWalksIn = 1.5f, k_WitchTalksWithin = 7f, k_LeftTheBirds = 1.5f;

        /// <summary>The view as she watches the birds: degrees right of them, and how far it looks up (LookToward drops the camera 0.8 of that).</summary>
        const float k_BirdViewYaw = 18f, k_BirdViewUp = 25f;

        /// <summary>The view as she meets them: degrees round from straight at the Witch, with the house and the plaza behind them, and how far it looks down.</summary>
        const float k_MeetViewYaw = 30f, k_MeetViewDown = 10f;

        /// <summary>How far from their stands the Witch and the Munchkins may set out, nearest first (m): the wait after she turns round was too long (N-126).</summary>
        static readonly float[] k_CastSetsOutFrom = { 10f, 14f, 18f };

        /// <summary>
        /// Where one of them comes into the meadow: on the way from the trees, as near their stand as the view can't see, so nobody
        /// appears in sight (D-7). If the view takes in all of it, from the trees themselves.
        /// </summary>
        Vector3 CastComesFrom(Vector3 stand, float aside)
        {
            var trees = m_TreeLine.position + Vector3.right * aside;
            var away = Flat(trees - stand);
            var view = Camera.main;
            foreach (float distance in k_CastSetsOutFrom)
            {
                if (distance >= away.magnitude || view == null)
                    break;
                var there = stand + away.normalized * distance;
                there.y = GroundAt(there) + FigureLift;
                var seen = view.WorldToViewportPoint(there);
                if (seen.z <= 0f || seen.x < -0.15f || seen.x > 1.15f || seen.y < -0.3f || seen.y > 1.3f)
                    return there;
            }
            trees.y = GroundAt(trees) + FigureLift;
            return trees;
        }

        /// <summary>The middle of the songbirds (where the view holds while she watches them), or the fallback.</summary>
        Vector3 BirdsCentre(Vector3 fallback)
        {
            var sum = Vector3.zero;
            int count = 0;
            if (m_Birds != null)
                foreach (var bird in m_Birds)
                    if (bird != null)
                    {
                        sum += bird.position;
                        count++;
                    }
            return count > 0 ? sum / count + Vector3.up * 0.1f : fallback;
        }

        Interactable LookSpot(string name)
        {
            foreach (var spot in m_LookAround)
                if (spot != null && spot.name == name)
                    return spot;
            return null;
        }

        /// <param name="birds">Where the birds are. Dorothy looks up at them, still free to walk, with the view brought onto
        /// them and hers to turn; meanwhile the Witch and the Munchkins walk in from the trees to their stands (no dip, nobody
        /// moved by magic: D-6, D-7), and she turns round to find them.</param>
        IEnumerator MeetTheWitch(Vector3? birds)
        {
            if (birds.HasValue)
            {
                StartCoroutine(Face(m_Player.transform, birds.Value, 0.5f));
                m_Look.SetRadius(k_BirdWatchRadius);
                // The orbit keeps her in the middle of the view: swung a little right and low, so the birds on their
                // limb are up to the left of her head, with the sky behind them.
                var pivot = m_Player.transform.position + Vector3.up * 1.2f;
                var aim = Quaternion.Euler(0f, k_BirdViewYaw, 0f) * Flat(birds.Value - pivot).normalized;
                yield return m_Look.LookToward(pivot, pivot + aim + Vector3.up * Mathf.Tan(k_BirdViewUp * Mathf.Deg2Rad), 0.6f);
            }
            // Everyone to fixed stands, chosen clear of the house, the tree and each other (the user, 2026-11-02).
            int walking = m_Munchkins.Length + 1;
            IEnumerator WalkIn(Transform who, Transform stand, float delay, float aside)
            {
                if (delay > 0f)
                    yield return new WaitForSeconds(delay);
                var from = CastComesFrom(stand.position, aside);
                who.SetPositionAndRotation(Skipping ? stand.position : from, Quaternion.LookRotation(Flat(stand.position - from)));
                who.gameObject.SetActive(true);
                if (!Skipping)      // the player asked to pass this scene by: nobody has to watch them come
                    yield return WalkTo(who, stand.position, k_CastWalksIn);
                yield return Face(who, m_Player.transform.position, 0.5f);
                walking--;
            }
            StartCoroutine(WalkIn(m_Witch, m_CastStands[0], 0f, 0f));
            for (int i = 0; i < m_Munchkins.Length; i++)
                StartCoroutine(WalkIn(m_Munchkins[i], m_CastStands[i + 1], 0.2f + 0.2f * i, 1.1f * (i + 1)));

            var watching = m_Player.transform.position;
            if (birds.HasValue)
                yield return Musing(4.5f, (Dorothy, L("ch1_dor_004")));
            // The little bells on their hats, far off behind her, and something to do until they are here: without it the
            // top-left line would tell her to follow the road (ObjectiveGuide). A marker over the Witch all the way in. The
            // Witch speaks only when they have all arrived and she has come to them, however long that takes; she can't be
            // left behind, so nothing times out.
            AudioDirector.PlayFlat("SFX-30", 0.55f);
            m_Hud.SetObjective(L("ch1_obj_bells"));
            Mark(m_Witch);
            bool stayed = true;
            bool Near() => !InHouse(m_Player.transform.position) && Flat(m_Witch.position - m_Player.transform.position).magnitude < k_WitchTalksWithin;
            while (!Skipping && (walking > 0 || !Near()))
            {
                // Walking off: the close view of the birds goes back to her usual one.
                if (stayed && Flat(m_Player.transform.position - watching).magnitude > k_LeftTheBirds)
                {
                    stayed = false;
                    m_Look.ResetRadius();
                }
                yield return null;
            }
            yield return WaitUntilOrTimeout(() => walking == 0, 2f);    // skipping past someone who has only just set out
            Unmark(m_Witch);
            m_Hud.ClearObjective();
            SetPlayerControl(false);

            if (birds.HasValue && stayed)
            {
                // The bells close by; she has stood by the tree all this while, so she turns round, and the view comes with her.
                // If she has walked over herself the view is hers already and stays so.
                AudioDirector.PlayAt("SFX-30", m_Witch.position, 1f);     // the little bells on their hats
                StartCoroutine(Face(m_Player.transform, m_Witch.position, 0.6f));
                // Not straight at the Witch: from straight behind Dorothy she stood exactly in front of the Witch and hid her.
                var eye = m_Player.transform.position + Vector3.up * 1.2f;
                var aside = Quaternion.Euler(0f, k_MeetViewYaw, 0f) * Flat(m_Witch.position - eye).normalized;
                yield return m_Look.LookToward(eye, eye + aside - Vector3.up * Mathf.Tan(k_MeetViewDown * Mathf.Deg2Rad), 0.7f);
                m_Look.ResetRadius();
            }
            else
            {
                AudioDirector.PlayAt("SFX-30", m_Witch.position, 1f);
            }
            StartCoroutine(Bow(m_Witch, 35f, 1.2f));    // she speaks as she bows: once they are all there nobody waits any more (N-126)
            yield return Conversation(
                (Witch, L("ch1_witch_001")),
                (Dorothy, L("ch1_dor_006")),
                (Witch, L("ch1_witch_002")));
            yield return Face(m_Witch, m_Corner.transform.position);
            // They go and stand round the feet in a half ring, looking down at them, and leave the middle open for
            // her (the user, 2026-10-30: "everyone should be standing round the witch's feet first").
            var feet = m_CornerShoes.TryGetComponent<Renderer>(out var shoes) ? shoes.bounds.center : m_Corner.transform.position;
            var outwards = Flat(m_Corner.transform.position - feet);
            outwards = outwards.sqrMagnitude > 0.01f ? outwards.normalized : Vector3.right;
            var group = new List<Transform> { m_Witch };
            group.AddRange(m_Munchkins);
            var angles = new[] { -40f, 40f, -75f, 75f };
            var gathering = new List<Coroutine>();
            for (int i = 0; i < group.Count; i++)
                gathering.Add(StartCoroutine(StandRound(group[i], feet,
                    Quaternion.Euler(0f, angles[i % angles.Length], 0f) * outwards * (1.5f + i / angles.Length * 0.8f))));
            SetPlayerControl(true);
            m_Hud.SetObjective(L("ch1_obj_corner"));
            yield return WaitForInteract(m_Corner, L("ch1_hint_corner"));
            // Whoever is still on the way stops where they are.
            foreach (var walk in gathering)
                if (walk != null)
                    StopCoroutine(walk);
            m_Hud.ClearObjective();
            SetPlayerControl(false);
            yield return FaceEachOther();
            yield return Conversation(
                (Dorothy, L("ch1_dor_007")),
                (Witch, L("ch1_witch_003")),
                (Dorothy, L("ch1_dor_008")),
                (Witch, L("ch1_witch_004")),
                (Dorothy, L("ch1_dor_009")),
                (Witch, L("ch1_witch_005")),
                (Dorothy, L("ch1_dor_010")),
                (Witch, L("ch1_witch_006")));
        }

        /// <summary>Walks to `offset` from the feet and looks down at them.</summary>
        IEnumerator StandRound(Transform who, Vector3 feet, Vector3 offset)
        {
            yield return WalkTo(who, feet + offset, 1.1f);
            yield return Face(who, feet, 0.5f);
        }

        // ---- 1-5 ----

        IEnumerator TheSilverShoes()
        {
            StartCoroutine(Face(m_Munchkins[0], m_Corner.transform.position));
            yield return Conversation((Munchkin, L("ch1_mk1_001")));
            // The feet are gone; only the shoes are left.
            m_WitchFeet.SetActive(false);
            AudioDirector.PlayAt("SFX-23", m_Corner.transform.position, 0.6f);
            // The Witch stoops for them and brings them back in her hand; when it has been said whose they are she takes them
            // over to Dorothy, who carries them in herself and sets them on the table (GetReady).
            var stand = m_Witch.position;
            yield return WalkTo(m_Witch, m_Corner.transform.position, 1.1f);
            m_ShoesHome = (m_ShoesOnTable.transform.parent, m_ShoesOnTable.transform.localPosition, m_ShoesOnTable.transform.localRotation, m_ShoesOnTable.transform.localScale);
            StartCoroutine(Bow(m_Witch, 32f, 1f));
            yield return new WaitForSeconds(0.5f);
            m_CornerShoes.SetActive(false);
            m_ShoesOnTable.SetActive(true);
            var inHand = m_ShoesOnTable.AddComponent<CarriedBasket>();
            inHand.Hold(HandOf(m_Witch), m_Witch, k_ShoesHang, FigureLift, k_RobeWider);
            yield return new WaitForSeconds(0.5f);
            yield return WalkTo(m_Witch, stand, 1.1f);
            yield return FaceEachOther();
            yield return Conversation(
                (Witch, L("ch1_witch_007")),
                (Munchkin, L("ch1_mk1_002")));
            var toWitch = Flat(m_Witch.position - m_Player.transform.position);
            if (toWitch.magnitude > k_ShoesGivenFrom)
                yield return WalkTo(m_Witch, m_Player.transform.position + toWitch.normalized * k_ShoesGivenFrom, 1.1f);
            yield return FaceEachOther();
            StartCoroutine(Bow(m_Witch, 12f, 0.9f));
            yield return ShoesToHer(inHand);
            AudioDirector.PlayAt("SFX-10", m_Player.transform.position, 0.5f);
            yield return WalkTo(m_Witch, stand, 1.1f);
        }

        /// <summary>The silver shoes in a hand: this far from the hand down to their soles (m), the distance the Witch gives them from (m), and how long they take from hand to hand (s).</summary>
        const float k_ShoesHang = 0.13f, k_ShoesGivenFrom = 0.9f, k_ShoesPassed = 0.45f;

        /// <summary>How much wider the Witch's robe is than Dorothy's skirt at the height she carries them (m).</summary>
        const float k_RobeWider = 0.04f;

        (Transform parent, Vector3 position, Quaternion rotation, Vector3 scale) m_ShoesHome;

        /// <summary>The right hand of the body they are wearing now. m_Hand is on Dorothy's Oz body, which stands frozen until she changes at the washstand.</summary>
        static Transform HandOf(Transform who)
        {
            var animator = who.GetComponentInChildren<Animator>();
            var hand = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            return hand != null ? hand : who;
        }

        /// <summary>From the Witch's hand across to Dorothy's, on a small arc, and then they hang from hers.</summary>
        IEnumerator ShoesToHer(CarriedBasket inHand)
        {
            inHand.enabled = false;
            var her = HandOf(m_Player.transform);
            var from = inHand.transform.position;
            for (float t = 0f; t < k_ShoesPassed; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / k_ShoesPassed);
                inHand.transform.position = Vector3.Lerp(from, her.position - Vector3.up * k_ShoesHang, k) + Vector3.up * (0.08f * Mathf.Sin(Mathf.PI * k));
                yield return null;
            }
            inHand.enabled = true;
            inHand.Hold(her, m_Player.transform, k_ShoesHang);
        }

        /// <summary>Out of her hand and onto the table, just where they belong.</summary>
        void SetTheShoesDown()
        {
            if (m_ShoesOnTable.TryGetComponent<CarriedBasket>(out var inHand))
            {
                inHand.enabled = false;     // or its LateUpdate this frame would put them back in her hand
                Destroy(inHand);
            }
            var shoes = m_ShoesOnTable.transform;
            if (m_ShoesHome.parent != null)
            {
                shoes.SetParent(m_ShoesHome.parent, false);
                shoes.SetLocalPositionAndRotation(m_ShoesHome.position, m_ShoesHome.rotation);
                shoes.localScale = m_ShoesHome.scale;
            }
            m_ShoesOnTable.SetActive(true);
        }

        // ---- 1-6 ----

        IEnumerator TheWayToOz()
        {
            yield return FaceEachOther();
            yield return Conversation(
                (Dorothy, L("ch1_dor_011")),
                (Munchkin, L("ch1_mk1_003")),
                (Munchkin, L("ch1_mk2_001")),
                (Munchkin, L("ch1_mk3_001")),
                (Witch, L("ch1_witch_008")));
            // Dorothy cries, and the kind-hearted Munchkins cry too.
            AudioDirector.PlayAt("SFX-33", m_Player.transform.position, 0.7f);   // a sniff (a soft sob is still wanted, AUD-002)
            var weeping = StartCoroutine(Weep());
            yield return Conversation((Dorothy, L("ch1_dor_012")));
            StopCoroutine(weeping);

            // "One, two, three!", a little smoke, and a slate hangs in the air between them; her cap stays on her head
            // (the user, 2026-11-02: "she can keep her hat on", "let the board float in the air").
            yield return Conversation((Witch, L("ch1_witch_009")));
            var slateFloats = StartCoroutine(ConjureSlate());
            yield return new WaitForSeconds(k_SlateAppears);
            yield return m_Hud.ShowNarration(null, L("ch1_slate"));
            yield return Conversation(
                (Witch, L("ch1_witch_010")),
                (Dorothy, L("ch1_dor_013")),
                (Witch, L("ch1_witch_011")),
                (Dorothy, L("ch1_dor_014")),
                (Witch, L("ch1_witch_012")),
                (Dorothy, L("ch1_dor_015")),
                (Witch, L("ch1_witch_013")),
                (Dorothy, L("ch1_dor_016")),
                (Witch, L("ch1_witch_014")));

            // The kiss on her forehead: an illustrated page, not acted (the user, 2026-10-31: "make it a picture
            // GPT draws, straight away"), turned with Space like the other storybook pages.
            StopCoroutine(slateFloats);
            PuffOfSlateSmoke();
            m_Slate.SetActive(false);
            AudioDirector.PlayFlat("SFX-25", 0.5f);
            // She comes up close first (N-127: a click meant for her last line went straight past the page, and the kiss never showed).
            var toTheWitch = Flat(m_Witch.position - m_Player.transform.position);
            if (toTheWitch.magnitude > k_ShoesGivenFrom)
                yield return WalkTo(m_Witch, m_Player.transform.position + toTheWitch.normalized * k_ShoesGivenFrom, 1.1f);
            yield return Face(m_Witch, m_Player.transform.position, 0.3f);
            yield return m_Hud.ShowNarration(null, new LocalizedString[] { null }, new Texture[] { m_KissCutArt });     // the picture says it all (N-18)
            yield return FaceEachOther();
            yield return Conversation(
                (Witch, L("ch1_witch_015")),
                (Witch, L("ch1_witch_016")),
                (Munchkin, L("ch1_mk2_002")));

            // The Munchkins bow and go home down the yellow brick road, one after another; she turns three
            // times and is gone.
            for (int i = 0; i < m_Munchkins.Length; i++)
            {
                StartCoroutine(Bow(m_Munchkins[i]));
                StartCoroutine(LeaveByTheRoad(m_Munchkins[i], 0.9f + 0.7f * i));
            }
            yield return new WaitForSeconds(1f);
            yield return Vanish(m_Witch);
            m_TotoBark.Bark();
            yield return new WaitForSeconds(0.6f);
            m_TotoBark.Bark();
            yield return Conversation((Dorothy, L("ch1_dor_017")));
            SetPlayerControl(true);
        }

        const float k_SlateAppears = 0.9f;
        const float k_SlateAway = 0.95f, k_SlateHeight = 1.5f;

        void PuffOfSlateSmoke()
        {
            if (m_SlateSmoke == null)
                return;
            m_SlateSmoke.transform.position = m_Slate.transform.position;
            m_SlateSmoke.Play();
        }

        /// <summary>
        /// The slate comes out of a little smoke in the air between the Witch and Dorothy, chalk side to her, grows to its
        /// size with an ease-out, and hangs there, breathing slowly up and down, until it is stopped.
        /// </summary>
        IEnumerator ConjureSlate()
        {
            var toHer = Flat(m_Player.transform.position - m_Witch.position);
            toHer = toHer.sqrMagnitude > 0.01f ? toHer.normalized : m_Witch.forward;
            var ground = m_Witch.position - Vector3.up * FigureLift;
            var at = ground + toHer * k_SlateAway + Vector3.up * k_SlateHeight;
            var turn = Quaternion.LookRotation(toHer) * Quaternion.Euler(-6f, 0f, 0f);
            var size = m_Slate.transform.localScale;
            m_Slate.transform.SetPositionAndRotation(at, turn);
            m_Slate.transform.localScale = size * 0.01f;
            PuffOfSlateSmoke();
            AudioDirector.PlayFlat("SFX-25", 0.6f);
            yield return new WaitForSeconds(0.2f);
            m_Slate.SetActive(true);
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                float left = 1f - t / 0.6f;
                m_Slate.transform.localScale = size * (1f - left * left * left);
                yield return null;
            }
            m_Slate.transform.localScale = size;
            for (float t = 0f; ; t += Time.deltaTime)
            {
                float breath = Mathf.Sin(t * Mathf.PI * 2f / 3.4f);
                m_Slate.transform.SetPositionAndRotation(at + Vector3.up * (breath * 0.035f), turn * Quaternion.Euler(breath * 1.2f, 0f, 0f));
                yield return null;
            }
        }

        /// <summary>Her gingham, sunbonnet and the silver shoes: the Oz-clothes model takes over from the Kansas one.</summary>
        void PutOnOzClothes()
        {
            var kansas = m_Player.transform.Find("Body");
            if (m_DorothyOz != null && kansas != null)
            {
                kansas.gameObject.SetActive(false);
                m_DorothyOz.SetActive(true);
                if (m_Player.TryGetComponent<HumanoidAnimator>(out var driver))
                    driver.Configure(m_DorothyOz.GetComponent<Animator>());
                return;
            }
            if (m_DorothyBody != null && m_GinghamDress != null)
                m_DorothyBody.sharedMaterial = m_GinghamDress;
            if (m_Bonnet != null)
                m_Bonnet.SetActive(true);
        }

        /// <summary>
        /// Dorothy and the Witch turn to each other, and the Munchkins to Dorothy: every exchange is face to
        /// face (the user, 2026-10-28, after the Witch spoke to Dorothy's back). Only Dorothy's body turns;
        /// the view stays the player's.
        /// </summary>
        IEnumerator FaceEachOther()
        {
            foreach (var m in m_Munchkins)
                if (m.gameObject.activeInHierarchy)
                    StartCoroutine(Face(m, m_Player.transform.position, 0.5f));
            StartCoroutine(Face(m_Witch, m_Player.transform.position, 0.5f));
            yield return Face(m_Player.transform, m_Witch.position, 0.5f);
        }

        /// <summary>How far above the ground the story figures' pivots stand (half their capsule).</summary>
        float FigureLift => m_Witch.TryGetComponent<CapsuleCollider>(out var capsule) ? capsule.height * 0.5f : 0.74f;

        void DisableInteractions()
        {
            foreach (var target in new[] { m_DoorInside, m_DoorOutside, m_DoorReopen, m_DoorAgain, m_Washstand, m_Cupboard, m_TableShoes, m_BasketPickup, m_Corner })
                target.enabled = false;
            foreach (var target in m_LookAround)
                target.enabled = false;
        }

        /// <summary>
        /// On the big map, Dorothy's own things (her two bodies and the old bonnet box) are the World's Dorothy's,
        /// found by the names Ch1Builder gives them (BuildDorothy, DorothyOzBody); the basket is WorldRig's, and
        /// the base class already took her hand and the warm light from WorldRig.
        /// </summary>
        protected override void BindCast()
        {
            if (m_Player == null)
                return;
            var kansas = m_Player.transform.Find("Body");
            if (kansas != null)
                m_DorothyBody = kansas.GetComponent<Renderer>();
            var oz = m_Player.transform.Find("BodyOz");
            if (oz != null)
                m_DorothyOz = oz.gameObject;
            var bonnet = m_Player.transform.Find("Bonnet");
            m_Bonnet = bonnet != null ? bonnet.gameObject : null;
        }

        /// <summary>The tile came back after Chapter 1: the visitors gone, the door open, nothing left to do here.</summary>
        protected override void ApplyDoneState()
        {
            DisableInteractions();
            m_Witch.gameObject.SetActive(false);
            foreach (var m in m_Munchkins)
                m.gameObject.SetActive(false);
            m_Slate.SetActive(false);
            m_ShoesOnTable.SetActive(false);
            m_Basket.SetActive(false);
            if (m_Bread != null)
                m_Bread.SetActive(false);
            m_CornerShoes.SetActive(false);
            m_WitchFeet.SetActive(false);
            m_Door.localRotation = Quaternion.Euler(0f, 100f, 0f);
            m_DoorShut.gameObject.SetActive(false);
            StartCoroutine(InsideTheDoorOpens());
            StartCoroutine(DoorAtAnyTime());
            StartCoroutine(Villagers());
            if (!ColorGrade.GrayKansas)
                m_Grade.SetSaturation(Ch1DoorLight.k_OzSaturation);
        }

        // ---- The Munchkins at home ----

        /// <summary>How many lines each of the Munchkins at home says (Ch1.tsv ch1_vil_{n}_{line}).</summary>
        static readonly int[] k_VillagerLines = { 2, 2, 3 };

        bool m_VillagersOut;
        Transform m_VillagerTalking;
        Vector3[] m_VillagerFacing;     // the way each stands looking, as built

        /// <summary>
        /// The Munchkins at their doors (the user, 2026-10-31): out from when she locks the door, and on the big map
        /// for good once the chapter is done. F on one: he turns to her, nods and says his few lines, which move on
        /// by themselves while she walks (Musing), then looks back the way he was; as often as she likes. A story
        /// line already showing comes first: F then does nothing.
        /// </summary>
        IEnumerator Villagers()
        {
            if (m_VillagersOut || m_Villagers == null || m_Villagers.Length == 0)
                yield break;
            m_VillagersOut = true;
            m_VillagerFacing = new Vector3[m_Villagers.Length];
            for (int i = 0; i < m_Villagers.Length; i++)
                m_VillagerFacing[i] = m_Villagers[i].transform.parent.forward;
            Interactable chosen = null;
            void OnTalk(Interactable which) => chosen = which;
            foreach (var spot in m_Villagers)
            {
                spot.transform.parent.gameObject.SetActive(true);
                spot.enabled = true;
                spot.Interacted += OnTalk;
            }
            StartCoroutine(VillagersFidget());
            while (true)
            {
                chosen = null;
                yield return new WaitUntil(() => chosen != null);
                int index = System.Array.IndexOf(m_Villagers, chosen);
                if (index < 0 || m_Hud.Talking)
                    continue;
                var figure = chosen.transform.parent;
                chosen.enabled = false;
                m_VillagerTalking = figure;
                yield return Face(figure, m_Player.transform.position);
                StartCoroutine(Bow(figure, 12f, 0.7f));
                int count = k_VillagerLines[Mathf.Min(index, k_VillagerLines.Length - 1)];
                var lines = new (LocalizedString, LocalizedString)[count];
                for (int n = 0; n < count; n++)
                    lines[n] = (Munchkin, L($"ch1_vil_{index + 1}_{n + 1}"));
                yield return Musing(4f, lines);
                yield return Face(figure, figure.position + m_VillagerFacing[index], 0.6f);
                m_VillagerTalking = null;
                chosen.enabled = true;
            }
        }

        /// <summary>
        /// Small things while they wait: the second Munchkin looks about him now and then, the third nods to himself;
        /// the first just stands. Never the one she is talking to.
        /// </summary>
        IEnumerator VillagersFidget()
        {
            var figures = new Transform[m_Villagers.Length];
            for (int i = 0; i < figures.Length; i++)
                figures[i] = m_Villagers[i].transform.parent;
            var next = new float[figures.Length];
            for (int i = 0; i < next.Length; i++)
                next[i] = Time.time + Random.Range(2f, 6f);
            while (true)
            {
                for (int i = 1; i < figures.Length; i++)
                {
                    var figure = figures[i];
                    if (Time.time < next[i] || figure == m_VillagerTalking || !figure.gameObject.activeInHierarchy)
                        continue;
                    if (i == 1)
                    {
                        var glance = Quaternion.Euler(0f, Random.Range(-35f, 35f), 0f) * m_VillagerFacing[i];
                        StartCoroutine(Face(figure, figure.position + glance, 1.2f));
                        next[i] = Time.time + Random.Range(4f, 7f);
                    }
                    else
                    {
                        StartCoroutine(Bow(figure, 8f, 0.8f));
                        next[i] = Time.time + Random.Range(5f, 9f);
                    }
                }
                yield return null;
            }
        }

        /// <summary>Onto the yellow brick road, then away along it until out of sight (the user, 2026-10-28).</summary>
        IEnumerator LeaveByTheRoad(Transform munchkin, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (m_Road == null)
            {
                yield return WalkTo(munchkin, m_TreeLine.position, 1.3f, disableAtEnd: true);
                yield break;
            }
            float along = Mathf.Max(0f, m_Road.Locate(munchkin.position, out _));
            yield return WalkTo(munchkin, m_Road.PointAt(along + 2f), 1.3f);
            // Then bend by bend down the middle of the road, never cutting across the grass (the user, 2026-10-28).
            // Once she has gone in to get ready they are simply gone (the user, 2026-10-29).
            for (float d = along + 4f; d < along + 45f && !InHouse(m_Player.transform.position); d += 2f)
                yield return WalkTo(munchkin, m_Road.PointAt(d), 1.3f, followNavMesh: false);
            munchkin.gameObject.SetActive(false);
        }

        IEnumerator Weep()
        {
            var rests = new Quaternion[m_Munchkins.Length];
            for (int i = 0; i < m_Munchkins.Length; i++)
                rests[i] = m_Munchkins[i].localRotation;
            try
            {
                for (float t = 0f; ; t += Time.deltaTime)
                {
                    for (int i = 0; i < m_Munchkins.Length; i++)
                        m_Munchkins[i].localRotation = rests[i] * Quaternion.Euler(10f + 4f * Mathf.Sin(t * 7f + i), 0f, 0f);
                    yield return null;
                }
            }
            finally
            {
                for (int i = 0; i < m_Munchkins.Length; i++)
                    m_Munchkins[i].localRotation = rests[i];
            }
        }

        /// <summary>
        /// "She whirled around on her left heel three times, and straightway disappeared": in a wisp of pale smoke
        /// (the user, 2026-10-29: the spinning and shrinking looked comic). The puff blooms round her, she is gone
        /// inside it, and it rises and thins away.
        /// </summary>
        IEnumerator Vanish(Transform who)
        {
            AudioDirector.PlayAt("SFX-34_vanish_a", who.position, 0.8f);   // the air stirs
            if (m_WitchSmoke != null)
            {
                m_WitchSmoke.transform.position = who.position - Vector3.up * FigureLift;
                m_WitchSmoke.Play();
            }
            yield return new WaitForSeconds(0.25f);
            // Hidden while the smoke is thickest.
            var scale = who.localScale;
            for (float t = 0f; t < 0.25f; t += Time.deltaTime)
            {
                who.localScale = scale * Mathf.Lerp(1f, 0.85f, t / 0.25f);
                yield return null;
            }
            who.gameObject.SetActive(false);
            who.localScale = scale;
            AudioDirector.PlayAt("SFX-34_vanish_b", who.position, 0.7f);   // a warm chord where she was
            yield return new WaitForSeconds(1.2f);
        }

        // ---- 1-7 ----

        IEnumerator GetReady(Interactable which)
        {
            if (which == m_Washstand)
            {
                // Washing, she finds the round, shining mark the kiss left (an illustrated page, not 3D).
                SetPlayerControl(false);    // for the page and the change of clothes (D-6: no longer than that)
                AudioDirector.PlayAt("SFX-09", which.transform.position, 0.6f);
                yield return m_Hud.ShowNarration(null, new LocalizedString[] { null }, new Texture[] { m_KissArt });     // the mark is in the picture, and she says it next (N-18)
                yield return m_Hud.FadeTo(1f, 0.6f);
                AudioDirector.PlayFlat("SFX-23", 0.8f);
                PutOnOzClothes();
                yield return new WaitForSeconds(0.4f);
                yield return m_Hud.FadeTo(0f, 0.6f);
                SetPlayerControl(true);
                yield return Musing(4.5f, (Dorothy, L("ch1_dor_018")));
            }
            else if (which == m_Cupboard)
            {
                AudioDirector.PlayAt("SFX-03", which.transform.position, 0.7f);
                if (m_Bread != null)
                    m_Bread.SetActive(false);
                Bag.Add(Bag.Bread);     // "she took some bread from the cupboard": the one thing the bag holds from the start
            }
            else if (which == m_TableShoes)
            {
                SetTheShoesDown();
                yield return Musing(4.5f, (Dorothy, L("ch1_dor_019")), (Dorothy, L("ch1_dor_020")));
                SetPlayerControl(false);    // just for the fade
                yield return m_Hud.FadeTo(1f, 0.5f);
                m_ShoesOnTable.SetActive(false);
                AudioDirector.PlayFlat("SFX-10", 0.7f);
                yield return new WaitForSeconds(0.3f);
                yield return m_Hud.FadeTo(0f, 0.5f);
                SetPlayerControl(true);
                yield return Musing(4.5f, (null, L("ch1_narr_shoes")));
            }
        }

        // ---- 1-8 ----

        /// <summary>
        /// Close and lock the door. If Toto is still inside, he's shut in: the achievement, then open
        /// the door again until he's out. Rescuing him that way ends in a small extra scene: he whines,
        /// and Dorothy says sorry before they set off.
        /// </summary>
        IEnumerator LockTheDoor()
        {
            bool rescued = false;
            m_Hud.SetObjective(L("ch1_obj_lock"));
            while (true)
            {
                yield return WaitForInteractOutside(m_DoorOutside);
                m_DoorOpenedInside = false;
                AudioDirector.PlayAt("SFX-11_door_close", m_Door.position);
                yield return RotateLocal(m_Door, Quaternion.identity, 0.6f);
                m_DoorShut.gameObject.SetActive(true);
                if (!TotoInHouse())
                    break;

                // Toto is on the wrong side of the door.
                m_TotoBark.Bark();
                if (GameSettings.UnlockAchievement("door_dog"))
                    StartCoroutine(m_Hud.ShowAchievement(UI("ach_door_dog")));
                m_Hud.SetObjective(L("ch1_obj_letout"));
                StartCoroutine(Musing(4.5f, (Dorothy, L("ch1_dor_oops"))));
                yield return new WaitForSeconds(0.5f);
                m_TotoBark.Bark();
                StartCoroutine(TotoWhinesInside());
                // Let out from outside, or (should she be in there with him) opened from inside: either way it is open.
                yield return WaitForInteractOutside(m_DoorReopen, () => m_DoorOpenedInside);
                if (!m_DoorOpenedInside)
                    yield return OpenTheDoor();
                // He trots straight out to her.
                m_Toto.MoveTo(m_Player.transform.position, run: true);
                yield return WaitUntilOrTimeout(() => !TotoInHouse(), 6f);
                m_Toto.Follow(m_Player.transform);
                rescued = true;
                m_Hud.SetObjective(L("ch1_obj_lock"));
            }
            AudioDirector.PlayAt("SFX-35", m_Door.position, 0.8f);     // the lock clicks
            m_Hud.ClearObjective();

            if (rescued)
            {
                // A sad little whine; she says sorry, and he wags again. All while she can walk (D-6).
                m_Toto.Stay();
                AudioDirector.PlayAt("SFX-08", m_Toto.transform.position, 0.9f);
                if (m_TotoAnim != null)
                    m_TotoAnim.SetSitting(true);
                yield return Musing(4.5f, (Dorothy, L("ch1_dor_sorry")));
                if (m_TotoAnim != null)
                {
                    m_TotoAnim.SetSitting(false);
                    m_TotoAnim.WagFor(2f);
                }
                m_TotoBark.Bark();
                m_Toto.Follow(m_Player.transform);
                yield return Musing(4.5f, (Dorothy, L("ch1_dor_sorry2")));
            }
        }

        /// <summary>
        /// How far beyond the walls' inner faces she must stand to count as outside the door (m): past the logs and
        /// the doorway itself, so the door never shuts on her or with her inside.
        /// </summary>
        const float k_OutsideTheDoor = 0.5f;

        bool m_DoorOpenedInside;

        bool PlayerOutside() => !InHouse(m_Player.transform.position, k_OutsideTheDoor);

        /// <summary>
        /// Like WaitForInteract, but the spot only answers while she is outside the house: the outside spots are
        /// 1.1 m from the door leaf and the reach ignores walls, so from just inside (or the doorway) she could
        /// lock herself in (the user, 2026-11-01). Ends early if <paramref name="instead"/> comes true.
        /// </summary>
        IEnumerator WaitForInteractOutside(Interactable target, System.Func<bool> instead = null)
        {
            bool done = false;
            void OnInteracted(Interactable _) => done = true;
            target.Interacted += OnInteracted;
            Mark(target.transform);
            while (!done && !YBR.Core.DebugSkip.Pressed && (instead == null || !instead()))
            {
                target.enabled = PlayerOutside();
                yield return null;
            }
            Unmark(target.transform);
            target.Interacted -= OnInteracted;
            target.enabled = false;
        }

        /// <summary>From the moment she is in the doorway: the first line waits until the picture has settled.</summary>
        const float k_FirstLineAfterDoor = Ch1DoorLight.k_End + 0.6f;

        /// <summary>In the room's space, how far towards the door counts as in the doorway: past where she can stand with it shut, and how wide.</summary>
        const float k_DoorwayZ = -2.75f, k_DoorwayHalfWidth = 1f;

        /// <summary>The door's own music hands over to the meadow's under its tail.</summary>
        const float k_MeadowMusicAfterDoor = 9f, k_MeadowMusicFade = 6f;

        /// <summary>How close the camera stands behind her for the first look.</summary>
        const float k_RevealRadius = 3.6f;

        static bool Skipping => YBR.UI.Hud.SceneSkipping || YBR.UI.Hud.SkipMode;

        bool InTheDoorway(Vector3 point)
        {
            var local = m_House.InverseTransformPoint(point);
            return local.z < k_DoorwayZ && Mathf.Abs(local.x) < k_DoorwayHalfWidth;
        }

        /// <summary>
        /// The most important moment of the game (docs/QUALITY_BAR.md). The door opens on a pale, overexposed doorway and she
        /// walks out through it herself, keys and view hers throughout (N-72: no moving her by magic; D-6). Toto runs ahead.
        /// Her own step into the doorway sets it off: the light climbs to white with the door's music as she goes through,
        /// and as it falls Oz comes up filling the whole picture, with her small before it.
        /// </summary>
        IEnumerator ThroughTheDoor()
        {
            bool stepping = false;
            StartCoroutine(m_DoorLight.Play(() => stepping));
            StartCoroutine(TotoRunsOut());
            while (!InTheDoorway(m_Player.transform.position) && !Skipping)
                yield return null;
            stepping = true;
            AudioDirector.PlayFlat("MUS-07_door_light", 0.9f);
            StartCoroutine(MeadowMusicAfterTheDoor());
            Sound?.SetIndoors(false);
            Sound?.SetAmbience(AudioDirector.Ambience.Oz);
            bool drawnBack = false, reset = false;
            for (float t = 0f; t < k_FirstLineAfterDoor && !Skipping; t += Time.deltaTime)
            {
                if (!drawnBack && t >= Ch1DoorLight.k_Rise)     // inside the white
                {
                    drawnBack = true;
                    m_Look.SetRadius(k_RevealRadius);
                }
                if (!reset && t >= Ch1DoorLight.k_End)
                {
                    reset = true;
                    m_Look.ResetRadius();
                }
                yield return null;
            }
            m_Look.ResetRadius();
        }

        /// <summary>Where Toto sniffs at the door in the room's space: beside it, not in her way (QUALITY_BAR B5). How long after she wakes he goes.</summary>
        static readonly Vector3 k_TotoSniffs = new(1.2f, 0f, -1.5f);
        const float k_TotoGoesToDoorAfter = 2.5f;

        /// <summary>He has smelled something: at the door, nosing at it and wagging, as ch1_hint_door says, until it opens.</summary>
        IEnumerator TotoAtTheDoor()
        {
            yield return new WaitForSeconds(k_TotoGoesToDoorAfter);
            m_Toto.MoveTo(m_House.TransformPoint(k_TotoSniffs), run: false);
            yield return WaitUntilOrTimeout(() => m_Toto.HasArrived, 8f);
            m_Toto.Stay();
            while (true)
            {
                yield return Face(m_Toto.transform, m_Door.position, 0.5f);
                if (m_TotoAnim != null)
                    m_TotoAnim.WagFor(1.5f);
                yield return new WaitForSeconds(3.5f);
                yield return Face(m_Toto.transform, m_Player.transform.position, 0.5f);
                yield return new WaitForSeconds(1.5f);
            }
        }

        /// <summary>Out of the open door ahead of her and waiting on the grass, until she is out too.</summary>
        IEnumerator TotoRunsOut()
        {
            yield return new WaitForSeconds(Ch1DoorLight.k_DoorSeconds * 0.6f);     // the door's obstacle has gone from the NavMesh
            m_Toto.MoveTo(m_DoorReveal.position + m_DoorReveal.right * 1.1f + m_DoorReveal.forward * 0.3f, run: true);
            while (!PlayerOutside())
                yield return null;
            m_Toto.Follow(m_Player.transform);
        }

        IEnumerator MeadowMusicAfterTheDoor()
        {
            for (float t = 0f; t < k_MeadowMusicAfterDoor && !YBR.UI.Hud.SceneSkipping && !YBR.UI.Hud.SkipMode; t += Time.deltaTime)
                yield return null;
            Sound?.PlayMusic("MUS-02", k_MeadowMusicFade);       // until the Over the Rainbow arrangement arrives
        }

        IEnumerator OpenTheDoor()
        {
            AudioDirector.PlayAt("SFX-11_door_open", m_Door.position);
            m_DoorShut.gameObject.SetActive(false);
            yield return RotateLocal(m_Door, Quaternion.Euler(0f, 100f, 0f), 0.6f);
        }

        /// <summary>
        /// Inside, the door always opens (the user, 2026-11-01: "inside the house you can always open the door, unless
        /// I say otherwise"): whenever it is shut and she is in the house, the inside spot offers to open it, at any
        /// point of the chapter after its first opening. The story carries on as before; she can go out and lock it.
        /// </summary>
        IEnumerator InsideTheDoorOpens()
        {
            bool opening = false;
            void OnInteracted(Interactable _)
            {
                if (!opening)
                    StartCoroutine(Open());
            }
            IEnumerator Open()
            {
                opening = true;
                m_DoorInside.enabled = false;
                m_DoorOpenedInside = true;
                yield return OpenTheDoor();
                opening = false;
            }
            m_DoorInside.Interacted += OnInteracted;
            while (true)
            {
                m_DoorInside.enabled = !opening && m_DoorShut.gameObject.activeSelf && InHouse(m_Player.transform.position);
                yield return null;
            }
        }

        const float k_TotoStaysWithin = 2.6f, k_TotoSitsBeside = 1.3f;

        /// <summary>
        /// While the Witch talks Toto stays beside Dorothy and listens (the user, 2026-11-02: "he can't run about, he
        /// should be listening too, just moving a little"): he sits, wags, looks at who is there, takes a step or two.
        /// If she walks off he trots after her and settles again.
        /// </summary>
        IEnumerator TotoListens()
        {
            m_Toto.Stay();
            int beat = 0;
            while (true)
            {
                var her = m_Player.transform.position;
                var toHer = Flat(her - m_Toto.transform.position);
                if (toHer.magnitude > k_TotoStaysWithin)
                {
                    if (m_TotoAnim != null)
                        m_TotoAnim.SetSitting(false);
                    var beside = her - toHer.normalized * k_TotoSitsBeside + Vector3.Cross(Vector3.up, toHer.normalized) * 0.5f;
                    m_Toto.MoveTo(beside, run: false);
                    yield return WaitUntilOrTimeout(() => m_Toto.HasArrived, 6f);
                    m_Toto.Stay();
                    continue;
                }
                switch (beat++ % 4)
                {
                    case 0:     // looks at Dorothy and sits
                        yield return Face(m_Toto.transform, her, 0.5f);
                        if (m_TotoAnim != null)
                            m_TotoAnim.SetSitting(true);
                        break;
                    case 1:     // wags, sitting
                        if (m_TotoAnim != null)
                            m_TotoAnim.WagFor(2.2f);
                        break;
                    case 2:     // gets up and looks at the Witch
                        if (m_TotoAnim != null)
                            m_TotoAnim.SetSitting(false);
                        if (m_Witch.gameObject.activeInHierarchy)
                            yield return Face(m_Toto.transform, m_Witch.position, 0.6f);
                        break;
                    default:    // a step or two, staying by her
                        var step = m_Toto.transform.position + Quaternion.Euler(0f, 37f * beat, 0f) * Vector3.forward * 0.45f;
                        if (Flat(step - her).magnitude < k_TotoStaysWithin - 0.3f)
                        {
                            m_Toto.MoveTo(step, run: false);
                            yield return WaitUntilOrTimeout(() => m_Toto.HasArrived, 2f);
                            m_Toto.Stay();
                        }
                        break;
                }
                yield return new WaitForSeconds(2.2f + beat % 3);
            }
        }

        const float k_TotoFreedFrom = 14f;

        /// <summary>
        /// Once the story is past the lock the door is hers to open and shut whenever she comes by, also after the chapter
        /// (the user, 2026-11-02: "the door can open at any time, so players can go back for the achievement"). From outside
        /// F opens it or closes it; shutting Toto in earns the achievement. Inside, InsideTheDoorOpens opens it. If she walks
        /// away with Toto still shut in, the door opens by itself out of her sight, so he is never lost.
        /// </summary>
        IEnumerator DoorAtAnyTime()
        {
            bool busy = false;
            IEnumerator Open()
            {
                busy = true;
                yield return OpenTheDoor();
                busy = false;
            }
            IEnumerator Close()
            {
                busy = true;
                AudioDirector.PlayAt("SFX-11_door_close", m_Door.position);
                yield return RotateLocal(m_Door, Quaternion.identity, 0.6f);
                m_DoorShut.gameObject.SetActive(true);
                AudioDirector.PlayAt("SFX-35", m_Door.position, 0.8f);
                if (m_Toto != null && TotoInHouse())
                {
                    m_TotoBark.Bark();
                    if (GameSettings.UnlockAchievement("door_dog"))
                        StartCoroutine(m_Hud.ShowAchievement(UI("ach_door_dog")));
                    StartCoroutine(TotoWhinesInside());
                }
                busy = false;
            }
            void OnOpen(Interactable _)
            {
                if (!busy)
                    StartCoroutine(Open());
            }
            void OnClose(Interactable _)
            {
                if (!busy)
                    StartCoroutine(Close());
            }
            m_DoorAgain.Interacted += OnOpen;
            m_DoorOutside.Interacted += OnClose;
            while (true)
            {
                bool shut = m_DoorShut.gameObject.activeSelf;
                bool outside = PlayerOutside();
                m_DoorAgain.enabled = !busy && shut && outside;
                m_DoorOutside.enabled = !busy && !shut && outside;
                if (!busy && shut && m_Toto != null && TotoInHouse() && Flat(m_Player.transform.position - m_Door.position).magnitude > k_TotoFreedFrom)
                {
                    StartCoroutine(Open());
                    m_Toto.Follow(m_Player.transform);
                }
                yield return null;
            }
        }

        /// <summary>Shut in, he whines softly behind the door every few seconds until it opens (N-84).</summary>
        IEnumerator TotoWhinesInside()
        {
            yield return new WaitForSeconds(2f);
            while (m_DoorShut.gameObject.activeSelf && TotoInHouse())
            {
                AudioDirector.PlayAt("SFX-08", m_Toto.transform.position, 0.5f);
                yield return new WaitForSeconds(Random.Range(4f, 7f));
            }
        }

        /// <summary>Is Toto inside the house's four walls?</summary>
        bool TotoInHouse() => InHouse(m_Toto.transform.position);

        bool InHouse(Vector3 point, float margin = 0f)
        {
            var local = m_House.InverseTransformPoint(point);
            return Mathf.Abs(local.x) < 3.45f + margin && Mathf.Abs(local.z) < 2.95f + margin;
        }

        /// <summary>
        /// Toto keeps at her heel in the little house (CompanionFollower.Spread 0) and strolls about her
        /// outdoors (PartyStroll, 2026-10-28), as long as this chapter is playing.
        /// </summary>
        IEnumerator TotoCloseIndoors()
        {
            // Switched only when it is plainly one or the other, and held at least a second: flipping between the
            // two ways of following every frame at the door left him jittering under her skirt (the user, 2026-10-29).
            bool close = true;
            float held = 0f;
            m_Toto.Spread = 0f;
            while (true)
            {
                held += Time.deltaTime;
                bool inside = InHouse(m_Player.transform.position, -0.3f) || InHouse(m_Toto.transform.position, -0.3f);
                bool wellOutside = !InHouse(m_Player.transform.position, 1.5f) && !InHouse(m_Toto.transform.position, 1.5f);
                if (held > 1f && (close ? wellOutside : inside))
                {
                    close = !close;
                    held = 0f;
                    m_Toto.Spread = close ? 0f : 1f;
                }
                yield return null;
            }
        }

        // ---- 1-9 ----

        /// <summary>How far along the winding yellow brick road a point is (metres from its start), or -1 off it.</summary>
        float AlongRoad(Vector3 point)
        {
            if (m_Road == null)
                return -1f;
            float along = m_Road.Locate(point, out float across);
            return across <= m_RoadHalfWidth ? along : -1f;
        }

        /// <summary>How long she may look for the road before Toto goes and stands on it (s).</summary>
        const float k_TotoShowsTheRoadAfter = 20f;

        /// <summary>On the yellow road and looking back at her, as ch1_hint_road says.</summary>
        IEnumerator TotoOnTheRoad()
        {
            m_Toto.MoveTo(m_RoadStart.position, run: true);
            yield return WaitUntilOrTimeout(() => m_Toto.HasArrived, 30f);
            m_Toto.Stay();
            m_TotoBark.Bark();
            while (true)
            {
                yield return Face(m_Toto.transform, m_Player.transform.position, 0.4f);
                yield return new WaitForSeconds(1.2f);
            }
        }

        IEnumerator FindTheRoad()
        {
            bool warned = false;
            float looking = 0f;
            Coroutine totoGoes = null;
            yield return WaitWithHint(() =>
            {
                var position = m_Player.transform.position;
                looking += Time.deltaTime;
                if (totoGoes == null && looking > k_TotoShowsTheRoadAfter)
                    totoGoes = StartCoroutine(TotoOnTheRoad());
                // Off on one of the other two paths: Toto barks to call her back.
                if (!warned && PlanarDistance(position, m_RoadStart.position) > 16f && AlongRoad(position) < 0f)
                {
                    warned = true;
                    m_TotoBark.Bark();
                    m_Hud.Say(UI("spk_hint"), L("ch1_hint_wrongway"));
                }
                return AlongRoad(position) >= 0f;
            }, L("ch1_hint_road"));
            if (totoGoes != null)
            {
                StopCoroutine(totoGoes);
                m_Toto.Follow(m_Player.transform);
            }
        }
    }
}
