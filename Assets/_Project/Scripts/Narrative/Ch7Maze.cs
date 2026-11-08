using System.Collections;
using UnityEngine;

namespace YBR.Narrative
{
    /// <summary>
    /// The Witch's maze (N-195, round 8): when she casts, walls rise out of the west yard's stones in a wave from her dais outwards, and sink again when she is gone.
    /// Built by Ch0GrayboxBuilder.Ch7MazeBuild (a fixed seed, the same maze every build). The pose is a pure function of k (<see cref="Pose"/>), so fixed-time samples can show it.
    /// MOTION: GOAL a spell taking hold of the castle, heavy, not quick. Each piece eases in and out (cubic) over the last 38% of the whole, so a wall gathers itself, moves,
    /// and settles; the far walls start first as it rises, the nearest wait 62%. Whole rise 5 s, the sinking the same backwards in 4.5 s (N-255: slower), never skipped.
    /// </summary>
    public class Ch7Maze : MonoBehaviour
    {
        public const float Depth = 3f, RiseSeconds = 5f, SinkSeconds = 4.5f, Spread = 0.62f;

        [SerializeField] Transform[] m_Pieces;
        [Tooltip("Each piece's wait, 0 by the dais to 1 at the far edge.")]
        [SerializeField] float[] m_Delay;
        [SerializeField] float[] m_RestY;
        [SerializeField] Transform m_Dais;
        [SerializeField] Transform m_Water;
        [SerializeField] Transform m_Entrance;
        [Tooltip("N-264: the dead end farthest (by the way through) from both the mouth and the barrel, facing its one way out.")]
        [SerializeField] Transform m_Deep;

        /// <summary>Where she stands when the walls come up: outside the maze's east side, facing in.</summary>
        public Transform Entrance => m_Entrance;
        /// <summary>N-264: where she wakes in the maze if she gave the Witch the shoes: its deepest dead end, facing the way out of it.</summary>
        public Transform Deep => m_Deep != null ? m_Deep : m_Entrance;
        /// <summary>The Witch's place: the top of the dais.</summary>
        public Transform Dais => m_Dais;
        /// <summary>The rain barrel at the far end: the water.</summary>
        public Transform Water => m_Water;
        public bool Up { get; private set; }

        public void Configure(Transform[] pieces, float[] delay, Transform dais, Transform water, Transform entrance, Transform deep)
        {
            m_Deep = deep;
            m_Pieces = pieces;
            m_Delay = delay;
            m_RestY = new float[pieces.Length];
            for (int i = 0; i < pieces.Length; i++)
                m_RestY[i] = pieces[i].localPosition.y;
            m_Dais = dais;
            m_Water = water;
            m_Entrance = entrance;
        }

        /// <summary>0 all under the stones, 1 all standing.</summary>
        public void Pose(float k)
        {
            for (int i = 0; i < m_Pieces.Length; i++)
            {
                // N-236: the far walls first as it rises, so it closes in on her; sinking (k falling) the same order runs backwards, from the Witch outwards.
                float own = Mathf.Clamp01((k - (1f - m_Delay[i]) * Spread) / (1f - Spread));
                float eased = own < 0.5f ? 4f * own * own * own : 1f - Mathf.Pow(-2f * own + 2f, 3f) * 0.5f;     // N-255: in and out, not out alone
                var piece = m_Pieces[i];
                var at = piece.localPosition;
                at.y = m_RestY[i] - Depth * (1f - eased);
                piece.localPosition = at;
                piece.gameObject.SetActive(own > 0f);
            }
            Up = k >= 1f;
        }

        public IEnumerator Rise(bool up)
        {
            float seconds = up ? RiseSeconds : SinkSeconds;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                Pose(up ? k : 1f - k);
                yield return null;
            }
            Pose(up ? 1f : 0f);
        }
    }
}
