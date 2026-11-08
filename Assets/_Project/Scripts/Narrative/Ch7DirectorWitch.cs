using System.Collections;
using TMPro;
using UnityEngine;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;

namespace YBR.Narrative
{
    /// <summary>
    /// The fight with the Witch (the outline's stage 5, docs/chapters/ch7_battle_hooks.md; round 8, N-195 and N-196). At the kitchen door she asks for the silver shoes and promises Kansas:
    /// Dorothy gives them (and is struck by her magic anyway) or keeps them, an achievement either way. Then the Witch casts and the west yard rises into a maze: she stands on her dais in
    /// the middle, the water is in the rain barrel at the far end. All with F, whichever is the thing to do: with water and near her, throw it; at the barrel with none, hold to fill; hurt, with
    /// bread, eat. Water she brought ends it at once with the hidden achievement. Hearts gone, back to the maze's entrance with what she carries. When she has melted the walls go down.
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
        [SerializeField] GameObject m_WitchShoes;
        [SerializeField] ParticleSystem m_Splash;
        [SerializeField] Ch7Maze m_Maze;
        [Tooltip("Dorothy's bodies with the silver shoes and in her stockings, each with the bonnet and bare-headed (N-196: she may give the Witch the shoes).")]
        [SerializeField] Mesh[] m_ShoeBodies, m_StockingBodies;

        const float k_FillSeconds = 8f, k_FillReach = 1.9f, k_ThrowReach = 5f;
        // N-212: the maze's camera: this far out (the default is 5.5) and this many degrees wider.
        const float k_MazeRadius = 9f, k_MazeWider = 8f;
        // N-208: how long into the fight before "press O to skip" shows (at once after a lost round).
        const float k_SkipFightHintAfter = 90f;
        Coroutine m_MazeFov;
        float m_FovWas;
        const int k_BreadHearts = 2;

        bool m_WitchFight, m_Thrown, m_PailFull, m_ShoesGiven;
        // N-232: what the fight's marker is on now (the well, then the Witch); null for none.
        Transform m_FightMark;
        float m_Drawn;
        string m_Shown;
        Ch7Choice m_Choice;

        void ResetWitchFight()
        {
            m_WitchFight = false;
            BattleBag.InTheFight = null;
            m_Thrown = false;
            m_PailFull = false;
            m_Drawn = 0f;
            m_Shown = null;
            if (m_Boss != null)
            {
                m_Boss.Stop();
                m_Boss.Rooted = false;
            }
            if (m_Hearts != null)
                m_Hearts.Hide();
            if (m_Puddle != null)
                m_Puddle.SetActive(false);
            if (m_WitchClothes != null)
                m_WitchClothes.SetActive(false);
            if (m_WitchShoes != null)
                m_WitchShoes.SetActive(false);
            if (m_PickShoe != null)
                m_PickShoe.enabled = false;
            if (m_SweepOut != null)
                m_SweepOut.enabled = false;
            if (m_Maze != null)
                m_Maze.Pose(0f);
            ShoesOff(false);
        }

        /// <summary>Her stockings, or the silver shoes back on, in whichever hat she has on.</summary>
        void ShoesOff(bool off)
        {
            m_ShoesGiven = off;
            var bodies = off ? m_StockingBodies : m_ShoeBodies;
            if (m_Hats != null && bodies != null && bodies.Length == 2 && bodies[0] != null)
                m_Hats.SetBodies(bodies[0], bodies[1]);
        }

