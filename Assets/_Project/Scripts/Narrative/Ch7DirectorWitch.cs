using System.Collections;
using UnityEngine;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;

namespace YBR.Narrative
{
    /// <summary>
    /// The fight with the Witch (the outline's stage 5, docs/chapters/ch7_battle_hooks.md). All with F, whichever is the thing to do: with water and near her, throw it; at the well with none, hold to draw; hurt, with bread, eat.
    /// Water she brought ends it at once with the hidden achievement; water drawn here takes about 40 s with the Witch at her back, and ends it just the same. Hearts gone, back to the start of the fight with what she carries.
    /// </summary>
    public partial class Ch7Director
    {
        [Header("The fight")]
        [SerializeField] WitchBoss m_Boss;
        [SerializeField] BattleHearts m_Hearts;
        [SerializeField] Interactable m_PickShoe;
        [SerializeField] Interactable m_SweepOut;
        [SerializeField] GameObject m_Puddle;
        [SerializeField] GameObject m_WitchClothes;
        [SerializeField] ParticleSystem m_Splash;

        const float k_DrawSeconds = 40f, k_DrawReach = 2.6f, k_ThrowReach = 5f;
        const int k_BreadHearts = 2;

        bool m_WitchFight, m_Thrown, m_PailFull;
        float m_Drawn;
        string m_Shown;

        void ResetWitchFight()
        {
            m_WitchFight = false;
            BattleBag.InTheFight = null;
            m_Thrown = false;
            m_PailFull = false;
            m_Drawn = 0f;
            m_Shown = null;
            if (m_Boss != null)
                m_Boss.Stop();
            if (m_Hearts != null)
                m_Hearts.Hide();
            if (m_Puddle != null)
                m_Puddle.SetActive(false);
            if (m_WitchClothes != null)
                m_WitchClothes.SetActive(false);
            if (m_PickShoe != null)
                m_PickShoe.enabled = false;
            if (m_SweepOut != null)
                m_SweepOut.enabled = false;
        }

        IEnumerator TheWitch()
        {
            SetDay(0.75f);
            yield return m_Hud.FadeTo(0f, 1f);
            // Book, chapter XII: the iron bar across the kitchen floor, invisible, and one shoe.
            yield return Conversation((WitchName, L("ch7_witch_bar")));
            yield return Bow(m_Player.transform, 40f, 0.7f);
            AudioDirector.PlayAt("SFX-99", m_Player.transform.position, 0.9f);
            m_CameraFx.Shake(0.05f, 0.25f);
            yield return Conversation((WitchName, L("ch7_witch_shoe")), (Dorothy, L("ch7_dor_shoe")), (WitchName, L("ch7_witch_mine")));

            m_Hearts.Show(HudOrder() - 1);
            Sound?.PlayMusic(k_BattleTune, 2f);
            while (true)
            {
                m_Hearts.Fill();
                m_Thrown = false;
                m_Drawn = 0f;
                m_PailFull = false;
                m_Shown = null;
                m_Boss.Begin(m_Player.transform);
                SetPlayerControl(true);
                m_WitchFight = true;
                BattleBag.InTheFight = WaterFromTheBag;
                while (!m_Thrown && !m_Hearts.Empty)
                    yield return null;
                m_WitchFight = false;
                BattleBag.InTheFight = null;
                m_Boss.Stop();
                SetPlayerControl(false);
                if (m_Thrown)
                    break;
                // No more hearts: from the start of the fight, carrying what she carries.
                m_Hud.Say(null, L("ch7_narr_witch_again"), 2.5f);
                yield return m_Hud.FadeTo(1f, 0.5f);
                Put(m_Player.transform, k_KitchenDoor, 180f);
                m_Witch.position = OnGround(k_KitchenDoor + new Vector3(0f, 0f, -3.4f));
                m_Witch.rotation = Quaternion.identity;
                yield return new WaitForSeconds(0.6f);
                yield return m_Hud.FadeTo(0f, 0.5f);
            }
            m_Hud.ClearObjective();
            m_Hearts.Hide();
            yield return Melts();
        }

        /// <summary>
        /// N-195 ①: a move that catches her costs a heart. Nothing did before: the Witch's Caught only played a sound, so her attacks never hurt. A short shake with it;
        /// the hearts' own grace keeps one move from taking two.
        /// </summary>
        void WitchCaughtHer(WitchBoss.Move move)
        {
            if (!m_WitchFight || !m_Hearts.Lose())
                return;
            m_CameraFx.Shake(move == WitchBoss.Move.Umbrella ? 0.07f : 0.05f, 0.25f);
        }

        int HudOrder()
        {
            var canvas = m_Hud.GetComponentInParent<Canvas>();
            return canvas != null ? canvas.sortingOrder : 0;
        }

