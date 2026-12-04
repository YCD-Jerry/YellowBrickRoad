using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using YBR.Core;
using YBR.UI;

namespace YBR.Gameplay
{
    /// <summary>
    /// Feeds mouse look into a CinemachineOrbitalFollow and eases its radius,
    /// so rooms can pull the camera in close. The mouse wheel brings it nearer or further on top of that (N-151), within limits, remembered between
    /// scenes: not while a story camera has the view or the player can't look, and never further out in a room than the room allows.
    /// </summary>
    public class CameraLookDriver : MonoBehaviour
    {
        [SerializeField] CinemachineOrbitalFollow m_Orbital;
        [SerializeField] float m_Sensitivity = 0.12f;
        [SerializeField] bool m_InvertY;
        [SerializeField] float m_DefaultRadius = 5.5f;
        [SerializeField] float m_RadiusSpeed = 4f;

        float m_TargetRadius;
        float m_MaxPitch = float.PositiveInfinity;
        float m_Eased;          // the radius rooms and scenes ask for, eased; the wheel's share goes on top
        float m_Zoom = 1f, m_ZoomShown = 1f, m_ZoomSpeed, m_ZoomChangedAt = -1f;
        CinemachineCamera m_Camera;

        const string k_ZoomKey = "ybr.camera.zoom";
        /// <summary>As shares of the radius: 5.5 m outdoors comes to 2.5 m (her whole figure, nothing cut) and 8 m (far enough to see round her, not so far the land's edges show).</summary>
        const float k_ZoomNear = 0.45f, k_ZoomFar = 1.45f;
        /// <summary>However near the wheel and a room bring it together, the camera stays out of her head.</summary>
        const float k_NearestRadius = 1.6f;
        const float k_ZoomPerNotch = 0.09f, k_ZoomEase = 0.14f, k_ZoomSaveAfter = 0.6f;

        public float Sensitivity { get => m_Sensitivity; set => m_Sensitivity = value; }
        public bool InvertY { get => m_InvertY; set => m_InvertY = value; }
        public bool LookEnabled { get; set; } = true;

        /// <summary>Total degrees the player has turned the camera; used by the look tutorial.</summary>
        public float AccumulatedLook { get; private set; }

        public float DefaultRadius => m_DefaultRadius;

        void Awake()
        {
            GameInput.EnsureEnabled();
            // Every chapter's camera is built with the old numbers; set here, it holds without rebuilding them.
            if (TryGetComponent<CinemachineDeoccluder>(out var deoccluder))
                TuneDeoccluder(deoccluder);
            m_TargetRadius = m_DefaultRadius;
            m_Eased = m_Orbital != null ? m_Orbital.Radius : m_DefaultRadius;
            m_Camera = GetComponent<CinemachineCamera>();
            float saved = PlayerPrefs.GetFloat(k_ZoomKey, 1f);
            m_Zoom = m_ZoomShown = float.IsNaN(saved) || float.IsInfinity(saved) ? 1f : Mathf.Clamp(saved, k_ZoomNear, k_ZoomFar);
        }

        void OnDisable() => SaveZoom();

        void SaveZoom()
        {
            if (m_ZoomChangedAt < 0f)
                return;
            m_ZoomChangedAt = -1f;
            PlayerPrefs.SetFloat(k_ZoomKey, m_Zoom);
            PlayerPrefs.Save();
        }

        /// <summary>The wheel, while the player has this camera to look through: a story camera (the flight, the stork, the bell) or a held view keeps what it has.</summary>
        void ReadWheel()
        {
            var mouse = Mouse.current;
            if (mouse == null || !LookEnabled || !CursorController.IsLocked || GamePause.IsPaused || (m_Camera != null && !CinemachineCore.IsLive(m_Camera)))
                return;
            float wheel = mouse.scroll.ReadValue().y;
            if (Mathf.Approximately(wheel, 0f))
                return;
            // One notch is 120 on some systems and browsers, 1 on others.
            float notches = Mathf.Clamp(Mathf.Abs(wheel) >= 20f ? wheel / 120f : wheel, -2f, 2f);
            m_Zoom = Mathf.Clamp(m_Zoom * Mathf.Exp(-notches * k_ZoomPerNotch), k_ZoomNear, k_ZoomFar);
            m_ZoomChangedAt = Time.unscaledTime;
        }

        float WithZoom(float radius)
        {
            // A room's radius is as far as that room goes: the wheel only brings it nearer there.
            float zoom = radius < m_DefaultRadius - 0.01f ? Mathf.Min(m_ZoomShown, 1f) : m_ZoomShown;
            return Mathf.Max(radius * zoom, Mathf.Min(radius, k_NearestRadius));
        }

