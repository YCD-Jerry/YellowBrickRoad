d = 'D:/GameDev/_wip/ch7/'


def patch(name, pairs):
    p = d + name
    s = open(p, encoding='utf8').read()
    for a, b in pairs:
        assert s.count(a) == 1, (name, a[:80])
        s = s.replace(a, b)
    open(p, 'w', encoding='utf8').write(s)


old_start = '''    public class Ch7Trash : Ch7Chore
    {'''
new_trash = '''    /// <summary>
    /// Take the rubbish out: the sack stands in the bin; take it anywhere on its upper half and lift. Straight up it comes, heavy (a beat behind the hand, swaying a
    /// little); pulled aside it catches on the rim: it pinches there, the bin rocks, it gives a little and no more, until the hand comes back over the middle. Clear
    /// of the rim it comes loose with a pop. N-253: grip, tolerance, weight and the catch made plainer.
    /// </summary>
    public class Ch7Trash : Ch7Chore
    {'''

patch('Ch7Chores.cs', [
    (old_start, new_trash),
    ('''        const float k_Straight = 0.06f, k_Clear = 0.03f;''', '''        const float k_Straight = 0.09f, k_Clear = 0.03f, k_Weight = 0.09f, k_Give = 0.025f;'''),
    ('''        public float Lean { get; private set; }
        public bool Caught { get; private set; }
        bool m_Holding;
        float m_Grip, m_NextRustle, m_NextBump;''', '''        public float Lean { get; private set; }
        public bool Caught { get; private set; }
        /// <summary>How hard the rim is pinching the sack (0-1): it narrows there and creases.</summary>
        public float Pinch { get; private set; }
        /// <summary>The bin rocking from the last catch, 1 just hit, dying away.</summary>
        public float Rock { get; private set; }
        /// <summary>How the sack swings as it is carried (-1 to 1), from the hand's sideways speed.</summary>
        public float Swing { get; private set; }
        /// <summary>Whether a hand has it.</summary>
        public bool Holding => m_Holding;
        bool m_Holding, m_WasCaught;
        float m_Grip, m_Want, m_NextRustle, m_NextBump, m_LastX;'''),
    ('''            float top = Bottom + BagHeight;
            if (pressed && Mathf.Abs(pointer.x - X) < BagHalf * 1.8f && pointer.y > top - 0.26f && pointer.y < top + 0.12f)
            {
                m_Holding = true;
                m_Grip = pointer.y - Bottom;
            }
            if (!held)
                m_Holding = false;
            float off = pointer.x - BinX;
            bool inside = Bottom < Rim + k_Clear;
            Caught = m_Holding && inside && Mathf.Abs(off) > k_Straight;
            float leanTo = Caught ? Mathf.Clamp(off / 0.15f, -1f, 1f) : 0f;
            Lean = Mathf.Lerp(Lean, leanTo, 1f - Mathf.Exp(-dt / 0.06f));
            if (!m_Holding || Done)
                return;
            if (Caught)
            {
                // Rubbing on the rim: it leans toward the hand and stays where it is.
                X = BinX + Mathf.Clamp(off, -0.012f, 0.012f);
                if (m_NextBump <= 0f && pointer.y - m_Grip > Bottom + 0.01f)
                {
                    m_NextBump = 0.5f;
                    Sound("SFX-177_sack_rim_rub", 0.6f);
                }
                return;
            }
            // Straight up: it follows the hand, never back down into the bin.
            float want = Mathf.Clamp(pointer.y - m_Grip, Start, 1f);
            if (want > Bottom + 0.002f && m_NextRustle <= 0f)
            {
                m_NextRustle = 0.3f;
                Sound("SFX-23_quilt_rustle", 0.5f);
            }
            Bottom = Mathf.Max(Bottom, want);
            X = inside ? BinX + Mathf.Clamp(off, -k_Straight, k_Straight) : pointer.x;
            Progress = Mathf.Clamp01((Bottom - Start) / (Rim + k_Clear - Start));
            if (Done)
                Sound("SFX-178_sack_out_bucket", 0.8f);''', '''            float top = Bottom + BagHeight;
            // Anywhere on its upper half (and a little above its neck), and a generous width.
            if (pressed && Mathf.Abs(pointer.x - X) < BagHalf * 2f && pointer.y > Bottom + BagHeight * 0.5f && pointer.y < top + 0.14f)
            {
                m_Holding = true;
                m_Grip = pointer.y - Bottom;
                m_Want = Bottom;
                m_LastX = pointer.x;
            }
            if (!held)
                m_Holding = false;
            float off = pointer.x - BinX;
            bool inside = Bottom < Rim + k_Clear;
            Caught = m_Holding && inside && Mathf.Abs(off) > k_Straight;
            if (Caught && !m_WasCaught)
            {
                Rock = 1f;     // it bites on the rim: the bin rocks
                Sound("SFX-177_sack_rim_rub", 0.7f);
                m_NextBump = 0.5f;
            }
            m_WasCaught = Caught;
            Rock = Mathf.MoveTowards(Rock, 0f, dt / 0.6f);
            float leanTo = Caught ? Mathf.Clamp(off / 0.15f, -1f, 1f) : 0f;
            Lean = Mathf.Lerp(Lean, leanTo, 1f - Mathf.Exp(-dt / 0.06f));
            Pinch = Mathf.Lerp(Pinch, Caught ? Mathf.Clamp01((Mathf.Abs(off) - k_Straight) / 0.1f + 0.4f) : 0f, 1f - Mathf.Exp(-dt / 0.05f));
            // Its swing: the hand's sideways speed, carried and dying away like a weight on a string.
            float sideways = m_Holding && !Caught && dt > 0f ? (pointer.x - m_LastX) / dt : 0f;
            m_LastX = pointer.x;
            Swing = Mathf.Lerp(Swing, Mathf.Clamp(-sideways * 0.8f, -1f, 1f), 1f - Mathf.Exp(-dt / 0.12f));
            if (!float.IsFinite(Swing))
                Swing = 0f;
            if (!m_Holding || Done)
                return;
            float want = Mathf.Clamp(pointer.y - m_Grip, Start, 1f);
            if (Caught)
            {
                // Caught on the rim: it leans to the hand and gives a little upward, no more, and the rim scrapes as she pulls.
                X = BinX + Mathf.Clamp(off, -0.012f, 0.012f);
                m_Want = Mathf.Min(Mathf.Max(m_Want, want), Bottom + k_Give);
                Bottom = Mathf.Lerp(Bottom, Mathf.Min(m_Want, Bottom + k_Give), 1f - Mathf.Exp(-dt / 0.2f));
                if (m_NextBump <= 0f && want > Bottom + 0.01f)
                {
                    m_NextBump = 0.5f;
                    Rock = Mathf.Max(Rock, 0.5f);
                    Sound("SFX-177_sack_rim_rub", 0.6f);
                }
                return;
            }
            // Straight up: it follows the hand a beat behind (it is heavy), never back down into the bin.
            m_Want = Mathf.Max(m_Want, want);
            if (m_Want > Bottom + 0.004f && m_NextRustle <= 0f)
            {
                m_NextRustle = 0.3f;
                Sound("SFX-23_quilt_rustle", 0.5f);
            }
            Bottom = Mathf.Lerp(Bottom, m_Want, 1f - Mathf.Exp(-dt / k_Weight));
            if (m_Want - Bottom < 0.002f)
                Bottom = m_Want;
            X = inside ? BinX + Mathf.Clamp(off, -k_Straight, k_Straight) : pointer.x;
            Progress = Mathf.Clamp01((Bottom - Start) / (Rim + k_Clear - Start));
            if (Done)
                Sound("SFX-178_sack_out_bucket", 0.8f);     // it comes loose with a pop'''),
])

