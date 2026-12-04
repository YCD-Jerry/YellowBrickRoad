using UnityEngine;
using YBR.Core;

namespace YBR.Gameplay
{
    /// <summary>Camera-relative third-person movement on a CharacterController. No jumping by design.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] Transform m_CameraTransform;
        [SerializeField] float m_WalkSpeed = 1.4f;   // a 12-year-old's ordinary walk; Shift runs
        [SerializeField] float m_RunSpeed = 4.2f;
        [SerializeField] float m_Acceleration = 14f;
        [SerializeField] float m_TurnSpeed = 720f;
        [SerializeField] float m_Gravity = -20f;

        CharacterController m_Controller;
        Vector3 m_PlanarVelocity;
        float m_VerticalSpeed;
        ForwardDash m_Dash;

        public bool InputEnabled { get; set; } = true;
        public float SpeedMultiplier { get; set; } = 1f;
        /// <summary>A short walk the story asks of her (world direction, flat), with the input off: the same acceleration, turn, gait and bumps as walking.</summary>
        public Vector3 StoryDirection { get; set; }
        public bool IsSprinting { get; private set; }
        public float DistanceMoved { get; private set; }
        public Vector3 PlanarVelocity => m_PlanarVelocity;

        void Awake()
        {
            m_Controller = GetComponent<CharacterController>();
            if (m_CameraTransform == null && Camera.main != null)
                m_CameraTransform = Camera.main.transform;
            GameInput.EnsureEnabled();
        }

        void Update()
        {
            var input = InputEnabled ? Vector2.ClampMagnitude(GameInput.Move.ReadValue<Vector2>(), 1f) : Vector2.zero;

            var forward = m_CameraTransform != null
                ? Vector3.ProjectOnPlane(m_CameraTransform.forward, Vector3.up)
                : transform.forward;
            if (forward.sqrMagnitude < 0.0001f)
                forward = transform.forward;
            forward.Normalize();
            var right = Vector3.Cross(Vector3.up, forward);
            var direction = StoryDirection.sqrMagnitude > 0f ? StoryDirection : forward * input.y + right * input.x;

            bool dashing = m_Dash.Step(transform.forward, InputEnabled && StoryDirection == Vector3.zero, ref direction);
            bool moving = direction.sqrMagnitude > 0.0001f;
            IsSprinting = moving && InputEnabled && (dashing || GameInput.Sprint.IsPressed());
            float speed = (IsSprinting ? m_RunSpeed : m_WalkSpeed) * SpeedMultiplier;

            m_PlanarVelocity = Vector3.MoveTowards(m_PlanarVelocity, direction * speed, m_Acceleration * Time.deltaTime);
            if (moving)
            {
                var targetRotation = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, m_TurnSpeed * Time.deltaTime);
            }

            m_VerticalSpeed = m_Controller.isGrounded ? -2f : m_VerticalSpeed + m_Gravity * Time.deltaTime;

            var before = transform.position;
            // Companions are not pushed about (G-9): her step stops at them and slides round them.
            m_Controller.Move(CompanionFollower.ClipHerStep(transform, m_PlanarVelocity * Time.deltaTime) + Vector3.up * m_VerticalSpeed * Time.deltaTime);
            var moved = transform.position - before;
            moved.y = 0f;
            DistanceMoved += moved.magnitude;
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            m_Controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            m_Controller.enabled = true;
            m_PlanarVelocity = Vector3.zero;
            m_VerticalSpeed = 0f;
        }

        void OnDisable() => m_Dash = default;

        public void FaceTowards(Vector3 point)
        {
            var flat = Vector3.ProjectOnPlane(point - transform.position, Vector3.up);
            if (flat.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(flat);
        }
    }

    /// <summary>A right click runs briefly in the character's facing direction.</summary>
    public struct ForwardDash
    {
        const float k_Seconds = 0.6f;
        Vector3 m_Direction;
        float m_TimeLeft;

        public bool Step(Vector3 forward, bool canMove, ref Vector3 direction)
        {
            if (GamePause.IsPaused)
                return false;
            if (!canMove)
            {
                m_TimeLeft = 0f;
                return false;
            }
            if (m_TimeLeft <= 0f && GameInput.Dash.WasPressedThisFrame())
            {
                m_Direction = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
                m_TimeLeft = k_Seconds;
            }
            if (m_TimeLeft <= 0f)
                return false;
            direction = m_Direction;
            m_TimeLeft -= Time.deltaTime;
            return true;
        }
    }
}
