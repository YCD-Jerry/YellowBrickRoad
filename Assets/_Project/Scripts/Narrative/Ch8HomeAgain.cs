using UnityEngine;

namespace YBR.Narrative
{
    /// <summary>
    /// Chapter 8's homecoming plays on the prologue's own farm (N-184, the user: reuse the scene, the new house, the old red shed).
    /// Chapter 8 sets <see cref="Requested"/> and loads the prologue; this, in the prologue's scene, before anything wakes, hides the
    /// prologue's house and people and shows the new house, the farmyard and the homecoming's own director (a Ch8Director with its
    /// home-only switch), so the NavMesh is baked round the new house. Ch0Director sees the request and does nothing.
    /// </summary>
    [DefaultExecutionOrder(-600)]
    public class Ch8HomeAgain : MonoBehaviour
    {
        /// <summary>The next load of the prologue's scene is Chapter 8's homecoming. Used up by that load.</summary>
        public static bool Requested;

        /// <summary>This load of the prologue's scene is the homecoming (read by Ch0Director at its start).</summary>
        public static bool Active { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => Requested = Active = false;

        [Tooltip("The prologue's own: its house, Em and Henry at the door, his chair, the stick.")]
        [SerializeField] GameObject[] m_Prologue;
        [Tooltip("The homecoming's: the new house and the farmyard, and its director.")]
        [SerializeField] GameObject[] m_Home;

        void Awake()
        {
            // Once only: the prologue chosen from the menu afterwards is the prologue.
            Active = Requested;
            Requested = false;
            if (!Active)
                return;
            foreach (var one in m_Prologue)
                if (one != null)
                    one.SetActive(false);
            foreach (var one in m_Home)
                if (one != null)
                    one.SetActive(true);
        }
    }
}
