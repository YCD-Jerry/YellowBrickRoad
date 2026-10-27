using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Swaps a character's painted face without a second model. The face is a thin decal mesh on the head
    /// whose material shows one cell of a face atlas (white background, multiply blend); this picks the cell.
    /// Cells run left to right, top to bottom, in the order of <see cref="Face"/> (ART-132F: 4 columns x 3 rows).
    /// </summary>
    public class FaceExpression : MonoBehaviour
    {
        public enum Face
        {
            Smile,
            Happy,
            Puzzled,
            Worried,
            Sad,
            Thinking,
            Surprised,
            EyesOpen,
            EyesClosed,
            MouthAh,
            MouthOh,
            Determined,
        }

        [SerializeField] Renderer m_Decal;
        [SerializeField] int m_Columns = 4;
        [SerializeField] int m_Rows = 3;
        [SerializeField] Face m_Start = Face.Smile;
        [Tooltip("Blink now and then while the face has open eyes. 0 turns blinking off.")]
        [SerializeField] Vector2 m_BlinkEvery = new(2.5f, 5f);
        [SerializeField] float m_BlinkTime = 0.12f;
        [SerializeField] float m_TalkStep = 0.13f;

        static readonly int k_BaseMapST = Shader.PropertyToID("_BaseMap_ST");
        static readonly int k_MainTexST = Shader.PropertyToID("_MainTex_ST");

        MaterialPropertyBlock m_Block;
        Face m_Current;
        bool m_Talking;
        float m_NextBlink;
        float m_BlinkEnd;
        float m_NextTalkStep;
        int m_TalkIndex;

        public Face Current => m_Current;

        /// <summary>While true the mouth flaps between two open shapes; set false to return to the held face.</summary>
        public bool Talking
        {
            get => m_Talking;
            set
            {
                if (m_Talking == value) return;
                m_Talking = value;
                if (!value) Apply(m_Current);
            }
        }

        void Awake()
        {
            m_Block = new MaterialPropertyBlock();
            Set(m_Start);
            ScheduleBlink();
        }

        /// <summary>Hold a face until another is set.</summary>
        public void Set(Face face)
        {
            m_Current = face;
            if (!m_Talking) Apply(face);
        }

        /// <summary>Same as <see cref="Set(Face)"/> but by name, for directors that read it from data. Unknown names are ignored.</summary>
        public void Set(string faceName)
        {
            if (System.Enum.TryParse(faceName, true, out Face face)) Set(face);
        }

        void Update()
        {
            float now = Time.time;
            if (m_Talking)
            {
                if (now >= m_NextTalkStep)
                {
                    m_NextTalkStep = now + m_TalkStep;
                    m_TalkIndex = (m_TalkIndex + Random.Range(1, 3)) % 3;
                    Apply(m_TalkIndex == 0 ? Face.EyesOpen : m_TalkIndex == 1 ? Face.MouthAh : Face.MouthOh);
                }
                return;
            }

            if (m_BlinkEvery.y <= 0f || !HasOpenEyes(m_Current)) return;
            if (m_BlinkEnd > 0f && now >= m_BlinkEnd)
            {
                m_BlinkEnd = 0f;
                Apply(m_Current);
                ScheduleBlink();
            }
            else if (m_BlinkEnd <= 0f && now >= m_NextBlink)
            {
                m_BlinkEnd = now + m_BlinkTime;
                Apply(Face.EyesClosed);
            }
        }

        static bool HasOpenEyes(Face face) => face != Face.Happy && face != Face.EyesClosed;

        void ScheduleBlink() => m_NextBlink = Time.time + Random.Range(m_BlinkEvery.x, m_BlinkEvery.y);

        void Apply(Face face)
        {
            if (m_Decal == null) return;
            int index = (int)face;
            int col = index % m_Columns;
            int row = index / m_Columns;
            var st = new Vector4(1f / m_Columns, 1f / m_Rows, col / (float)m_Columns, 1f - (row + 1f) / m_Rows);
            m_Decal.GetPropertyBlock(m_Block);
            m_Block.SetVector(k_BaseMapST, st);
            m_Block.SetVector(k_MainTexST, st);
            m_Decal.SetPropertyBlock(m_Block);
        }
    }
}
