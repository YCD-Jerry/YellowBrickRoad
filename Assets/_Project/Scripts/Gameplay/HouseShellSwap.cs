using UnityEngine;
using UnityEngine.Rendering;

namespace YBR.Gameplay
{
    /// <summary>
    /// Dorothy's farmhouse has two skins: the detailed Tripo shell (SM_HouseExterior, ART-187), both faces drawn, its
    /// windows and door real openings; and the plain house parts (HS_ walls and roof). The shell shows from everywhere,
    /// so the room is the same wherever the camera stands; the HS_ parts stay as shadow casters only, or the
    /// sun would light the shell's inner faces straight through it. It used to swap to the HS_ walls with the camera inside
    /// m_RoomBox, which flipped between the two looks whenever the camera came near a wall, real windows one moment
    /// and opaque panes the next (the user's note, 2026-11-02). m_RoomWallsIndoors brings that swap back:
    /// the shell while the camera is outdoors, the room's walls and roof while it is in the room, whichever is
    /// hidden still casting its shadow. Follows the house when it spins and flies (the room is in the house's own space).
    /// </summary>
    [ExecuteAlways]
    public class HouseShellSwap : MonoBehaviour
    {
        [SerializeField] Renderer[] m_Shell = System.Array.Empty<Renderer>();
        [SerializeField] Renderer[] m_Room = System.Array.Empty<Renderer>();
        [Tooltip("Show the plain HS_ walls and roof with the camera in the room, instead of the shell's far side.")]
        [SerializeField] bool m_RoomWallsIndoors;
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
            if (!m_RoomWallsIndoors)
            {
                Apply(false);
                return;
            }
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