patch('Ch7ChorePanel.cs', [
    ('''                case Ch7Trash trash when m_Bag != null:
                    m_Bag.anchoredPosition = PictureAt(new Vector2(trash.X, trash.Bottom));
                    m_Bag.localRotation = Quaternion.Euler(0f, 0f, -9f * trash.Lean);
                    m_Rim.GetComponent<Image>().color = new Color(0.95f, 0.72f, 0.5f, trash.Caught ? 0.7f : 0f);
                    break;''', '''                case Ch7Trash trash when m_Bag != null:
                    // The sack: where the rules have it, leaning to the hand when caught, swinging as it is carried; pinched narrow and a little short where the rim
                    // bites. The bin rocks on its foot when it catches (a damped shake, a few degrees).
                    m_Bag.anchoredPosition = PictureAt(new Vector2(trash.X, trash.Bottom));
                    m_Bag.localRotation = Quaternion.Euler(0f, 0f, -9f * trash.Lean + 7f * trash.Swing);
                    m_Bag.localScale = new Vector3(1f - 0.14f * trash.Pinch, 1f - 0.04f * trash.Pinch, 1f);
                    float rock = trash.Rock * trash.Rock * Mathf.Sin(t * 38f) * 2.2f;
                    if (m_BinBack != null)
                        m_BinBack.localRotation = m_BinFront.localRotation = Quaternion.Euler(0f, 0f, rock);
                    m_Rim.GetComponent<Image>().color = new Color(0.95f, 0.72f, 0.5f, 0.75f * trash.Pinch);
                    break;'''),
    ('''            Art("BinBack", BinBack, binFoot, binArtHigh, binPivot);''', '''            m_BinBack = Art("BinBack", BinBack, binFoot, binArtHigh, binPivot);'''),
    ('''            Art("BinFront", BinFront, binFoot, binArtHigh, binPivot);''', '''            m_BinFront = Art("BinFront", BinFront, binFoot, binArtHigh, binPivot);'''),
    ('''        Image m_WallGlow;''', '''        Image m_WallGlow;
        RectTransform m_BinBack, m_BinFront;'''),
])
print('ok')
