using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YBR.Audio;
using YBR.Core;
using YBR.Gameplay;
using YBR.UI;

namespace YBR.WorldMap
{
    /// <summary>
    /// The reward for every emerald (docs/design/balloon_ride.md): Dorothy, Toto in her arms, in the balloon of green silk, over the whole big map from
    /// the Emerald City's side back down the yellow brick road to the Munchkins' country, then up into the clouds. Lives in the BalloonRide scene,
    /// which the WorldStreamer opens on top of the World only for a ride (ChapterFlow.Riding), so nothing of it is in memory otherwise.
    /// The camera is always the player's: the same orbit as on foot, nothing turns it. Hold W, Shift or the right button and the wind freshens;
    /// O (or E) goes on to the end; the pause menu's Map comes back to the achievements page.
    /// </summary>
    public class BalloonRideDirector : MonoBehaviour
    {
        [Tooltip("The balloon's root: the basket's floor at its origin.")]
        [SerializeField] Transform m_Balloon;
        [Tooltip("Where Dorothy's root stands in the basket (the balloon's child).")]
        [SerializeField] Transform m_Stand;
        [Tooltip("The way, world points one step apart from the north end to the south (BalloonRideBuilder): over the road, at the height the land wants.")]
        [SerializeField] Vector3[] m_Path;
        [SerializeField] float m_Speed = 3.5f;
        [Tooltip("How much faster with the wind (W, Shift, the right button): a split web build loads the tiles as it goes, so less there.")]
        [SerializeField] float m_Boost = 3f, m_BoostWeb = 2f;
        [Tooltip("Metres the balloon climbs at the end, into the clouds.")]
        [SerializeField] float m_Climb = 32f;
        [Tooltip("The orbit's distance from her in the basket, and how far above her the camera may go (degrees): below the silk.")]
        [SerializeField] float m_Radius = 6.5f, m_MaxPitch = 38f;

        public static BalloonRideDirector Instance { get; private set; }

        /// <summary>Dorothy is in the basket at the start of the way: the loading screen may go.</summary>
        public bool Ready { get; private set; }

        /// <summary>Where along the way the balloon is, 0..1 (fixed-time checks read it).</summary>
        public float Progress => m_Length > 0f ? m_At / m_Length : 0f;

        /// <summary>The way's length, metres.</summary>
        public float Length
        {
            get
            {
                if (m_Distance == null || m_Distance.Length != m_Path.Length)
                    Measure();
                return m_Length;
            }
        }

        float[] m_Distance;
        float m_Length, m_At, m_Velocity, m_Accel, m_Yaw, m_Clock;
        bool m_Skip, m_Ending;
        CanvasGroup m_Caption;
        LocalizedTMP m_CaptionText;

        /// <summary>The camera's far clip while riding (the World's is 400 m).</summary>
        public const float FarClip = 2400f;

        const float k_EaseIn = 6f, k_SpeedEase = 1.8f, k_TurnRate = 4f, k_Look = 110f;

        void Awake()
        {
            Instance = this;
            Measure();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Measure()
        {
            int n = m_Path != null ? m_Path.Length : 0;
            m_Distance = new float[n];
            for (int i = 1; i < n; i++)
                m_Distance[i] = m_Distance[i - 1] + Vector3.Distance(m_Path[i - 1], m_Path[i]);
            m_Length = n > 0 ? m_Distance[n - 1] : 0f;
        }

        /// <summary>The point and the way ahead <paramref name="at"/> metres along (past the end: on along the last step).</summary>
        public Vector3 PointAt(float at, out Vector3 ahead)
        {
            // Measured on waking; in edit mode (the fixed-time samples) there is no waking.
            if (m_Distance == null || m_Distance.Length != m_Path.Length)
                Measure();
            int n = m_Path.Length;
            if (at >= m_Length)
            {
                ahead = (m_Path[n - 1] - m_Path[n - 2]).normalized;
                return m_Path[n - 1] + ahead * (at - m_Length);
            }
            at = Mathf.Max(at, 0f);
            int lo = 0, hi = n - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (m_Distance[mid] <= at)
                    lo = mid;
                else
                    hi = mid;
            }
            ahead = (m_Path[hi] - m_Path[lo]).normalized;
            float k = Mathf.InverseLerp(m_Distance[lo], m_Distance[hi], at);
            return Vector3.Lerp(m_Path[lo], m_Path[hi], k);
        }

