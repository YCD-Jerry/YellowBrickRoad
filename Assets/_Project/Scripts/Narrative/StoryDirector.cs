using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Localization;
using UnityEngine.SceneManagement;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;
using YBR.UI;
using YBR.WorldMap;

namespace YBR.Narrative
{
    /// <summary>
    /// What every chapter's director shares: the HUD, camera and player wiring, waiting for the player
    /// (F on something, a condition, a hint after a while), conversation lines, and walking story
    /// figures along Toto's NavMesh. Chapter 1 onwards derive from it; the prologue's director predates
    /// it and keeps its own copies.
    /// </summary>
    public abstract class StoryDirector : MonoBehaviour
    {
        [Header("Systems")]
        [SerializeField] protected Hud m_Hud;
        [SerializeField] protected CursorController m_Cursor;
        [SerializeField] protected CameraLookDriver m_Look;
        [SerializeField] protected CinemachineCamera m_PlayerCamera;
        [SerializeField] protected CameraFx m_CameraFx;
        [SerializeField] protected ColorGrade m_Grade;

        [Header("Dorothy")]
        [SerializeField] protected PlayerController m_Player;
        [SerializeField] protected PlayerInteractor m_Interactor;
        [SerializeField] protected Transform m_Hand;
        [SerializeField] protected Light m_WarmGlow;

        [Header("Toto")]
        [SerializeField] protected CompanionFollower m_Toto;
        [SerializeField] protected Barker m_TotoBark;
        [SerializeField] protected CompanionAnimator m_TotoAnim;

        [Tooltip("Seconds without progress before the step's hint line (PRD 4.4).")]
        [SerializeField] protected float m_HintDelay = 60f;

        protected static AudioDirector Sound => AudioDirector.Instance;
        protected static LocalizedString UI(string key) => Loc.Get(Loc.UI, key);
        protected static LocalizedString Dorothy => UI("spk_dorothy");

        protected virtual void Awake()
        {
            if (InWorld)
            {
                TakeRig(WorldRig.Instance);
                BindCast();
                WorldCast.Changed += OnCastChanged;
            }
            GameInput.EnsureEnabled();
            LetPlayerThroughCompanions();
        }

        // ---------------------------------------------------------------- The big map (docs/BIGMAP_DESIGN.md 3)
        // In a chapter's own scene none of this does anything: InWorld is false, WaitForTurn is never awaited
        // (call it as `if (InWorld) yield return WaitForTurn();`), EndChapter does what every chapter did before.

        /// <summary>This director is in a tile on the big map (the World scene is loaded).</summary>
        protected bool InWorld => WorldRig.Instance != null && ChunkRoot.Of(this) != null;

        /// <summary>This director's chapter (its tile's), or -1 in a chapter's own scene.</summary>
        protected int WorldChapter => ChunkRoot.Of(this) is { } tile ? tile.Chapter : -1;

        /// <summary>This chapter was walked into across a seam: open over the live picture, no black (the commander, 2026-10-28).</summary>
        protected bool ContinuousOpening => InWorld && WorldStory.BegunBySeam(WorldChapter);

        /// <summary>
        /// Hold here until it is this chapter's turn: the one before is done and Dorothy has crossed into this
        /// tile (or the World started here). If the chapter is already done (she walked back into its tile),
        /// ApplyDoneState and wait for ever. Put everything that touches Dorothy, the HUD or the light after it.
        /// </summary>
        protected IEnumerator WaitForTurn()
        {
            if (!InWorld)
                yield break;
            int chapter = WorldChapter;
            if (WorldStory.IsDone(chapter))
            {
                ApplyDoneState();
                while (true)
                    yield return null;
            }
            while (!WorldStory.IsTurn(chapter, m_Player.transform.position))
                yield return null;
            BindCast();
            WorldStory.Begin(chapter);
        }

        /// <summary>Black before the opening, unless she walked in across a seam.</summary>
        protected void OpeningBlack()
        {
            if (!ContinuousOpening)
                m_Hud.SetFadeInstant(1f);
        }

        /// <summary>
        /// The chapter's title: the full card as always, or walked in across a seam, a banner at the top of the
        /// live picture that fades in, holds 3-4 s and fades out while she walks on (it doesn't wait for it).
        /// </summary>
        protected IEnumerator OpeningTitle(LocalizedString title, int chapter)
        {
            if (ContinuousOpening)
            {
                StartCoroutine(m_Hud.ShowTitleBanner(title, chapter));
                yield break;
            }
            yield return m_Hud.ShowTitleCard(title, chapter);
        }

