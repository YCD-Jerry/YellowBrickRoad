using Unity.Cinemachine;
using UnityEngine;
using YBR.Core;
using YBR.Gameplay;
using YBR.UI;

namespace YBR.WorldMap
{
    /// <summary>
    /// The big map's one Dorothy, Toto, camera and HUD (docs/BIGMAP_DESIGN.md 2.1), in the World scene. A
    /// tile's director has none of its own: it takes these (StoryDirector.Awake). Its being there is what
    /// "in the World" means everywhere else.
    /// </summary>
    [DefaultExecutionOrder(-2000)]
    public class WorldRig : MonoBehaviour
    {
        [Header("Systems")]
        [SerializeField] Hud m_Hud;
        [SerializeField] CursorController m_Cursor;
        [SerializeField] CameraLookDriver m_Look;
        [SerializeField] CinemachineCamera m_PlayerCamera;
        [SerializeField] CameraFx m_CameraFx;
        [SerializeField] ColorGrade m_Grade;

        [Header("Dorothy")]
        [SerializeField] PlayerController m_Player;
        [SerializeField] PlayerInteractor m_Interactor;
        [SerializeField] Transform m_Hand;
        [SerializeField] Light m_WarmGlow;
        [Tooltip("The basket of bread: Dorothy's from Chapter 1, the Scarecrow carries it from Chapter 2 on; one for the whole road.")]
        [SerializeField] GameObject m_Basket;

        [Header("Toto")]
        [SerializeField] CompanionFollower m_Toto;
        [SerializeField] Barker m_TotoBark;
        [SerializeField] CompanionAnimator m_TotoAnim;

        public static WorldRig Instance { get; private set; }

        public Hud Hud => m_Hud;
        public CursorController Cursor => m_Cursor;
        public CameraLookDriver Look => m_Look;
        public CinemachineCamera PlayerCamera => m_PlayerCamera;
        public CameraFx CameraFx => m_CameraFx;
        public ColorGrade Grade => m_Grade;
        public PlayerController Player => m_Player;
        public PlayerInteractor Interactor => m_Interactor;
        public Transform Hand => m_Hand;
        public Light WarmGlow => m_WarmGlow;
        public GameObject Basket => m_Basket;
        public CompanionFollower Toto => m_Toto;
        public Barker TotoBark => m_TotoBark;
        public CompanionAnimator TotoAnim => m_TotoAnim;

        void Awake()
        {
            Instance = this;
            WorldCast.Clear();
            if (m_Toto != null)
                WorldCast.Register(CastRole.Toto, m_Toto.transform);
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                WorldCast.Clear();
            }
        }
    }
}