        IEnumerator TheWitch()
        {
            SetDay(0.75f);
            yield return m_Hud.FadeTo(0f, 1f);
            // N-196: no iron bar. She tries a lie instead, and Dorothy decides.
            yield return Conversation((WitchName, L("ch7_witch_trick")));
            int answer = 1;
            m_Choice ??= Ch7Choice.Create(m_Hud.GetComponentInChildren<TMP_Text>(true).font, HudOrder() + 1);
            yield return m_Choice.Ask(L("ch7_choice_shoes"), L("ch7_choice_give"), L("ch7_choice_keep"), FindFirstObjectByType<CursorController>(), a => answer = a);
            if (answer == 0)
            {
                // She sits and takes them off; the Witch has them, and keeps no promise.
                yield return Bow(m_Player.transform, 40f, 0.9f);
                ShoesOff(true);
                yield return Conversation((WitchName, L("ch7_witch_got")));
                AudioDirector.PlayFlat("SFX-98", 0.8f);
                yield return new WaitForSeconds(0.4f);
                AudioDirector.PlayAt("SFX-99", m_Player.transform.position, 1f);
                m_CameraFx.Shake(0.08f, 0.4f);
                yield return Bow(m_Player.transform, 30f, 0.5f);
                TakeAchievement("shoes_given", GameSettings.UnlockAchievement("shoes_given"));
                yield return Monologue((Dorothy, L("ch7_dor_tricked")));
            }
            else
            {
                yield return Conversation((Dorothy, L("ch7_dor_keep")), (WitchName, L("ch7_witch_keep")));
                TakeAchievement("shoes_kept", GameSettings.UnlockAchievement("shoes_kept"));
            }

            // N-195: her castle does as she says. The west yard rises into a maze round her dais.
            yield return Monologue((WitchName, L("ch7_witch_maze")));
            AudioDirector.PlayFlat("SFX-98", 0.9f);
            yield return m_Hud.FadeTo(1f, 0.5f);
            PutAtTheMaze();
            yield return m_Hud.FadeTo(0f, 0.5f);
            // N-236: the rise is shown whole, from the maze camera (high, looking in) so the far walls are seen coming up first and closing in.
            MazeView(true);
            m_CameraFx.Shake(0.03f, Ch7Maze.RiseSeconds);
            yield return m_Maze.Rise(true);
            if (!m_ShoesGiven)
                yield return RunForTheWell();
            m_Hud.ShowHint(L("ch7_tut_maze"));     // N-233: shown about 5 s, then folded into the i at the left

            m_Hearts.Show(HudOrder() - 1);
            Sound?.PlayMusic(k_BattleTune, 2f);
            // N-209: the yard's well works in the fight too, as many times as she likes; what comes up is the pail in her hands, like the barrel's,
            // not one for the bag (so it never counts as water brought from before).
            if (m_WellDraw != null)
            {
                m_WellDraw.IntoTheBag = false;
                m_WellDraw.Drawn += OnWellInTheFight;
                m_WellDraw.enabled = true;
                m_DrawSpot.enabled = true;
            }
            SkipHint.Arm(k_SkipFightHintAfter);
            bool skipped = false;
            while (true)
            {
                m_Hearts.Fill();
                m_Thrown = false;
                m_Drawn = 0f;
                m_PailFull = false;
                m_Shown = null;
                m_Boss.Rooted = true;
                m_Boss.Begin(m_Player.transform);
                SetPlayerControl(true);
                MazeView(true);
                m_WitchFight = true;
                BattleBag.InTheFight = WaterFromTheBag;
                while (!m_Thrown && !m_Hearts.Empty)
                {
                    // N-208: O passes the maze and the fight: she is at the Witch with water, and it goes on as if she had thrown it (no achievement).
                    if (DebugSkip.Pressed && !GamePause.IsPaused)
                    {
                        skipped = true;
                        ThrowTheWater(false);
                        break;
                    }
                    yield return null;
                }
                m_WitchFight = false;
                BattleBag.InTheFight = null;
                m_Boss.Stop();
                SetPlayerControl(false);
                if (m_Thrown)
                    break;
                // No more hearts: back to the maze's entrance, carrying what she carries. Failed once: the skip is offered now.
                SkipHint.ShowNow();
                m_Hud.Say(null, L("ch7_narr_witch_again"), 2.5f);
                yield return m_Hud.FadeTo(1f, 0.5f);
                PutAtTheMaze();
                yield return new WaitForSeconds(0.6f);
                yield return m_Hud.FadeTo(0f, 0.5f);
            }
            SkipHint.Disarm();
            m_Hud.ClearObjective();
            FightMark(null);
            // N-216: the maze's line (her dais, the barrel, the walls) is the fight's: it goes when the fight does.
            m_Hud.HideHint();
            m_Hearts.Hide();
            if (skipped)
            {
                // Passed: in a blink she stands on the dais, an arm and a half from the Witch (no maze wall there), for the melting to play where it should.
                yield return m_Hud.FadeTo(1f, 0.4f);
                var at = m_Maze.Dais.position + (m_Maze.Entrance.position - m_Maze.Dais.position).WithoutY().normalized * 1.3f;
                Put(m_Player.transform, at, Quaternion.LookRotation((m_Witch.position - at).WithoutY()).eulerAngles.y);
                yield return m_Hud.FadeTo(0f, 0.4f);
            }
            if (m_WellDraw != null)
            {
                m_WellDraw.Drawn -= OnWellInTheFight;
                m_WellDraw.IntoTheBag = true;
                m_WellDraw.enabled = false;
                m_DrawSpot.enabled = false;
            }
            yield return Melts();
        }

        // N-275: her run is three times her walk (the player's 4.2 and 1.4 m/s), about 2 s at most, about 5 m.
        const float k_RunOverWalk = 3f, k_RunToWellMetres = 5f, k_RunToWellSeconds = 2f;