        /// <summary>Out of the opening's black (nothing to do when there was none).</summary>
        protected IEnumerator OpeningFadeIn(float seconds)
        {
            if (ContinuousOpening && m_Hud.FadeAlpha <= 0f)
                yield break;
            yield return m_Hud.FadeTo(0f, seconds);
        }

        /// <summary>
        /// The chapter's last step, after its closing pages: mark it done and go straight on to the next chapter's
        /// opening, never the title or the map (the user, 2026-10-28: 「任何一章结束后……直接跳到自动进入第二章的剧情」).
        /// On the big map with a chapter still ahead the road simply goes on: fade back in and give her control.
        /// Otherwise the next chapter's scene loads (the map only when there is no next chapter yet). `endCard`
        /// is no longer shown; it stays in the signature so the chapters' calls need no change.
        /// </summary>
        protected IEnumerator EndChapter(int chapter, LocalizedString endCard)
        {
            GameSettings.CompleteChapter(chapter);
            if (InWorld)
            {
                WorldStory.Complete(chapter);
                if (WorldStory.HasNext(chapter))
                {
                    yield return m_Hud.FadeTo(0f, 1.5f);
                    SetPlayerControl(true);
                    yield break;
                }
            }
            ChapterFlow.AfterChapter(chapter);
        }

        /// <summary>
        /// On the big map: point the companion fields at the ones walking with her (WorldCast), since this tile's
        /// own copies are dropped once someone joined. Called on waking, when the turn comes and whenever someone
        /// joins; keep it idempotent. Nothing to do for Dorothy and Toto (the rig's, set before this).
        /// </summary>
        protected virtual void BindCast() { }

        /// <summary>On the big map, the tile came back after the chapter was done: set it as the story left it (no replay).</summary>
        protected virtual void ApplyDoneState() { }

        /// <summary>Sets the fog; on the big map it also tells the World's light to leave the fog to this chapter.</summary>
        protected void SetFog(float density)
        {
            if (InWorld)
                WorldAtmosphere.TakeFog();
            RenderSettings.fogDensity = density;
        }

        /// <summary>The chapter's own fog (what it was built with), even while the World's light is still easing in.</summary>
        protected float ChapterFog => InWorld && ChunkRoot.Of(this).GetComponentInChildren<ChunkAtmosphere>() is { } a ? a.FogDensity : RenderSettings.fogDensity;

        /// <summary>The ground's height under a world point, in this chapter's land (tile frame on the big map).</summary>
        protected float GroundAt(Vector3 world) => ChunkRoot.GroundHeightAt(this, world);

        void OnCastChanged()
        {
            if (this == null)
            {
                WorldCast.Changed -= OnCastChanged;
                return;
            }
            BindCast();
            LetPlayerThroughCompanions();
        }

        /// <summary>A tile's director has no camera, HUD, Dorothy or Toto of its own: it takes the World's.</summary>
        void TakeRig(WorldRig rig)
        {
            if (rig == null)
                return;
            m_Hud = rig.Hud;
            m_Cursor = rig.Cursor;
            m_Look = rig.Look;
            m_PlayerCamera = rig.PlayerCamera;
            m_CameraFx = rig.CameraFx;
            m_Grade = rig.Grade;
            m_Player = rig.Player;
            m_Interactor = rig.Interactor;
            m_Hand = rig.Hand;
            m_WarmGlow = rig.WarmGlow;
            m_Toto = rig.Toto;
            m_TotoBark = rig.TotoBark;
            m_TotoAnim = rig.TotoAnim;
        }