        void TickWitchFight()
        {
            if (m_Hearts != null)
                m_Hearts.Tick(Time.deltaTime);
            if (!m_WitchFight)
                return;
            m_Boss.Tick(Time.deltaTime);
            var her = m_Player.transform.position;
            // The pail she brought says nothing here: it goes over from the bag or not at all (N-170).
            bool water = m_PailFull;
            bool nearWitch = PlanarDistance(her, m_Witch.position) <= k_ThrowReach;
            bool nearWell = PlanarDistance(her, k_Well) <= k_DrawReach;
            bool pressed = GameInput.Interact.WasPressedThisFrame();
            if (water && nearWitch && pressed)
            {
                ThrowTheWater(false);
                return;
            }
            if (!water)
            {
                // The rope is heavy: let go and the pail slides back, slowly.
                PumpWhileDrawing(nearWell && GameInput.Interact.IsPressed());
                m_Drawn = nearWell && GameInput.Interact.IsPressed()
                    ? m_Drawn + Time.deltaTime
                    : Mathf.Max(0f, m_Drawn - Time.deltaTime * 0.5f);
                if (m_Drawn >= k_DrawSeconds)
                {
                    m_PailFull = true;
                    AudioDirector.PlayAt("SFX-103", k_Well, 1f);
                }
            }
            if (pressed && !(nearWell && !water) && Bag.Has(Bag.Bread) && m_Hearts.Hearts < BattleHearts.Most)
            {
                BattleBag.EatBread(out bool eaten);
                TakeAchievement("bread_heal", eaten);
                m_Hearts.Heal(k_BreadHearts);
                AudioDirector.PlayFlat("SFX-105", 0.9f);
            }
            ShowWitchObjective(water, nearWitch);
        }

        void ShowWitchObjective(bool water, bool nearWitch)
        {
            string line = water ? (nearWitch ? "ch7_obj_throw" : "ch7_obj_go_throw") : m_Drawn > 0f ? "ch7_obj_drawing" : "ch7_obj_well";
            int percent = Mathf.FloorToInt(m_Drawn / k_DrawSeconds * 100f);
            string shown = line + percent;
            if (shown == m_Shown)
                return;
            m_Shown = shown;
            m_Hud.SetObjective(L(line), value => string.Format(value, percent));
        }

        BattleBag.WaterUse WaterFromTheBag()
        {
            if (PlanarDistance(m_Player.transform.position, m_Witch.position) > k_ThrowReach)
                return BattleBag.WaterUse.TooFar;
            ThrowTheWater(true);
            return BattleBag.WaterUse.Thrown;
        }

        void ThrowTheWater(bool brought)
        {
            if (brought)
            {
                BattleBag.ThrowWater(out bool newly);
                TakeAchievement("water_witch", newly);
            }
            m_PailFull = false;
            m_Thrown = true;
        }

        /// <summary>The bright moment: the water leaves her hands, the sound empties out, and the Witch goes down. The camera stays the player's (ch7_plan.md); the light does it.</summary>
        IEnumerator Melts()
        {
            yield return Face(m_Player.transform, m_Witch.position, 0.2f);
            yield return Face(m_Witch, m_Player.transform.position, 0.1f);
            var to = m_Witch.position + Vector3.up * 0.9f;
            if (m_Splash != null)
            {
                m_Splash.transform.position = m_Player.transform.position + Vector3.up * 1.1f + (to - m_Player.transform.position).WithoutY().normalized * 0.5f;
                m_Splash.transform.rotation = Quaternion.LookRotation((to - m_Splash.transform.position).normalized);
                m_Splash.Emit(160);
            }
            AudioDirector.PlayAt("SFX-101", to, 1f);
            Sound?.PlayMusic(null, 0.3f);
            var brightest = StartCoroutine(DayTo(0.75f, 1f, 1.5f));
            yield return new WaitForSeconds(0.9f);
            yield return Conversation((WitchName, L("ch7_witch_see")), (Dorothy, L("ch7_dor_sorry")), (WitchName, L("ch7_witch_know")), (Dorothy, L("ch7_dor_how")), (WitchName, L("ch7_witch_melt")));
            StopCoroutine(brightest);
            var start = m_Witch.localScale;
            var standing = m_Witch.position;
            AudioDirector.PlayAt("SFX-102", m_Witch.position + Vector3.up * 0.5f, 1f);
            m_Puddle.SetActive(true);
            m_Puddle.transform.position = OnGround(m_Witch.position) + Vector3.up * 0.005f;
            m_Puddle.transform.localScale = new Vector3(0.1f, 0.005f, 0.1f);
            for (float t = 0f; t < 3.2f; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / 3.2f);
                // She grows smaller and sinks into the water spreading round her: nothing else.
                m_Witch.localScale = start * (1f - 0.7f * k);
                m_Witch.position = standing + Vector3.down * (0.45f * k * k);
                m_Puddle.transform.localScale = new Vector3(0.1f + 1.6f * k, 0.005f, 0.1f + 1.6f * k);
                yield return null;
            }
            m_Witch.gameObject.SetActive(false);
            m_Witch.position = standing;
            m_WitchClothes.SetActive(true);
            Sound?.PlayMusic(k_VictoryTune, 2f);
            m_WitchClothes.transform.position = new Vector3(m_Witch.position.x, 0.1f, m_Witch.position.z);
            yield return new WaitForSeconds(0.8f);
            SetPlayerControl(true);
            m_PickShoe.transform.position = m_Puddle.transform.position + Vector3.up * 0.3f;
            m_SweepOut.transform.position = m_Puddle.transform.position + Vector3.up * 0.3f;
            m_Hud.SetObjective(L("ch7_obj_shoe"));
            yield return WaitForInteract(m_PickShoe, L("ch7_hint_shoe"));
            m_Hud.SetObjective(L("ch7_obj_sweep"));
            yield return WaitForInteract(m_SweepOut, L("ch7_hint_sweep"));
            SetPlayerControl(false);
            m_Hud.ClearObjective();
            yield return Bow(m_Player.transform, 20f, 0.8f);
            m_Puddle.SetActive(false);
            m_WitchClothes.SetActive(false);
            yield return Monologue((Dorothy, L("ch7_dor_free_now")));
            yield return m_Hud.FadeTo(1f, 1.2f);
        }
    }
}