        /// <summary>The balloon at a distance along the way and a time (its sway): also used by the edit-mode samples.</summary>
        public void Pose(float at, float time, float climb = 0f)
        {
            var point = PointAt(at, out var ahead);
            float yaw = Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg;
            if (Application.isPlaying)
                m_Yaw = Mathf.MoveTowardsAngle(m_Yaw, yaw, k_TurnRate * Time.deltaTime);
            else
                m_Yaw = yaw;
            // As in Chapter 8 when the ropes go (Ch8DirectorCity.PoseTheBalloon): a slow sway, and here a slow rise and fall too.
            point.y += climb + 0.3f * Mathf.Sin(time * 0.35f);
            m_Balloon.SetPositionAndRotation(point, Quaternion.Euler(1.6f * Mathf.Sin(time * 0.8f), m_Yaw, 1.2f * Mathf.Sin(time * 0.6f)));
        }

        IEnumerator Start()
        {
            if (m_Path == null || m_Path.Length < 2 || WorldRig.Instance == null)
            {
                Debug.LogWarning("[YBR] Balloon ride: no way or no World; back to the menu.");
                ChapterFlow.EndRide();
                yield break;
            }
            PointAt(0f, out var first);
            m_Yaw = Mathf.Atan2(first.x, first.z) * Mathf.Rad2Deg;
            Pose(0f, 0f);
            Board(WorldRig.Instance);
            MakeCaption(WorldRig.Instance);
            Ready = true;
            var hud = WorldRig.Instance.Hud;
            hud.SetFadeInstant(1f);
            while (LoadingScreen.Showing)
                yield return null;

            AudioDirector.Instance?.SetAmbience(AudioDirector.Ambience.Flight);
            AudioDirector.Instance?.PlayMusic(AudioDirector.Prefer("MUS-83", "MUS-06"), 4f);
            StartCoroutine(Fly());
            yield return Caption("balloon_intro", 3.5f);
            yield return hud.FadeTo(0f, 2.5f);
            while (!m_Ending)
                yield return null;
        }

        /// <summary>
        /// Dorothy into the basket, still, Toto in her arms (as Chapter 8 holds him, Ch8Director.HoldToto); her walk and feet off, F and the camera
        /// left as they are. The orbit a little further out and kept under the silk.
        /// </summary>
        void Board(WorldRig rig)
        {
            var player = rig.Player;
            if (player.TryGetComponent<CharacterController>(out var controller))
                controller.enabled = false;
            player.InputEnabled = false;
            player.enabled = false;
            foreach (var feet in player.GetComponentsInChildren<FootGrounder>(true))
                feet.enabled = false;
            player.transform.SetParent(m_Stand, false);
            player.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var walk in player.GetComponentsInChildren<HumanoidAnimator>(true))
                walk.Carrier = m_Balloon;
            var toto = rig.Toto;
            if (toto != null)
            {
                toto.Stay();
                toto.enabled = false;
                if (toto.Agent != null)
                    toto.Agent.enabled = false;
                if (toto.TryGetComponent<Collider>(out var body))
                    body.enabled = false;
                toto.transform.SetParent(player.transform, false);
                toto.transform.SetLocalPositionAndRotation(new Vector3(0f, 0.72f, 0.3f), Quaternion.Euler(0f, 80f, 0f));
            }
            // From up here the land reaches the haze (BalloonRideBuilder's far land); on foot the clip stays at 400 m.
            if (rig.PlayerCamera != null)
            {
                var lens = rig.PlayerCamera.Lens;
                lens.FarClipPlane = Mathf.Max(lens.FarClipPlane, FarClip);
                rig.PlayerCamera.Lens = lens;
            }
            if (Camera.main != null)
                Camera.main.farClipPlane = Mathf.Max(Camera.main.farClipPlane, FarClip);
            if (rig.Look != null)
            {
                rig.Look.SetRadius(m_Radius);
                rig.Look.SetMaxPitch(m_MaxPitch);
                rig.Look.SetYaw(m_Yaw);     // behind her, looking the way the balloon goes
                rig.Look.LookEnabled = true;
            }
            rig.Hud.ClearObjective();
        }

