d = 'D:/GameDev/_wip/ch7/'


def patch(name, pairs):
    p = d + name
    s = open(p, encoding='utf8').read()
    for a, b in pairs:
        assert s.count(a) == 1, (name, a[:80])
        s = s.replace(a, b)
    open(p, 'w', encoding='utf8').write(s)


patch('Ch7Chores.cs', [
    # The sack's top third above the rim from the start (ART-344): it reads at once as the thing to lift.
    ('''        public const float BinX = 0.5f, BinHalf = 0.13f, Rim = 0.62f, BagHalf = 0.1f, BagHeight = 0.52f, Start = 0.12f;''',
     '''        public const float BinX = 0.5f, BinHalf = 0.13f, Rim = 0.62f, BagHalf = 0.1f, BagHeight = 0.52f, Start = Rim - BagHeight * 2f / 3f;'''),
    ('''        /// <summary>Whether a hand has it.</summary>
        public bool Holding => m_Holding;''', '''        /// <summary>Whether a hand has it.</summary>
        public bool Holding => m_Holding;
        /// <summary>Whether the hand is over where it can be taken (and not holding it yet).</summary>
        public bool Hover { get; private set; }'''),
    ('''            // Anywhere on its upper half (and a little above its neck), and a generous width.
            if (pressed && Mathf.Abs(pointer.x - X) < BagHalf * 2f && pointer.y > Bottom + BagHeight * 0.5f && pointer.y < top + 0.14f)
            {''', '''            // Anywhere on its upper half (and a little above its neck), and a generous width.
            bool over = Mathf.Abs(pointer.x - X) < BagHalf * 2f && pointer.y > Bottom + BagHeight * 0.5f && pointer.y < top + 0.14f;
            Hover = over && !m_Holding && !Done;
            if (pressed && over)
            {'''),
])

patch('Ch7ChorePanel.cs', [
    # The rubbish smaller and lower, so the sack rises and pops under the words; its beads lower with it.
    ('''            (m_PicW, m_PicH) = kind == Kind.Scrub ? (1296f, 810f) : (1440f, 810f);''',
     '''            (m_PicW, m_PicH) = kind == Kind.Scrub ? (1296f, 810f) : kind == Kind.Trash ? (1440f * k_TrashScale, 810f * k_TrashScale) : (1440f, 810f);'''),
    ('''            m_Picture.anchoredPosition = new Vector2(0f, kind == Kind.Scrub ? -40f : -30f);''',
     '''            m_Picture.anchoredPosition = new Vector2(0f, kind == Kind.Scrub ? -40f : kind == Kind.Trash ? k_TrashFoot + m_PicH * 0.5f : -30f);'''),
    ('''                bead.anchoredPosition = new Vector2((i - (steps - 1) * 0.5f) * k_BeadGap, k_BeadY);''',
     '''                bead.anchoredPosition = new Vector2((i - (steps - 1) * 0.5f) * k_BeadGap, kind == Kind.Trash ? k_TrashBeadY : k_BeadY);'''),
    ('''        const float k_ScreenW = 1920f, k_ScreenH = 1080f, k_Edge = 48f, k_BeadY = -458f, k_BeadSize = 46f, k_BeadGap = 64f;''',
     '''        const float k_ScreenW = 1920f, k_ScreenH = 1080f, k_Edge = 48f, k_BeadY = -458f, k_BeadSize = 46f, k_BeadGap = 64f;
        // The rubbish job's picture: four fifths the size, its foot 460 px below the middle, so the sack lifted and popping stays under the words; its beads under it.
        const float k_TrashScale = 0.8f, k_TrashFoot = -460f, k_TrashBeadY = -505f;'''),
    # The neck: a warm ring when the hand is over it, the sack swelling a little; held, squeezed. A crease where the rim bites.
    ('''            m_BinFront = Art("BinFront", BinFront, binFoot, binArtHigh, binPivot);''',
     '''            m_Crease = Part("Crease", m_Picture, Vector2.zero, new Vector2(mouthW * 0.8f, 22f), new Color(0.12f, 0.07f, 0.03f, 0f), SoftSprite).GetComponent<Image>();
            m_NeckGlow = Part("NeckGlow", m_Picture, Vector2.zero, new Vector2(mouthW * 0.75f, 110f), new Color(1f, 0.8f, 0.45f, 0f), SoftSprite).GetComponent<Image>();
            m_BinFront = Art("BinFront", BinFront, binFoot, binArtHigh, binPivot);'''),
    ('''        RectTransform m_BinBack, m_BinFront;''', '''        RectTransform m_BinBack, m_BinFront;
        Image m_Crease, m_NeckGlow;'''),
    ('''                    m_Bag.anchoredPosition = PictureAt(new Vector2(trash.X, trash.Bottom));
                    m_Bag.localRotation = Quaternion.Euler(0f, 0f, -14f * trash.Lean + 7f * trash.Swing);
                    m_Bag.localScale = new Vector3(1f - 0.2f * trash.Pinch, 1f - 0.05f * trash.Pinch, 1f);''',
     '''                    // It leans about where it rests on the rim (while it is in the bin), so leaning never sinks it back in.
                    float angle = -14f * trash.Lean + 7f * trash.Swing;
                    var foot = PictureAt(new Vector2(trash.X, trash.Bottom));
                    var hinge = new Vector2(foot.x, PictureAt(new Vector2(0f, Mathf.Clamp(Ch7Trash.Rim, trash.Bottom, trash.Bottom + Ch7Trash.BagHeight))).y);
                    m_Bag.anchoredPosition = hinge + (Vector2)(Quaternion.Euler(0f, 0f, angle) * (foot - hinge));
                    m_Bag.localRotation = Quaternion.Euler(0f, 0f, angle);
                    float swell = trash.Hover ? 1f + 0.025f * (0.5f + 0.5f * Mathf.Sin(t * 7f)) : 1f, squeeze = trash.Holding ? 0.97f : 1f;
                    m_Bag.localScale = new Vector3((1f - 0.2f * trash.Pinch) * swell * squeeze, (1f - 0.05f * trash.Pinch) * swell, 1f);
                    var neck = hinge + (Vector2)(Quaternion.Euler(0f, 0f, angle) * (foot + new Vector2(0f, Ch7Trash.BagHeight * m_PicH * 1.02f) - hinge));
                    m_NeckGlow.rectTransform.anchoredPosition = neck;
                    m_NeckGlow.color = new Color(1f, 0.8f, 0.45f, trash.Hover ? 0.42f + 0.12f * Mathf.Sin(t * 7f) : trash.Holding ? 0.22f : 0f);
                    m_Crease.rectTransform.anchoredPosition = new Vector2(hinge.x, hinge.y + 6f);
                    m_Crease.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle * 0.5f);
                    m_Crease.color = new Color(0.12f, 0.07f, 0.03f, 0.6f * trash.Pinch);'''),
    # The fling no longer arcs up into the words.
    ('''new Vector2(e * m_PicW * 0.55f, 46f * hop + Mathf.Sin(k * Mathf.PI) * 60f - e * 120f);''',
     '''new Vector2(e * m_PicW * 0.6f, 40f * hop + Mathf.Sin(k * Mathf.PI) * 14f - e * 160f);'''),
])
print('ok')
