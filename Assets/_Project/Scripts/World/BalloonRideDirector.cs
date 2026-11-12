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
    /// The reward for the emeralds (docs/design/balloon_ride.md): Dorothy alone in the balloon of green silk, low over the yellow brick road
    /// (about 7 m, the user: 「我们相当于是一个观光，不是从高空直升机视角」), from the poppy field back to the Munchkins' country, where it comes
    /// down on the brick plaza before the little house. Through the woods it goes straight on through the crowns (the user: 「撞树直接不用管」).
    /// Lives in the BalloonRide scene, which the WorldStreamer opens on top of the World only for a ride (ChapterFlow.Riding).
    /// The camera is always the player's: the same orbit as on foot, nothing turns it. Hold W, Shift or the right button and the wind freshens;
    /// O (or E) goes on to the landing; the pause menu's Map comes back to the achievements page. Nobody is spoken to on the way: F is off.
    /// </summary>
    public class BalloonRideDirector : MonoBehaviour
    {
        [Tooltip("The balloon's root: the basket's floor at its origin.")]
        [SerializeField] Transform m_Balloon;
        [Tooltip("Where Dorothy's root stands in the basket (the balloon's child).")]
        [SerializeField] Transform m_Stand;
        [Tooltip("The way, world points about a step apart (BalloonRideBuilder): over the road from the poppy field, down onto the plaza at its end.")]
        [SerializeField] Vector3[] m_Path;
        [SerializeField] float m_Speed = 3.5f;
        [Tooltip("How much faster with the wind (W, Shift, the right button): a split web build loads the tiles as it goes, so less there.")]
        [SerializeField] float m_Boost = 3f, m_BoostWeb = 2f;
        [Tooltip("Metres before the end where the wind drops and the balloon settles onto the plaza (the way comes down over them).")]
        [SerializeField] float m_Landing = 30f;
        [Tooltip("The orbit's distance from her in the basket, and how far above her the camera may go (degrees): below the silk.")]
        [SerializeField] float m_Radius = 6.5f, m_MaxPitch = 38f;

        public static BalloonRideDirector Instance { get; private set; }
        [SerializeField] AudioClip[] m_RideAudio = System.Array.Empty<AudioClip>();
        public System.Collections.Generic.IReadOnlyList<AudioClip> RideAudio => m_RideAudio;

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

        /// <summary>Where the landing begins, metres along the way.</summary>
        public float LandingFrom => Mathf.Max(0f, Length - m_Landing);

        float[] m_Distance;
        float m_Length, m_At, m_Velocity, m_Accel, m_Yaw, m_Clock;
        bool m_Skip, m_Ending;
        CanvasGroup m_Caption;
        LocalizedTMP m_CaptionText;
        PlayerInteractor m_Interactor;

        const float k_EaseIn = 6f, k_SpeedEase = 1.8f, k_TurnRate = 6f, k_Look = 110f, k_Deflate = 4f;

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

        /// <summary>The point and the way ahead (level) <paramref name="at"/> metres along, clamped to the way.</summary>
        public Vector3 PointAt(float at, out Vector3 ahead)
        {
            // Measured on waking; in edit mode (the fixed-time samples) there is no waking.
            if (m_Distance == null || m_Distance.Length != m_Path.Length)
                Measure();
            int n = m_Path.Length;
            at = Mathf.Clamp(at, 0f, m_Length);
            int lo = 0, hi = n - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (m_Distance[mid] <= at)
                    lo = mid;
                else
                    hi = mid;
            }
            var flat = m_Path[hi] - m_Path[lo];
            flat.y = 0f;
            ahead = flat.sqrMagnitude > 1e-6f ? flat.normalized : Vector3.forward;
            float k = Mathf.InverseLerp(m_Distance[lo], m_Distance[hi], at);
            return Vector3.Lerp(m_Path[lo], m_Path[hi], k);
        }

        /// <summary>
        /// The balloon at a distance along the way and a time (its sway): also used by the edit-mode samples. The sway and the slow rise and fall
        /// settle over the landing, so the basket stands still on the bricks.
        /// </summary>
        public void Pose(float at, float time)
        {
            var point = PointAt(at, out var ahead);
            float yaw = Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg;
            float landing = m_Landing > 0f ? Mathf.Clamp01((Length - at) / m_Landing) : 1f;
            if (Application.isPlaying)
                m_Yaw = Mathf.MoveTowardsAngle(m_Yaw, yaw, k_TurnRate * landing * Time.deltaTime);
            else
                m_Yaw = yaw;
            float calm = Mathf.SmoothStep(0f, 1f, landing);
            // As in Chapter 8 when the ropes go (Ch8DirectorCity.PoseTheBalloon): a slow sway, and here a slow rise and fall too.
            point.y += calm * 0.3f * Mathf.Sin(time * 0.35f);
            m_Balloon.SetPositionAndRotation(point, Quaternion.Euler(calm * 1.6f * Mathf.Sin(time * 0.8f), m_Yaw, calm * 1.2f * Mathf.Sin(time * 0.6f)));
        }

        /// <summary>The silk as the air in it cools after landing, 0..1 of the way from full (edit-mode samples too).</summary>
        public void Settle(float amount)
        {
            if (m_Balloon.TryGetComponent<BalloonFill>(out var fill))
                fill.Fill = Mathf.Lerp(1f, 0.8f, Mathf.SmoothStep(0f, 1f, amount));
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
            // The city comes beside this scene (WorldStreamer.OpenRide): on its way, it is waited for, so she boards over it.
            for (float t = 0f; t < 60f; t += Time.unscaledDeltaTime)
            {
                var city = UnityEngine.SceneManagement.SceneManager.GetSceneByName(ChapterFlow.CityScene);
                if (!city.IsValid() || city.isLoaded)
                    break;
                yield return null;
            }
            if (FindCity())
                PoseOverCity(0f);
            Board(WorldRig.Instance);
            MakeCaption(WorldRig.Instance);
            Ready = true;
            var hud = WorldRig.Instance.Hud;
            hud.SetFadeInstant(1f);
            while (LoadingScreen.Showing)
                yield return null;

            AudioDirector.Instance?.SetAmbience(AudioDirector.Ambience.Flight);
            AudioDirector.Instance?.PlayMusic(AudioDirector.Prefer("MUS-83", "MUS-06"), 4f);
            yield return Caption("balloon_intro", 3.5f);
            StartCoroutine(hud.FadeTo(0f, 2.5f));
            yield return Opening();
            StartCoroutine(Fly());
            while (!m_Ending)
                yield return null;
        }

        // ---------------------------------------------------------------- The Emerald City, at the start

        /// <summary>The opening's length: rising over the city, then on up into the clouds and white (seconds); and where the white begins.</summary>
        public const float CitySeconds = 15f, k_RiseSeconds = 12f, k_WhiteFrom = 12.5f, k_WhiteFull = 14.8f;
        const float k_TakeoffHeight = 1f, k_RiseHeight = 45f;

        Transform m_Takeoff;
        GameObject m_FarCity;
        Image m_White;

        /// <summary>
        /// The city the balloon rises from (the BalloonCity scene, opened beside this one by the WorldStreamer): its take-off mark, and Chapter 5's
        /// far city that stands in the same place and is hidden while the real one is there. False when there is no city (the ride begins over the poppies).
        /// </summary>
        public bool FindCity()
        {
            if (m_Takeoff != null)
                return true;
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByName(ChapterFlow.CityScene);
            if (!scene.IsValid() || !scene.isLoaded)
                return false;
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == ChapterFlow.CityScene && root.transform.Find("Takeoff") is { } mark)
                    m_Takeoff = mark;
            if (m_Takeoff == null)
                return false;
            m_FarCity = GameObject.Find("EC2_FarCity");
            if (m_FarCity != null)
                m_FarCity.SetActive(false);
            return true;
        }

        /// <summary>
        /// The balloon over the city at a time of the opening (also the edit-mode samples): from just off the square before the palace up to 45 m
        /// over 12 s (eased in and out), then on up, faster, into the clouds; facing the palace, the slow sway as on the way. Returns how white the
        /// picture is (the clouds), 0..1.
        /// </summary>
        public float PoseOverCity(float time)
        {
            float rise = time <= k_RiseSeconds
                ? k_TakeoffHeight + (k_RiseHeight - k_TakeoffHeight) * Mathf.SmoothStep(0f, 1f, time / k_RiseSeconds)
                : k_RiseHeight + 6f * (time - k_RiseSeconds) + 2f * (time - k_RiseSeconds) * (time - k_RiseSeconds);
            float calm = Mathf.SmoothStep(0f, 1f, time / 3f);
            var point = m_Takeoff.position + Vector3.up * rise;
            float yaw = m_Takeoff.parent.eulerAngles.y;
            m_Balloon.SetPositionAndRotation(point, Quaternion.Euler(calm * 1.6f * Mathf.Sin(time * 0.8f), yaw, calm * 1.2f * Mathf.Sin(time * 0.6f)));
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_WhiteFrom, k_WhiteFull, time));
        }

        /// <summary>
        /// Up over the Emerald City (the user: 「从城里头升空用真的城，然后穿过云层到第五章就又是那个贴图城了」), into the clouds; under the white the
        /// real city is let go (its scene unloaded, its packs released, what only it used freed), Chapter 5's far city is back, and the balloon is
        /// over the poppy field; the white clears there. O (or E) goes straight to the white.
        /// </summary>
        IEnumerator Opening()
        {
            if (!FindCity())
                yield break;
            var rig = WorldRig.Instance;
            float yaw = m_Takeoff.parent.eulerAngles.y;
            if (rig.Look != null)
                rig.Look.SetYaw(yaw);     // behind her, the palace before her
            float t = 0f;
            while (t < CitySeconds)
            {
                if (!GamePause.IsPaused && (DebugSkip.Pressed || GameInput.Skip.WasPressedThisFrame()))
                    t = Mathf.Max(t, k_WhiteFrom);
                t += Time.deltaTime;
                m_White.color = new Color(m_White.color.r, m_White.color.g, m_White.color.b, PoseOverCity(t));
                yield return null;
            }
            m_White.color = new Color(m_White.color.r, m_White.color.g, m_White.color.b, 1f);
            yield return LetCityGo();
            PointAt(0f, out var first);
            m_Yaw = Mathf.Atan2(first.x, first.z) * Mathf.Rad2Deg;
            Pose(0f, m_Clock);
            if (rig.Look != null)
                rig.Look.SetYaw(m_Yaw);     // behind her again, looking the way the balloon goes
            for (float w = 0f; w < 1.6f; w += Time.deltaTime)
            {
                m_White.color = new Color(m_White.color.r, m_White.color.g, m_White.color.b, 1f - Mathf.SmoothStep(0f, 1f, w / 1.6f));
                yield return null;
            }
            m_White.color = new Color(m_White.color.r, m_White.color.g, m_White.color.b, 0f);
        }

        IEnumerator LetCityGo()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByName(ChapterFlow.CityScene);
            m_Takeoff = null;
            if (scene.IsValid() && scene.isLoaded)
            {
                var unloading = UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene);
                while (unloading != null && !unloading.isDone)
                    yield return null;
            }
            ContentGate.Release(ChapterFlow.CityScene);
            var freeing = Resources.UnloadUnusedAssets();
            while (!freeing.isDone)
                yield return null;
            if (m_FarCity != null)
                m_FarCity.SetActive(true);
        }

        /// <summary>
        /// Dorothy into the basket, still and alone (the user, 2026-11-11: only Dorothy): Toto stays out of the picture. Her walk, feet and F off
        /// (nobody to speak to up here); the camera left as it is, the orbit a little further out and kept under the silk.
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
            m_Interactor = rig.Interactor;
            if (m_Interactor != null)
                m_Interactor.enabled = false;
            var toto = rig.Toto;
            if (toto != null)
            {
                toto.Stay();
                toto.gameObject.SetActive(false);
            }
            if (rig.Look != null)
            {
                rig.Look.SetRadius(m_Radius);
                rig.Look.SetMaxPitch(m_MaxPitch);
                rig.Look.SetYaw(m_Yaw);     // behind her, looking the way the balloon goes
                rig.Look.LookEnabled = true;
            }
            rig.Hud.ClearObjective();
        }

        // A chapter's director may hand F back as one of its scenes ends (StoryDirector.SetPlayerControl): it stays off for the whole ride.
        void LateUpdate()
        {
            if (m_Interactor != null && m_Interactor.enabled)
                m_Interactor.enabled = false;
        }

        IEnumerator Fly()
        {
            bool web = Application.platform == RuntimePlatform.WebGLPlayer;
            float landFrom = LandingFrom;
            while (m_At < landFrom)
            {
                if (!m_Skip && !GamePause.IsPaused && (DebugSkip.Pressed || GameInput.Skip.WasPressedThisFrame()))
                {
                    m_Skip = true;
                    yield return SkipOn();
                    continue;
                }
                float dt = Time.deltaTime;
                m_Clock += dt;
                bool wind = GameInput.Sprint.IsPressed() || GameInput.Dash.IsPressed() || GameInput.Move.ReadValue<Vector2>().y > 0.5f;
                float target = m_Speed * (wind ? (web ? m_BoostWeb : m_Boost) : 1f) * Mathf.SmoothStep(0f, 1f, m_Clock / k_EaseIn);
                // A tile ahead not here yet (a split web build on a slow line): the wind drops until it is, nothing empty comes into view.
                if (!TileReady(m_At + k_Look))
                    target = Mathf.Min(target, 0.3f);
                m_Velocity = Mathf.SmoothDamp(m_Velocity, target, ref m_Accel, k_SpeedEase);
                m_At = Mathf.Min(m_At + m_Velocity * dt, landFrom);
                Pose(m_At, m_Clock);
                yield return null;
            }
            yield return Land();
        }

        bool TileReady(float at)
        {
            var point = PointAt(Mathf.Min(at, m_Length), out _);
            var chunk = ChunkRoot.ForChapter(WorldLayout.ChapterAt(point.z));
            return chunk != null && chunk.Ready;
        }

        /// <summary>O or E: into black, on to a little before the landing, and out again once the land there is ready.</summary>
        IEnumerator SkipOn()
        {
            var hud = WorldRig.Instance.Hud;
            yield return hud.FadeTo(1f, 0.8f);
            m_At = Mathf.Max(m_At, LandingFrom - 20f);
            m_Velocity = m_Speed;
            Pose(m_At, m_Clock);
            for (float t = 0f; t < 20f && !TileReady(m_At); t += Time.unscaledDeltaTime)
                yield return null;
            yield return hud.FadeTo(0f, 0.8f);
        }

        /// <summary>
        /// The speed at a point of the landing: it falls with the square root of the way left, as under an even braking, so the balloon arrives
        /// rather than creeps; never below a slow drift until it is down.
        /// </summary>
        public float LandingSpeed(float at, float from) =>
            Mathf.Max(0.35f, from * Mathf.Sqrt(Mathf.Clamp01((Length - at) / Mathf.Max(0.01f, m_Landing))));

        /// <summary>
        /// The wind drops, the balloon comes down onto the plaza, the silk sinks a little, a word of thanks (the user: 「快落地时再谢一次玩家」),
        /// dark, and back to the achievements page.
        /// </summary>
        IEnumerator Land()
        {
            var hud = WorldRig.Instance.Hud;
            StartCoroutine(Caption("balloon_outro", 4f));
            float from = Mathf.Max(m_Velocity, 0.8f);
            while (m_At < m_Length)
            {
                float dt = Time.deltaTime;
                m_Clock += dt;
                m_Velocity = LandingSpeed(m_At, from);
                m_At = Mathf.Min(m_At + m_Velocity * dt, m_Length);
                Pose(m_At, m_Clock);
                yield return null;
            }
            StartCoroutine(Caption("balloon_thanks", 4.5f, 0.6f));
            for (float t = 0f; t < k_Deflate; t += Time.deltaTime)
            {
                Settle(t / k_Deflate);
                yield return null;
            }
            Settle(1f);
            yield return new WaitForSeconds(4f);
            yield return hud.FadeTo(1f, 2.4f);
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
            m_Caption.alpha = 1f;
            m_Caption.blocksRaycasts = false;
            m_Caption.interactable = false;
            // The clouds over the Emerald City: white, under the line of words (its own alpha, the words theirs).
            var whiteGo = new GameObject("Clouds", typeof(RectTransform), typeof(Image));
            var whiteRect = (RectTransform)whiteGo.transform;
            whiteRect.SetParent(canvasGo.transform, false);
            whiteRect.anchorMin = Vector2.zero;
            whiteRect.anchorMax = Vector2.one;
            whiteRect.offsetMin = whiteRect.offsetMax = Vector2.zero;
            m_White = whiteGo.GetComponent<Image>();
            m_White.color = new Color(0.95f, 0.96f, 0.97f, 0f);
            m_White.raycastTarget = false;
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
            // The words fade on their own, the clouds' white on its own.
            m_Caption = textGo.AddComponent<CanvasGroup>();
            m_Caption.alpha = 0f;
            m_Caption.blocksRaycasts = false;
            m_Caption.interactable = false;
        }
    }
}
