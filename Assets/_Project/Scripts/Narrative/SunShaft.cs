using UnityEngine;

namespace YBR.Narrative
{
    /// <summary>
    /// One soft shaft of sunlight through the air of Oz (the user, 2026-11-02: "the sun should be brighter here, we should
    /// feel this land is full of magic"): a long additive quad along the sun's direction, turned about that line to face the
    /// camera, breathing very slowly. No collider.
    /// </summary>
    public class SunShaft : MonoBehaviour
    {
        [SerializeField] float m_Strength = 0.12f;
        [SerializeField] float m_Phase;

        static readonly int k_BaseColor = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock m_Block;
        Renderer m_Renderer;
        Vector3 m_Along;

        public void Configure(float strength, float phase, Vector3 along)
        {
            m_Strength = strength;
            m_Phase = phase;
            m_Along = along.normalized;
        }

        void OnEnable() => FaceCamera(Camera.main != null ? Camera.main.transform.position : transform.position + Vector3.back);

        void LateUpdate()
        {
            var camera = Camera.main;
            if (camera != null)
                FaceCamera(camera.transform.position);
        }

        public void FaceCamera(Vector3 eye)
        {
            if (m_Along == Vector3.zero)
                m_Along = RenderSettings.sun != null ? -RenderSettings.sun.transform.forward : Vector3.up;
            var toEye = Vector3.ProjectOnPlane(eye - transform.position, m_Along);
            if (toEye.sqrMagnitude < 0.01f)
                return;
            transform.rotation = Quaternion.LookRotation(-toEye, m_Along);
            m_Renderer ??= GetComponent<Renderer>();
            m_Block ??= new MaterialPropertyBlock();
            // Weaker close up, where a flat quad would give itself away; breathing.
            float near = Mathf.Clamp01((toEye.magnitude - 2.5f) / 6f);
            float breath = 0.85f + 0.15f * Mathf.Sin(Time.time * 0.35f + m_Phase);
            m_Block.SetColor(k_BaseColor, new Color(1f, 0.93f, 0.72f, m_Strength * near * breath));
            m_Renderer.SetPropertyBlock(m_Block);
        }
    }
}