        void Update()
        {
            if (m_Orbital == null)
                return;

            if (LookEnabled && (TouchPreview.Enabled ? !GamePause.IsPaused : CursorController.IsLocked))
            {
                var look = TouchPreview.Enabled
                    ? TouchPreview.LookDelta
                    : m_Spikes.Filter(GameInput.Look.ReadValue<Vector2>(), Time.unscaledDeltaTime);
                var delta = look * (m_Sensitivity * GameSettings.LookSpeed);
                AccumulatedLook += delta.magnitude;

                var horizontal = m_Orbital.HorizontalAxis;
                Apply(ref horizontal, delta.x);
                m_Orbital.HorizontalAxis = horizontal;

                var vertical = m_Orbital.VerticalAxis;
                Apply(ref vertical, m_InvertY != GameSettings.InvertY ? delta.y : -delta.y);
                m_Orbital.VerticalAxis = vertical;
            }

            // Indoors the camera may not climb above the ceiling: ease the pitch down under the cap.
            var pitch = m_Orbital.VerticalAxis;
            if (pitch.Value > m_MaxPitch)
            {
                pitch.Value = Mathf.MoveTowards(pitch.Value, m_MaxPitch, 90f * Time.deltaTime);
                m_Orbital.VerticalAxis = pitch;
            }

            ReadWheel();
            m_ZoomShown = Mathf.SmoothDamp(m_ZoomShown, m_Zoom, ref m_ZoomSpeed, k_ZoomEase, Mathf.Infinity, Time.unscaledDeltaTime);
            if (m_ZoomChangedAt >= 0f && Time.unscaledTime - m_ZoomChangedAt > k_ZoomSaveAfter)
                SaveZoom();
            m_Eased = Mathf.MoveTowards(m_Eased, m_TargetRadius, m_RadiusSpeed * Time.deltaTime);
            m_Orbital.Radius = WithZoom(m_Eased);
        }

        public void SetRadius(float radius) => m_TargetRadius = radius;

        public void ResetRadius() => m_TargetRadius = m_DefaultRadius;

        /// <summary>Caps how far above the player the camera may look down from (degrees), e.g. in a room.</summary>
        public void SetMaxPitch(float degrees) => m_MaxPitch = degrees;

        public void ResetMaxPitch() => m_MaxPitch = float.PositiveInfinity;

        /// <summary>Points the orbit so the camera sits behind the given yaw.</summary>
        public void SetYaw(float yawDegrees)
        {
            var horizontal = m_Orbital.HorizontalAxis;
            horizontal.Value = yawDegrees;
            m_Orbital.HorizontalAxis = horizontal;
        }

        /// <summary>
        /// Swings the camera round over <paramref name="seconds"/> to look from behind <paramref name="eye"/>
        /// (the point it orbits) towards <paramref name="target"/>, dropping low to look up at something high.
        /// For story moments; the caller turns <see cref="LookEnabled"/> off first if the view should stay.
        /// </summary>
        public System.Collections.IEnumerator LookToward(Vector3 eye, Vector3 target, float seconds)
        {
            if (m_Orbital == null)
                yield break;
            var to = target - eye;
            float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            float elevation = Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
            var vertical = m_Orbital.VerticalAxis;
            // The camera sits opposite where it looks: to look up, it goes down.
            float pitch = Mathf.Clamp(-elevation * 0.8f, vertical.Range.x, vertical.Range.y);
            float yaw0 = m_Orbital.HorizontalAxis.Value, pitch0 = vertical.Value;
            float yawStep = Mathf.DeltaAngle(yaw0, yaw);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                var h = m_Orbital.HorizontalAxis;
                h.Value = yaw0 + yawStep * k;
                m_Orbital.HorizontalAxis = h;
                var v = m_Orbital.VerticalAxis;
                v.Value = Mathf.Lerp(pitch0, pitch, k);
                m_Orbital.VerticalAxis = v;
                yield return null;
            }
            var hEnd = m_Orbital.HorizontalAxis;
            hEnd.Value = yaw0 + yawStep;
            m_Orbital.HorizontalAxis = hEnd;
            var vEnd = m_Orbital.VerticalAxis;
            vEnd.Value = pitch;
            m_Orbital.VerticalAxis = vEnd;
        }