        /// <summary>
        /// Dorothy walks through her companions (the user, 2026-10-28, after Toto and the Scarecrow blocked
        /// the cottage door in Chapter 3: "never let them block a place we have to pass"). Every
        /// CompanionFollower's collider ignores her CharacterController; they still block each other
        /// and still steer round her on the NavMesh, and solid things stay solid. She still can't shove them:
        /// that is CompanionFollower.ClipHerStep, which stops her at his edge while he steps aside, and lets her
        /// through if he can't, so nobody can ever be shut in or out by a companion (G-9).
        /// </summary>
        void LetPlayerThroughCompanions()
        {
            if (m_Player == null || !m_Player.TryGetComponent<Collider>(out var dorothy))
                return;
            foreach (var companion in FindObjectsByType<CompanionFollower>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (var collider in companion.GetComponentsInChildren<Collider>(true))
                    if (!collider.isTrigger)
                        Physics.IgnoreCollision(dorothy, collider, true);
        }

        /// <summary>
        /// Her body, left standing while the player plays someone else: nothing walks into it (N-134, the user: 「碰撞规矩不够严」). It has no collider of its own, the player's
        /// CharacterController having been hers. A capsule and an obstacle companions steer round; <see cref="PickBodyUp"/> takes them away.
        /// </summary>
        protected void LeaveBodyStanding(Transform body)
        {
            if (body == null || body.Find(k_BodySolid) != null)
                return;
            var solid = new GameObject(k_BodySolid) { layer = k_BodySolidLayer };
            solid.transform.SetParent(body, false);
            var capsule = solid.AddComponent<CapsuleCollider>();
            capsule.radius = 0.28f;
            capsule.height = 1.45f;
            capsule.center = new Vector3(0f, 0.725f, 0f);
            var obstacle = solid.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Capsule;
            obstacle.radius = 0.28f;
            obstacle.height = 1.45f;
            obstacle.center = new Vector3(0f, 0.725f, 0f);
        }

        /// <summary>She is herself again: the body is the player's, and the CharacterController is its solid.</summary>
        protected void PickBodyUp(Transform body)
        {
            var solid = body != null ? body.Find(k_BodySolid) : null;
            if (solid == null)
                return;
            solid.SetParent(null);      // now: the player's next move must not meet it
            solid.gameObject.SetActive(false);
            Destroy(solid.gameObject);
        }

        /// <summary>Where someone may stand who should stand at <paramref name="at"/>, at least <paramref name="gap"/> from <paramref name="from"/>: at a switch of bodies they never start inside each other.</summary>
        protected static Vector3 ClearOf(Vector3 at, Vector3 from, float gap)
        {
            var away = Vector3.ProjectOnPlane(at - from, Vector3.up);
            if (away.magnitude >= gap)
                return at;
            away = away.sqrMagnitude > 0.0001f ? away.normalized : Vector3.right;
            var wanted = from + away * gap;
            wanted.y = at.y;
            return NavMesh.SamplePosition(wanted, out var hit, 1.5f, NavMesh.AllAreas) && Vector3.ProjectOnPlane(hit.position - from, Vector3.up).magnitude >= gap * 0.9f ? hit.position : wanted;
        }

        const string k_BodySolid = "BodySolid";
        const int k_BodySolidLayer = 2;

        /// <summary>The player has control and the game isn't paused: gate every "wait for a key" on this.</summary>
        protected bool PlayerCanAct => m_Player.InputEnabled && !GamePause.IsPaused;

        /// <summary>
        /// Lets Dorothy walk and use F, or holds her still for a scene. The camera stays the player's either
        /// way (the user's call: never take the view away), so they can always turn to see what happens.
        /// </summary>
        protected void SetPlayerControl(bool enabled)
        {
            m_Player.InputEnabled = enabled;
            m_Interactor.enabled = enabled;
            m_Look.LookEnabled = true;
            m_Cursor.SetAllowLock(true);
        }

        /// <summary>
        /// The death page (N-55): under the black, the picture and the achievement, then one word to go back. The caller goes on under the black and puts the story back
        /// (<see cref="RewindPoint"/>). A null achievement gives none; null art is words on black.
        /// </summary>
        protected IEnumerator DorothyDies(Texture art, string achievement)
        {
            SetPlayerControl(false);
            yield return m_Hud.FadeTo(1f, 0.15f);
            if (achievement != null && GameSettings.UnlockAchievement(achievement))
                StartCoroutine(m_Hud.ShowAchievement(UI("ach_" + achievement)));
            bool blocked = m_Cursor.Blocked;
            m_Cursor.Blocked = true;
            var text = m_Hud.GetComponentInChildren<TMPro.TMP_Text>(true);
            yield return YBR.UI.DeathScreen.Show(text != null ? text.font : null, art, UI("ui_death_title"), UI("ui_death_rewind"));
            m_Cursor.Blocked = blocked;
        }

        // ---- Markers ----

        /// <summary>A glowing marker over <paramref name="target"/>, seen through walls, until <see cref="Unmark"/>.</summary>
        /// <summary>For the road line just set: the guide on the road, up to this place, until the line changes (N-279). No road given: the one nearest the place.</summary>
        protected void GuideAlong(Gameplay.RoadPath road, Transform end) => m_Hud.RoadGuide.Follow(road, end);

        protected void Mark(Transform target)
        {
            if (m_Hud.Markers != null)
                m_Hud.Markers.Show(target);
        }

        protected void Unmark(Transform target)
        {
            if (m_Hud.Markers != null)
                m_Hud.Markers.Hide(target);
        }

        // ---- Waiting for the player ----

        /// <summary>Waits for F on <paramref name="target"/>, with a marker over it.</summary>
        protected IEnumerator WaitForInteract(Interactable target) => WaitForInteract(target, null);

        /// <summary>Waits until <paramref name="done"/>; if it takes longer than the hint delay, says the hint once.</summary>
        protected IEnumerator WaitWithHint(Func<bool> done, LocalizedString hint)
        {
            float waited = 0f;
            bool hinted = false;
            while (!done() && !DebugSkip.Pressed)
            {
                waited += Time.deltaTime;
                if (!hinted && hint != null && waited > m_HintDelay)
                {
                    hinted = true;
                    m_Hud.Say(UI("spk_hint"), hint);
                }
                yield return null;
            }
        }

        /// <summary>Waits for F on <paramref name="target"/>, with a marker over it and a hint if the player wanders.</summary>
        protected IEnumerator WaitForInteract(Interactable target, LocalizedString hint)
        {
            bool done = false;
            void OnInteracted(Interactable _) => done = true;
            target.enabled = true;
            target.Interacted += OnInteracted;
            Mark(target.transform);
            yield return WaitWithHint(() => done, hint);
            Unmark(target.transform);
            target.Interacted -= OnInteracted;
            target.enabled = false;
        }

        /// <summary>
        /// Waits until the player has pressed F on every one of <paramref name="targets"/>, in any order,
        /// running <paramref name="onEach"/> for each (control is off while it runs). <paramref name="progress"/>
        /// is told how many are done, for an objective like "Look around (1/3)".
        /// </summary>
        protected IEnumerator WaitForAll(IList<Interactable> targets, Func<Interactable, IEnumerator> onEach, Action<int> progress, LocalizedString hint)
        {
            var pending = new HashSet<Interactable>(targets);
            Interactable chosen = null;
            void OnInteracted(Interactable which) => chosen = which;
            foreach (var target in targets)
            {
                target.enabled = true;
                target.Interacted += OnInteracted;
                Mark(target.transform);
            }
            int done = 0;
            progress?.Invoke(done);
            while (pending.Count > 0)
            {
                yield return WaitWithHint(() => chosen != null, hint);
                var which = chosen;
                chosen = null;
                if (which == null)
                    foreach (var first in pending)       // O passed it: take the next one still waiting
                    {
                        which = first;
                        break;
                    }
                if (which == null || !pending.Remove(which))
                    continue;
                which.Interacted -= OnInteracted;
                which.enabled = false;
                Unmark(which.transform);
                SetPlayerControl(false);
                if (onEach != null)
                    yield return onEach(which);
                SetPlayerControl(true);
                progress?.Invoke(++done);
            }
        }

        protected static IEnumerator WaitUntilOrTimeout(Func<bool> condition, float timeout)
        {
            for (float t = 0f; t < timeout && !condition(); t += Time.deltaTime)
                yield return null;
        }

        // ---- Talking ----

        /// <summary>
        /// A conversation: each (speaker, line) waits for Space. A null speaker is narration. Face to face by itself (N-61,
        /// TalkStage, the skill face-to-face): speaker and listener turn to each other, the others to the speaker, and the
        /// companions walk over (N-51). For lines said to nobody use <see cref="Monologue"/>, for talk about something in
        /// front of them <see cref="ConversationFacing"/>. A speaker needs a body: <see cref="TalkBodyOf"/>.
        /// </summary>
        protected IEnumerator Conversation(params (LocalizedString speaker, LocalizedString line)[] lines) => Spoken(lines, true, null);

        /// <summary>Lines said to nobody, or by a voice: nobody turns, nobody comes over. Each waits for Space.</summary>
        protected IEnumerator Monologue(params (LocalizedString speaker, LocalizedString line)[] lines) => Spoken(lines, false, null);

        /// <summary>A conversation about <paramref name="thing"/>: they all look at it, not at each other.</summary>
        protected IEnumerator ConversationFacing(Transform thing, params (LocalizedString speaker, LocalizedString line)[] lines) => Spoken(lines, true, thing);

        IEnumerator Spoken((LocalizedString speaker, LocalizedString line)[] lines, bool staged, Transform thing)
        {
            // E skips the whole scene, or while she walks about the rest of this conversation (Hud); Space goes line by line.
            m_Hud.BeginTalkRun();
            var stage = staged ? NewStage(lines, !m_Player.InputEnabled) : null;
            if (thing != null)
                stage.AllLookAt(thing);
            try
            {
                for (int i = 0; i < lines.Length; i++)
                {
                    if (m_Hud.TalkSkipped)
                        break;
                    if (thing == null)
                        stage?.Line(i);
                    yield return m_Hud.Talk(lines[i].speaker, lines[i].line);
                }
            }
            finally
            {
                stage?.End();
                m_Hud.EndTalkRun();
            }
        }

        TalkStage NewStage((LocalizedString speaker, LocalizedString line)[] lines, bool gather)
        {
            var bodies = new Transform[lines.Length];
            for (int i = 0; i < lines.Length; i++)
                bodies[i] = BodyOfSpeaker(lines[i].speaker);
            return new TalkStage(bodies, m_Player.transform, MayTurnInTalk, gather);
        }

        /// <summary>Whoever the player is walking keeps the heading the player gives them; only the head turns.</summary>
        bool MayTurnInTalk(Transform who) => !m_Player.InputEnabled || (who != m_Player.transform && who != m_Interactor.Origin);

        Transform BodyOfSpeaker(LocalizedString speaker)
        {
            var key = speaker?.TableEntryReference.Key;
            int at = key == null ? -1 : key.IndexOf("spk_", StringComparison.Ordinal);
            return at < 0 ? null : TalkBodyOf(key.Substring(at + 4));
        }

        /// <summary>
        /// The body behind a speaker's name, from its key after "spk_" (spk_dorothy, ch4_spk_lion). Each chapter adds its own
        /// people; null is a voice with nobody there. tools: the skill face-to-face lists any speaker with no body.
        /// </summary>
        public virtual Transform TalkBodyOf(string role) => role switch
        {
            "dorothy" => m_Player != null ? m_Player.transform : null,
            "toto" => m_Toto != null ? m_Toto.transform : null,
            _ => null,
        };

        /// <summary>
        /// Small talk: lines while she walks about, or going on behind the action (N-79). They always move on by themselves, for
        /// as long as each takes to read (Hud.Talk), whatever the auto-play setting; `secondsEach` no longer decides anything.
        /// Heads turn to the speaker, no one stops for them.
        /// </summary>
        protected IEnumerator Musing(float secondsEach, params (LocalizedString speaker, LocalizedString line)[] lines)
        {
            m_Hud.BeginTalkRun();
            var stage = NewStage(lines, false);
            try
            {
                for (int i = 0; i < lines.Length; i++)
                {
                    if (m_Hud.TalkSkipped)
                        break;
                    stage.Line(i);
                    yield return m_Hud.Talk(lines[i].speaker, lines[i].line, secondsEach);
                    if (m_Hud.TakeSmallTalkCut())
                        break;
                }
            }
            finally
            {
                stage.End();
                m_Hud.EndTalkRun();
            }
        }

        // ---- Moving story figures ----

        /// <summary>
        /// Walks a figure at <paramref name="speed"/> m/s along a path on Toto's NavMesh (so it goes round
        /// walls and furniture), turning smoothly into each leg; the last step to the destination is
        /// straight. With <paramref name="followNavMesh"/> false it walks straight there. Every step keeps
        /// its feet on the ground under it (the path's corners alone would cut through hills and sink it).
        /// </summary>
        protected IEnumerator WalkTo(Transform walker, Vector3 destination, float speed, bool disableAtEnd = false, bool followNavMesh = true)
        {
            destination.y = walker.position.y;
            var points = new List<Vector3>();
            if (followNavMesh)
            {
                var filter = new NavMeshQueryFilter { agentTypeID = m_Toto.Agent.agentTypeID, areaMask = NavMesh.AllAreas };
                if (NavMesh.SamplePosition(walker.position, out var from, 2f, filter)
                    && NavMesh.SamplePosition(destination, out var to, 2f, filter))
                {
                    var path = new NavMeshPath();
                    if (NavMesh.CalculatePath(from.position, to.position, filter, path) && path.status != NavMeshPathStatus.PathInvalid)
                    {
                        // The figure's pivot is its middle, so keep its height above the mesh.
                        float aboveMesh = walker.position.y - from.position.y;
                        for (int i = 1; i < path.corners.Length; i++)
                            points.Add(path.corners[i] + Vector3.up * aboveMesh);
                        // End on the ground there too, not at the height it started from (Oz has hills).
                        destination.y = to.position.y + aboveMesh;
                    }
                }
            }
            points.Add(destination);

            // The figure's pivot is its middle: keep it this far above whatever ground is under it.
            float lift = GroundBelow(walker.position, out var ground) ? walker.position.y - ground : 0f;
            var others = Bystanders;
            foreach (var point in points)
            {
                // Round Toto, Dorothy and the others (Crowd); if someone stands on the very spot, stop
                // beside them once there is no more getting closer.
                float closest = float.MaxValue, stuck = 0f;
                while (true)
                {
                    var offset = point - walker.position;
                    offset.y = 0f;
                    float step = speed * Time.deltaTime;
                    if (offset.magnitude <= step && !Blocked(walker, point, others))
                    {
                        walker.position = OnGround(point, lift);
                        break;
                    }
                    float distance = offset.magnitude;
                    if (distance < closest - 0.01f)
                    {
                        closest = distance;
                        stuck = 0f;
                    }
                    else if ((stuck += Time.deltaTime) > 1f)
                        break;
                    var next = OnGround(Crowd.Step(walker, point, step, others), lift);
                    var flat = next - walker.position;
                    flat.y = 0f;
                    walker.position = next;
                    if (flat.sqrMagnitude > 0.000001f)
                        walker.rotation = Quaternion.RotateTowards(walker.rotation, Quaternion.LookRotation(flat), 540f * Time.deltaTime);
                    yield return null;
                }
            }
            if (disableAtEnd)
                walker.gameObject.SetActive(false);
        }

        /// <summary>
        /// The height of the solid ground under <paramref name="p"/> (terrain, floors, steps). Figures and
        /// props are on Ignore Raycast, so they are never taken for ground; neither are triggers.
        /// </summary>
        protected static bool GroundBelow(Vector3 p, out float height)
        {
            const int notFigures = ~(1 << 2);
            if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var hit, 6f, notFigures, QueryTriggerInteraction.Ignore))
            {
                height = hit.point.y;
                return true;
            }
            height = p.y;
            return false;
        }