        /// <summary>
        /// N-275 (the user asked for this one exception to never taking the camera): she kept the shoes, the walls are up: she and the camera turn to the well, and the story runs her
        /// a little way toward it on her own legs and collider (her ordinary run, by speed), then the player has her. From the maze's mouth the well is across the open yard, in plain
        /// sight. If something does stop her she stops too.
        /// </summary>
        IEnumerator RunForTheWell()
        {
            var her = m_Player.transform;
            var to = (k_Well - her.position).WithoutY();
            if (to.sqrMagnitude < 1f)
                yield break;
            var way = to.normalized;
            if (m_Look != null)
            {
                var eye = her.position + Vector3.up * 1.2f;
                StartCoroutine(m_Look.LookToward(eye, eye + way * 3f + Vector3.down * 1.2f, 0.7f));
            }
            yield return Face(her, k_Well, 0.35f);
            var start = her.position;
            float was = m_Player.SpeedMultiplier, farthest = 0f, stuck = 0f;
            m_Player.SpeedMultiplier = k_RunOverWalk;
            for (float t = 0f; t < k_RunToWellSeconds; t += Time.deltaTime)
            {
                float gone = (her.position - start).WithoutY().magnitude;
                if (gone >= k_RunToWellMetres)
                    break;
                if (gone > farthest + 0.01f)
                {
                    farthest = gone;
                    stuck = 0f;
                }
                else if (t > 0.3f && (stuck += Time.deltaTime) > 0.4f)
                    break;
                m_Player.StoryDirection = way;
                yield return null;
            }
            m_Player.StoryDirection = Vector3.zero;
            m_Player.SpeedMultiplier = was;
        }

        /// <summary>
        /// N-212: in the maze the orbit camera stands further back and higher, looking down over two or three cells of wall, a little wider, so the way is seen
        /// without swinging the mouse about. It is still the player's camera: she can turn it anywhere. Out of the maze it goes back as it was.
        /// </summary>
        void MazeView(bool on)
        {
            if (m_Look == null)
                return;
            if (m_MazeFov != null)
                StopCoroutine(m_MazeFov);
            if (on)
            {
                m_Look.SetRadius(k_MazeRadius);
                var eye = m_Player.transform.position + Vector3.up * 1.2f;
                StartCoroutine(m_Look.LookToward(eye, eye + m_Player.transform.forward + Vector3.down * 1.5f, 0.9f));
            }
            else
                m_Look.ResetRadius();
            if (m_PlayerCamera != null)
            {
                if (m_FovWas <= 0f)
                    m_FovWas = m_PlayerCamera.Lens.FieldOfView;
                m_MazeFov = StartCoroutine(EaseFov(on ? m_FovWas + k_MazeWider : m_FovWas, 0.9f));
            }
        }

