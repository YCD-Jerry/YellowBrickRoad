using UnityEngine;
using UnityEngine.Rendering;

namespace YBR.Gameplay
{
    /// <summary>
    /// Dorothy's farmhouse has two skins: the detailed Tripo shell outside (SM_HouseExterior, ART-187) and
    /// the plain house parts (HS_ walls and roof) whose inner faces make the room. The shell's walls lie
    /// inside the HS_ walls' thickness, so only one shows at a time: the shell while the camera is outdoors, the room's walls and
    /// roof while it is in the room. Whichever is hidden still casts its shadow, so the light never changes.
    /// Follows the house when it spins and flies (the room is in the house's own space).
    /// </summary>
    [ExecuteAlways]
    public class HouseShellSwap : MonoBehaviour
    {
        [SerializeField] Renderer[] m_Shell = System.Array.Empty<Renderer>();
        [SerializeField] Renderer[] m_Room = System.Array.Empty<Renderer>();
        [Tooltip("The room in the house's space: centre and size. The camera inside it sees the room's walls.")]
        [SerializeField] Bounds m_RoomBox = new(new Vector3(0f, 1.6f, 0f), new Vector3(7.0f, 3.6f, 6.0f));

        int m_State = -1;

        public void Configure(Renderer[] shell, Renderer[] room, Bounds roomBox)
        {
            m_Shell = shell;
            m_Room = room;
            m_RoomBox = roomBox;
            m_State = -1;
            Apply(false);
        }

        void OnEnable() => m_State = -1;

        void LateUpdate()
        {
            var camera = Camera.main;
            bool inside = camera != null && m_RoomBox.Contains(transform.InverseTransformPoint(camera.transform.position));
            Apply(inside);
        }

        void Apply(bool inside)
        {
            int state = inside ? 1 : 0;
            if (state == m_State)
                return;
            m_State = state;
            foreach (var r in m_Shell)
                if (r != null)
                    r.shadowCastingMode = inside ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            foreach (var r in m_Room)
                if (r != null)
                    r.shadowCastingMode = inside ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
        }
    }
}
