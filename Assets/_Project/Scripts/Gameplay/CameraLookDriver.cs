using Unity.Cinemachine;
using UnityEngine;
using YBR.Core;

namespace YBR.Gameplay
{
    /// <summary>
    /// Feeds mouse look into a CinemachineOrbitalFollow and eases its radius,
    /// so rooms can pull the camera in close.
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

        public float Sensitivity { get => m_Sensitivity; set => m_Sensitivity = value; }
        public bool InvertY { get => m_InvertY; set => m_InvertY = value; }
        public bool LookEnabled { get; set; } = true;

        /// <summary>Total degrees the player has turned the camera; used by the look tutorial.</summary>
        public float AccumulatedLook { get; private set; }

        public float DefaultRadius => m_DefaultRadius;

        void Awake()
        {
            GameInput.EnsureEnabled();
            m_TargetRadius = m_DefaultRadius;
        }

        void Update()
        {
            if (m_Orbital == null)
                return;

            if (LookEnabled && CursorController.IsLocked)
            {
                var delta = GameInput.Look.ReadValue<Vector2>() * (m_Sensitivity * GameSettings.LookSpeed);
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

            m_Orbital.Radius = Mathf.MoveTowards(m_Orbital.Radius, m_TargetRadius, m_RadiusSpeed * Time.deltaTime);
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
