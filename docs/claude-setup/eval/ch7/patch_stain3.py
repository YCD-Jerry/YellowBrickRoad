d = 'D:/GameDev/_wip/ch7/'


def patch(name, pairs):
    p = d + name
    s = open(p, encoding='utf8').read()
    for a, b in pairs:
        assert s.count(a) == 1, (name, a[:80])
        s = s.replace(a, b)
    open(p, 'w', encoding='utf8').write(s)


patch('Ch7Chores.cs', [
    ('''        /// <summary>Goes up whenever the grime changes, so a drawing of it is redone only then.</summary>
        public int Version { get; private set; }''', '''        /// <summary>Goes up whenever the grime changes, so a drawing of it is redone only then.</summary>
        public int Version { get; private set; }

        // Where the grime has changed since the drawing last asked (0-1 over the picture); everywhere once a patch goes at once.
        Rect m_Changed;
        bool m_AnyChange, m_AllChanged = true;

        /// <summary>Where the grime changed since the last call (the whole picture the first time and when a patch goes), or false if nowhere.</summary>
        public bool TakeChanged(out Rect where)
        {
            where = m_AllChanged ? new Rect(0f, 0f, 1f, 1f) : m_Changed;
            bool any = m_AllChanged || m_AnyChange;
            m_AllChanged = m_AnyChange = false;
            return any;
        }

        void Changed(Vector2 at)
        {
            // The brush's reach about the hand (v wider, as the picture squeezes it), a cell's width more each way for the drawing's blending.
            var reach = new Vector2(k_Brush + 2f / W, k_Brush / 0.625f + 2f / H);
            var rect = Rect.MinMaxRect(at.x - reach.x, at.y - reach.y, at.x + reach.x, at.y + reach.y);
            m_Changed = m_AnyChange ? Rect.MinMaxRect(Mathf.Min(m_Changed.xMin, rect.xMin), Mathf.Min(m_Changed.yMin, rect.yMin), Mathf.Max(m_Changed.xMax, rect.xMax), Mathf.Max(m_Changed.yMax, rect.yMax)) : rect;
            m_AnyChange = true;
        }'''),
    ('''                        Grime[i] = Mathf.Max(0f, Grime[i] - take * near * near);
                        Version++;''', '''                        Grime[i] = Mathf.Max(0f, Grime[i] - take * near * near);'''),
    ('''                Version++;
                Sound("SFX-174_stain_gleam", 0.6f);''', '''                Version++;
                m_AllChanged = true;
                Sound("SFX-174_stain_gleam", 0.6f);'''),
    ('''            Progress = m_Cleaned / (float)Patches;
            if (rubbing && m_NextRub <= 0f)''', '''            Progress = m_Cleaned / (float)Patches;
            if (rubbing)
            {
                Version++;
                Changed(pointer);
            }
            if (rubbing && m_NextRub <= 0f)'''),
])

patch('Ch7ChorePanel.cs', [
    ('''                    if (scrub.Version != m_GrimeVersion)
                    {
                        m_GrimeVersion = scrub.Version;
                        for (int y = 0; y < k_ArtH; y++)
                            for (int x = 0; x < k_ArtW; x++)
                            {''', '''                    // Only where the cloth has been since the last frame (the whole picture at first and when a patch goes at once).
                    if (scrub.TakeChanged(out var changed) || m_GrimeVersion < 0)
                    {
                        if (m_GrimeVersion < 0)
                            changed = new Rect(0f, 0f, 1f, 1f);
                        m_GrimeVersion = scrub.Version;
                        int x0 = Mathf.Max(0, Mathf.FloorToInt(changed.xMin * k_ArtW)), x1 = Mathf.Min(k_ArtW, Mathf.CeilToInt(changed.xMax * k_ArtW));
                        int y0 = Mathf.Max(0, Mathf.FloorToInt(changed.yMin * k_ArtH)), y1 = Mathf.Min(k_ArtH, Mathf.CeilToInt(changed.yMax * k_ArtH));
                        for (int y = y0; y < y1; y++)
                            for (int x = x0; x < x1; x++)
                            {'''),
])
print('ok')