        IEnumerator EaseFov(float to, float seconds)
        {
            float from = m_PlayerCamera.Lens.FieldOfView;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                var lens = m_PlayerCamera.Lens;
                lens.FieldOfView = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                m_PlayerCamera.Lens = lens;
                yield return null;
            }
            var end = m_PlayerCamera.Lens;
            end.FieldOfView = to;
            m_PlayerCamera.Lens = end;
            m_MazeFov = null;
        }

        void OnWellInTheFight()
        {
            if (!m_WitchFight)
                return;
            m_PailFull = true;
            m_Drawn = 0f;
        }

        /// <summary>
        /// Dorothy and Toto at the maze's mouth facing in, the Witch on her dais facing them. N-264: if she gave the Witch the shoes, she was tricked and is put in the
        /// maze's deepest dead end instead (farthest from the mouth and the barrel), facing its way out: she has to find her way out to the well and back in to the middle.
        /// </summary>
        void PutAtTheMaze()
        {
            var start = m_ShoesGiven ? m_Maze.Deep : m_Maze.Entrance;
            Put(m_Player.transform, start.position, start.eulerAngles.y);
            Put(m_Toto.transform, m_ShoesGiven ? start.position - start.forward * 0.55f + start.right * 0.35f : start.position + start.right * 1.1f + start.forward * -0.6f, start.eulerAngles.y);
            m_Toto.Stay();
            m_Witch.position = OnGround(m_Maze.Dais.position + Vector3.up * 1.2f);
            m_Witch.rotation = Quaternion.LookRotation((start.position - m_Witch.position).WithoutY());
        }

        int HudOrder()
        {
            var canvas = m_Hud.GetComponentInParent<Canvas>();
            return canvas != null ? canvas.sortingOrder : 0;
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
            bool nearBarrel = PlanarDistance(her, m_Maze.Water.position) <= k_FillReach;
            bool pressed = GameInput.Interact.WasPressedThisFrame();
            if (water && nearWitch && pressed)
            {
                ThrowTheWater(false);
                return;
            }
            if (!water)
            {
                PumpWhileDrawing(nearBarrel && GameInput.Interact.IsPressed());
                m_Drawn = nearBarrel && GameInput.Interact.IsPressed()
                    ? m_Drawn + Time.deltaTime
                    : Mathf.Max(0f, m_Drawn - Time.deltaTime * 0.5f);
                if (m_Drawn >= k_FillSeconds)
                {
                    m_PailFull = true;
                    AudioDirector.PlayAt("SFX-103", m_Maze.Water.position, 1f);
                }
            }
            bool nearWell = PlanarDistance(her, k_Well) <= 2.6f;
            if (pressed && !(nearBarrel && !water) && !nearWell && Bag.Has(Bag.Bread) && m_Hearts.Hearts < BattleHearts.Most)
            {
                BattleBag.EatBread(out bool eaten);
                TakeAchievement("bread_heal", eaten);
                m_Hearts.Heal(k_BreadHearts);
                AudioDirector.PlayFlat("SFX-105", 0.9f);
            }
            ShowWitchObjective(water, nearWitch, PlanarDistance(her, m_Maze.Water.position));
            FightMark(water ? m_Witch : m_DrawSpot != null && PlanarDistance(her, m_Maze.Water.position) > k_BarrelInSight ? m_DrawSpot.transform : null);
        }

        /// <summary>N-232, N-264: the marker on the yard's well while she has no water (unless she is by the barrel), then on the Witch.</summary>
        void FightMark(Transform on)
        {
            if (on == m_FightMark)
                return;
            if (m_FightMark != null)
                Unmark(m_FightMark);
            m_FightMark = on;
            if (on != null)
                Mark(on);
        }

        // N-216: within this of the barrel she is at the maze's far end already: the objective says so instead of sending her through the maze.
        const float k_BarrelInSight = 5f;

        void ShowWitchObjective(bool water, bool nearWitch, float toBarrel)
        {
            string line = water ? (nearWitch ? "ch7_obj_throw" : "ch7_obj_go_throw")
                : m_Drawn > 0f ? "ch7_obj_filling"
                : toBarrel > k_BarrelInSight ? (m_ShoesGiven ? "ch7_obj_out_first" : "ch7_obj_well_first")
                : toBarrel <= k_FillReach ? "ch7_obj_at_barrel"
                : toBarrel <= k_BarrelInSight ? "ch7_obj_barrel_close"
                : "ch7_obj_barrel";
            int percent = Mathf.FloorToInt(m_Drawn / k_FillSeconds * 100f);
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
            m_WitchClothes.transform.position = OnGround(m_Witch.position);
            // The model has its own wet patch; the blue sheet would cover it.
            m_Puddle.SetActive(false);
            if (m_WitchShoes != null)
            {
                m_WitchShoes.transform.position = OnGround(m_Witch.position);
                m_WitchShoes.SetActive(m_ShoesGiven);
            }
            // Her spell goes with her: the walls sink back into the stones.
            m_CameraFx.Shake(0.02f, Ch7Maze.SinkSeconds);
            yield return m_Maze.Rise(false);
            // The walls are down (seen whole from the maze camera, from her outwards): the camera back as it was.
            MazeView(false);
            yield return new WaitForSeconds(0.4f);
            SetPlayerControl(true);
            m_PickShoe.transform.position = m_Puddle.transform.position + Vector3.up * 0.3f;
            m_SweepOut.transform.position = m_Puddle.transform.position + Vector3.up * 0.3f;
            if (m_ShoesGiven)
            {
                // Hers again: the shoes are in what is left of the Witch.
                m_Hud.SetObjective(L("ch7_obj_shoe"));
                yield return WaitForInteract(m_PickShoe, L("ch7_hint_shoe"));
                if (m_WitchShoes != null)
                    m_WitchShoes.SetActive(false);
                ShoesOff(false);
                AudioDirector.PlayFlat("SFX-25", 0.6f);
            }
            m_Hud.SetObjective(L("ch7_obj_sweep"));
            yield return WaitForInteract(m_SweepOut, L("ch7_hint_sweep"));
            SetPlayerControl(false);
            m_Hud.ClearObjective();
            yield return Bow(m_Player.transform, 20f, 0.8f);
            m_Puddle.SetActive(false);
            m_WitchClothes.SetActive(false);
            if (m_WitchShoes != null)
                m_WitchShoes.SetActive(false);
            yield return Monologue((Dorothy, L("ch7_dor_free_now")));
            yield return m_Hud.FadeTo(1f, 1.2f);
        }
    }
}
