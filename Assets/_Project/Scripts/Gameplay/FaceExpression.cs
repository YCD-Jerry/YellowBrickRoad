using UnityEngine;
using YBR.UI;

namespace YBR.Gameplay
{
    /// <summary>
    /// Swaps a character's painted face without a second model. The face is a thin decal mesh on the head
    /// whose material shows one cell of a face atlas (white background, multiply blend); this picks the cell.
    /// Cells run left to right, top to bottom, in the order of <see cref="Face"/> (ART-132F: 4 columns x 3 rows).
    /// At run time the decal becomes two halves, so the mouth can work while the eyes and brows keep the held face (N-92).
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
        [Tooltip("The mouth works while a line's speaker key ends with this (Hud.SpeakerKey), so it follows skips and changes of speaker.")]
        [SerializeField] string m_SpeakerKeyEnd = "spk_scarecrow";

        static readonly int k_BaseMapST = Shader.PropertyToID("_BaseMap_ST");
        static readonly int k_MainTexST = Shader.PropertyToID("_MainTex_ST");

        // Measured on T_ScarecrowFaces, as fractions of a cell's height from its top (452 px; the check is measure_faces.py, N-92).
        // The rows sit at different heights: eyes at 190, 158 and 127 px. Lifted by these, the eyes and mouths of all three line up,
        // and the extra at the top of the window is the blank bottom of the row above.
        static readonly float[] k_RowLift = { 0f, 32f / 452f, 63f / 452f };
        // Between the cheeks (lowest 288 px once lifted) and the mouths (highest 332 px).
        const float k_Split = 310f / 452f;
        const float k_MouthCentre = 369f / 452f;
        const float k_MouthAjar = 0.6f;     // the small open mouth at this height is the half-way shape

        MaterialPropertyBlock m_Block;
        Renderer m_Mouth;
        Vector3 m_DecalPosition;
        float m_DecalHeight;
        bool m_Flapping;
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
            }
        }

        void Awake()
        {
            m_Block = new MaterialPropertyBlock();
            SplitDecal();
            Set(m_Start);
            ScheduleBlink();
        }

        /// <summary>Hold a face until another is set.</summary>
        public void Set(Face face)
        {
            m_Current = face;
            ApplyEyes(face);
            if (!m_Flapping) ApplyMouth(face, 1f);
        }

        /// <summary>Same as <see cref="Set(Face)"/> but by name, for directors that read it from data. Unknown names are ignored.</summary>
        public void Set(string faceName)
        {
            if (System.Enum.TryParse(faceName, true, out Face face)) Set(face);
        }

        void Update()
        {
            float now = Time.time;
            string speaker = Hud.SpeakerKey;
            bool flap = m_Talking || (speaker != null && speaker.EndsWith(m_SpeakerKeyEnd, System.StringComparison.Ordinal));
            if (flap)
            {
                if (now >= m_NextTalkStep)
                {
                    m_NextTalkStep = now + m_TalkStep;
                    m_TalkIndex = (m_TalkIndex + Random.Range(1, 3)) % 3;
                    if (m_TalkIndex == 0)
                        ApplyMouth(m_Current, 1f);
                    else
                        ApplyMouth(Face.MouthOh, m_TalkIndex == 1 ? k_MouthAjar : 1f);
                }
            }
            else if (m_Flapping)
                ApplyMouth(m_Current, 1f);
            m_Flapping = flap;

            if (m_BlinkEvery.y <= 0f || !HasOpenEyes(m_Current)) return;
            if (m_BlinkEnd > 0f && now >= m_BlinkEnd)
            {
                m_BlinkEnd = 0f;
                ApplyEyes(m_Current);
                ScheduleBlink();
            }
            else if (m_BlinkEnd <= 0f && now >= m_NextBlink)
            {
                m_BlinkEnd = now + m_BlinkTime;
                ApplyEyes(Face.EyesClosed);
            }
        }

        static bool HasOpenEyes(Face face) => face != Face.Happy && face != Face.EyesClosed;

        void ScheduleBlink() => m_NextBlink = Time.time + Random.Range(m_BlinkEvery.x, m_BlinkEvery.y);

        /// <summary>The built decal stays the eyes and brows, cut down to the part above the mouth; a copy of it is the mouth.</summary>
        void SplitDecal()
        {
            if (m_Decal == null) return;
            var decal = m_Decal.transform;
            m_DecalPosition = decal.localPosition;
            m_DecalHeight = decal.localScale.y;
            m_Mouth = Instantiate(m_Decal, decal.parent);
            m_Mouth.name = "FaceMouth";
            PlaceSlice(decal, k_Split / 2f, k_Split);
        }

        /// <summary>Puts a slice on the mount: its centre so far down the whole face (0 top, 1 bottom), and that share of its height.</summary>
        void PlaceSlice(Transform slice, float centre, float height)
        {
            slice.localPosition = m_DecalPosition + slice.localRotation * Vector3.up * ((0.5f - centre) * m_DecalHeight);
            var scale = slice.localScale;
            scale.y = height * m_DecalHeight;
            slice.localScale = scale;
        }

        void ApplyEyes(Face face) => ShowSlice(m_Decal, face, 0f, k_Split);

        /// <summary>The mouth of that cell, at that height, staying centred where every mouth is.</summary>
        void ApplyMouth(Face face, float height)
        {
            if (m_Mouth == null) return;
            ShowSlice(m_Mouth, face, k_Split, 1f);
            float centre = (k_Split + 1f) / 2f;
            PlaceSlice(m_Mouth.transform, k_MouthCentre + (centre - k_MouthCentre) * height, (1f - k_Split) * height);
        }

        /// <summary>Shows the part of a cell between two heights (0 top, 1 bottom), with its row lifted into line.</summary>
        void ShowSlice(Renderer slice, Face face, float top, float bottom)
        {
            if (slice == null) return;
            int index = (int)face;
            int col = index % m_Columns;
            int row = index / m_Columns;
            float lift = row < k_RowLift.Length ? k_RowLift[row] : 0f;
            var st = new Vector4(1f / m_Columns, (bottom - top) / m_Rows, col / (float)m_Columns, 1f - (row + bottom - lift) / m_Rows);
            slice.GetPropertyBlock(m_Block);
            m_Block.SetVector(k_BaseMapST, st);
            m_Block.SetVector(k_MainTexST, st);
            slice.SetPropertyBlock(m_Block);
        }
    }
}