        IEnumerator Fly()
        {
            bool web = Application.platform == RuntimePlatform.WebGLPlayer;
            while (m_At < m_Length)
            {
                if (!m_Skip && !GamePause.IsPaused && (DebugSkip.Pressed || GameInput.Skip.WasPressedThisFrame()))
                {
                    m_Skip = true;
                    yield return SkipOn();
                    continue;
                }
                float dt = Time.deltaTime;
                m_Clock += dt;
                bool wind = GameInput.Sprint.IsPressed() || GameInput.Move.ReadValue<Vector2>().y > 0.5f;
                float target = m_Speed * (wind ? (web ? m_BoostWeb : m_Boost) : 1f) * Mathf.SmoothStep(0f, 1f, m_Clock / k_EaseIn);
                // A tile ahead not here yet (a split web build on a slow line): the wind drops until it is, nothing empty comes into view.
                if (!TileReady(m_At + k_Look))
                    target = Mathf.Min(target, 0.3f);
                m_Velocity = Mathf.SmoothDamp(m_Velocity, target, ref m_Accel, k_SpeedEase);
                m_At = Mathf.Min(m_At + m_Velocity * dt, m_Length);
                Pose(m_At, m_Clock);
                yield return null;
            }
            yield return Away();
        }

        bool TileReady(float at)
        {
            var point = PointAt(Mathf.Min(at, m_Length), out _);
            var chunk = ChunkRoot.ForChapter(WorldLayout.ChapterAt(point.z));
            return chunk != null && chunk.Ready;
        }

        /// <summary>O or E: into black, on to the last stretch, and out again once the land there is ready.</summary>
        IEnumerator SkipOn()
        {
            var hud = WorldRig.Instance.Hud;
            yield return hud.FadeTo(1f, 0.8f);
            m_At = Mathf.Max(m_At, m_Length - 30f);
            m_Velocity = m_Speed;
            Pose(m_At, m_Clock);
            for (float t = 0f; t < 20f && !TileReady(m_At); t += Time.unscaledDeltaTime)
                yield return null;
            yield return hud.FadeTo(0f, 0.8f);
        }

        /// <summary>Over the village where it began: the wind drops, the balloon climbs, a line, dark, and back to the achievements page.</summary>
        IEnumerator Away()
        {
            var hud = WorldRig.Instance.Hud;
            StartCoroutine(Caption("balloon_outro", 4f, 3f));
            const float seconds = 13f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                m_Clock += Time.deltaTime;
                m_Velocity = Mathf.MoveTowards(m_Velocity, m_Speed * 0.35f, Time.deltaTime);     // almost still: the village stays below while it climbs
                m_At += m_Velocity * Time.deltaTime;
                Pose(m_At, m_Clock, m_Climb * Mathf.SmoothStep(0f, 1f, t / seconds));
                if (t > seconds - 3.2f && hud.FadeAlpha <= 0f)
                    StartCoroutine(hud.FadeTo(1f, 2.4f));
                yield return null;
            }
            while (hud.FadeAlpha < 1f)
                yield return null;
            AudioDirector.Instance?.PlayMusic(null, 1.5f);
            yield return new WaitForSecondsRealtime(0.8f);
            m_Ending = true;
            ChapterFlow.EndRide();
        }

        /// <summary>A line of words over the picture, in the HUD's own font (ordinary words are typed, never drawn): fades in, holds, fades out.</summary>
        IEnumerator Caption(string key, float hold, float delay = 0f)
        {
            if (m_Caption == null)
                yield break;
            if (delay > 0f)
                yield return new WaitForSeconds(delay);
            m_CaptionText.Set(Loc.Get(Loc.UI, key));
            yield return FadeCaption(1f, 1.2f);
            yield return new WaitForSeconds(hold);
            yield return FadeCaption(0f, 1.2f);
        }

        IEnumerator FadeCaption(float to, float seconds)
        {
            float from = m_Caption.alpha;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                m_Caption.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            m_Caption.alpha = to;
        }

        void MakeCaption(WorldRig rig)
        {
            var font = rig.Hud.GetComponentInChildren<TMP_Text>(true);
            var canvasGo = new GameObject("RideCaption", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;     // over the HUD (10) and its black, under the pause menu (50) and the loading screen
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            m_Caption = canvasGo.GetComponent<CanvasGroup>();
            m_Caption.alpha = 0f;
            m_Caption.blocksRaycasts = false;
            m_Caption.interactable = false;
            var textGo = new GameObject("Line", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = (RectTransform)textGo.transform;
            rect.SetParent(canvasGo.transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(1500f, 200f);
            var text = textGo.GetComponent<TextMeshProUGUI>();
            if (font != null)
                text.font = font.font;
            text.fontSize = 46f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.97f, 0.93f, 0.85f);
            text.raycastTarget = false;
            m_CaptionText = textGo.AddComponent<LocalizedTMP>();
        }
    }
}