        static Vector3 OnGround(Vector3 p, float lift)
        {
            if (GroundBelow(p, out var ground))
                p.y = ground + lift;
            return p;
        }

        /// <summary>Everyone a walking figure goes round: Toto, Dorothy, and (per chapter) the other figures.</summary>
        protected virtual IEnumerable<Transform> Bystanders => new[] { m_Toto.transform, m_Player.transform };

        static bool Blocked(Transform walker, Vector3 point, IEnumerable<Transform> others)
        {
            foreach (var other in others)
                if (other != null && other != walker && other.gameObject.activeInHierarchy
                    && Vector2.Distance(new Vector2(point.x, point.z), new Vector2(other.position.x, other.position.z)) < Crowd.Clearance * 0.9f)
                    return true;
            return false;
        }

        /// <summary>Turns a figure to face a point, over a moment.</summary>
        protected static IEnumerator Face(Transform who, Vector3 point, float seconds = 0.35f)
        {
            var flat = point - who.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f)
                yield break;
            var from = who.rotation;
            var to = Quaternion.LookRotation(flat);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                who.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            who.rotation = to;
        }

        /// <summary>A small bow: the figure tips forward and back.</summary>
        protected static IEnumerator Bow(Transform who, float degrees = 25f, float seconds = 0.9f)
        {
            // A rigged figure bends at the waist (BodyLean, added by the story-figure pipeline); its feet stay put.
            if (who != null && who.TryGetComponent<BodyLean>(out var lean))
            {
                for (float t = 0f; t < seconds; t += Time.deltaTime)
                {
                    lean.Forward = degrees * Mathf.Sin(Mathf.PI * t / seconds);
                    yield return null;
                }
                lean.Forward = 0f;
                yield break;
            }
            var rest = who.localRotation;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.Sin(Mathf.PI * t / seconds);
                who.localRotation = rest * Quaternion.Euler(degrees * k, 0f, 0f);
                yield return null;
            }
            who.localRotation = rest;
        }

        protected static IEnumerator RotateLocal(Transform target, Quaternion to, float seconds)
        {
            var from = target.localRotation;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                target.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            target.localRotation = to;
        }

        protected static float PlanarDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