        /// <summary>
        /// How the camera gets out from behind walls (the user: 「只要我的鼠标转视角转的比较激烈的时候，它会自动给我切掉一个视角」). It used to jump
        /// in front of a wall the instant one came between (no damping) and spring back in 0.15 s, so a fast swing past a wall's edge snapped
        /// in and out several times a second: up to 4 m in one frame, 16 such jumps in 8 s of flinging by the prologue's house. Now it holds
        /// its nearest distance for 0.6 s (SmoothingTime) and eases back out over 0.6 s, and comes in over 0.12 s: no jump over 0.9 m in
        /// those 8 s, by a wall, at a corner, low, or in the room, with a wall between her and the camera for at most 0.08 s at a time.
        /// Ignoring a short occlusion (MinimumOcclusionTime) was tried: fewer jumps, but the camera sat behind the wall for up to half a second.
        /// Numbers and the robot that measured them: docs/reviews/camera-fling/README.md. The builders set the same.
        /// </summary>
        public static void TuneDeoccluder(CinemachineDeoccluder deoccluder)
        {
            var avoid = deoccluder.AvoidObstacles;
            avoid.MinimumOcclusionTime = 0f;
            avoid.SmoothingTime = 0.6f;
            avoid.Damping = 0.6f;
            avoid.DampingWhenOccluded = 0.12f;
            deoccluder.AvoidObstacles = avoid;
        }

        readonly SpikeFilter m_Spikes = new();

        /// <summary>Mouse movements dropped as browser spikes so far (F9 in a development build shows it).</summary>
        public int SpikesDropped => m_Spikes.Dropped;

        /// <summary>
        /// Drops a mouse movement that can't have come from a hand (the user: 「只要我的鼠标转视角转的比较激烈的时候……有时候它会突然切换到另外一个视角」).
        /// With the pointer locked, browsers now and then report one event far larger than anything around it, often the wrong way, and the view
        /// leapt with it. Measured as speed (counts a second), so a long frame is not mistaken for a spike: one frame that turns back on the way
        /// the mouse was going and is faster than both k_SpikeFactor times the median of the last few and k_SpikeFloor is taken as the last
        /// frame's movement instead. A fling from rest or a harder push the same way always goes through (a fine mouse flung hard starts at
        /// 60000 counts a second in one frame, and the first version, without the turn-back test, cut a quarter of such flings); and if the
        /// next frame is as fast again, it is real and goes through.
        /// </summary>
        public class SpikeFilter
        {
            const int k_History = 5;
            const float k_SpikeFactor = 8f;
            const float k_SpikeFloor = 20000f;      // counts a second: a hard fling with a fine mouse stays under it, a browser's stray event goes far over

            readonly float[] m_Speeds = new float[k_History];
            readonly float[] m_Sorted = new float[k_History];
            int m_Count, m_Next;
            Vector2 m_LastVelocity;
            bool m_LastWasSpike;

            /// <summary>How many movements it has dropped (for the checks).</summary>
            public int Dropped { get; private set; }

            public Vector2 Filter(Vector2 delta, float dt)
            {
                if (dt <= 0f)
                    return delta;
                var velocity = delta / dt;
                float speed = velocity.magnitude;
                float median = Median();
                // Only a leap that also turns back on the way she was moving: a fling from rest, or a harder one the same way, is a hand.
                bool reversed = m_LastVelocity.sqrMagnitude > 1f && Vector2.Dot(velocity, m_LastVelocity) < 0f;
                bool spike = !m_LastWasSpike && m_Count >= 3 && reversed && speed > k_SpikeFloor && speed > median * k_SpikeFactor;
                m_Speeds[m_Next] = speed;
                m_Next = (m_Next + 1) % k_History;
                m_Count = Mathf.Min(m_Count + 1, k_History);
                m_LastWasSpike = spike;
                if (!spike)
                {
                    m_LastVelocity = velocity;
                    return delta;
                }
                Dropped++;
                return m_LastVelocity * dt;
            }

            float Median()
            {
                if (m_Count == 0)
                    return 0f;
                System.Array.Copy(m_Speeds, m_Sorted, k_History);
                System.Array.Sort(m_Sorted, 0, k_History);
                // The empty slots are zeros at the front while it fills.
                return m_Sorted[k_History - 1 - (m_Count - 1) / 2];
            }
        }

        static void Apply(ref InputAxis axis, float delta)
        {
            float value = axis.Value + delta;
            var range = axis.Range;
            if (axis.Wrap)
                value = range.x + Mathf.Repeat(value - range.x, range.y - range.x);
            else
                value = Mathf.Clamp(value, range.x, range.y);
            axis.Value = value;
        }
    }
}
