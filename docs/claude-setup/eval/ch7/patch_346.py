d = 'D:/GameDev/_wip/ch7/'


def patch(name, pairs):
    p = d + name
    s = open(p, encoding='utf8').read()
    for a, b in pairs:
        assert s.count(a) == 1, (name, a[:80])
        s = s.replace(a, b)
    open(p, 'w', encoding='utf8').write(s)


patch('Ch7Chores.cs', [
    ('''        Vector2 m_Last;
        bool m_Known;
        float m_NextRub;
        int m_Cleaned;''', '''        readonly Func<float, float, bool> m_Metal;
        Vector2 m_Last;
        bool m_Known, m_Touched;
        float m_NextRub;
        int m_Cleaned;

        /// <summary>Not rubbed yet: its patches can still be reshaped to the decals (<see cref="Reshape"/>).</summary>
        public bool Fresh => !m_Touched;'''),
    ('''        public Ch7Scrub(Func<float, float, bool> metal = null)
        {
            metal ??= (u, v) => true;''', '''        public Ch7Scrub(Func<float, float, bool> metal = null)
        {
            metal ??= (u, v) => true;
            m_Metal = metal;'''),
    ('''        public override void Tick(float dt, Vector2 pointer, bool held, bool pressed)
        {
            for (int p = 0; p < Patches; p++)
                if (Clean[p])''', '''        /// <summary>
        /// N-228 (ART-346): the patches as the stain decals are, so what is rubbed is what is seen: <paramref name="alpha"/> gives patch p's cover at (u, v), 0-1.
        /// Only before the first rub.
        /// </summary>
        public void Reshape(Func<int, float, float, float> alpha)
        {
            if (m_Touched)
                return;
            Array.Clear(m_Whole, 0, Patches);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = x + y * W;
                    m_Owner[i] = -1;
                    Grime[i] = 0f;
                    float u = (x + 0.5f) / W, v = (y + 0.5f) / H;
                    if (!m_Metal(u, v))
                        continue;
                    for (int p = 0; p < Patches; p++)
                    {
                        float g = alpha(p, u, v);
                        if (g > Grime[i])
                        {
                            Grime[i] = g;
                            m_Owner[i] = p;
                        }
                    }
                    if (m_Owner[i] >= 0)
                        m_Whole[m_Owner[i]] += Grime[i];
                }
        }

        public override void Tick(float dt, Vector2 pointer, bool held, bool pressed)
        {
            for (int p = 0; p < Patches; p++)
                if (Clean[p])'''),
    ('''                        Grime[i] = Mathf.Max(0f, Grime[i] - take * near * near);
                        rubbing = true;''', '''                        Grime[i] = Mathf.Max(0f, Grime[i] - take * near * near);
                        rubbing = true;
                        m_Touched = true;'''),
])

patch('Ch7DirectorChores.cs', [
    ('''                Ch7ChorePanel.Rubbish = a.Length > 11 ? a[11..] : null;''',
     '''                Ch7ChorePanel.Rubbish = a.Length >= 15 ? a[11..15] : null;
                Ch7ChorePanel.Stains = a.Length >= 21 ? a[15..21] : null;
                Ch7ChorePanel.DoneSeal = a.Length >= 22 ? a[21] : null;'''),
    ('''then the rubbish heaps.")]''', '''the four rubbish heaps, the six stains (ART-346), the done seal (ART-348).")]'''),
])

patch('Ch7BuilderNight.cs', [
    ('''"Rubbish1", "Rubbish2", "Rubbish3", "Rubbish4" };''', '''"Rubbish1", "Rubbish2", "Rubbish3", "Rubbish4",
                "Stain1", "Stain2", "Stain3", "Stain4", "Stain5", "Stain6", "Done" };'''),
    ('''                if (AssetImporter.GetAtPath(at) is TextureImporter part && (!part.alphaIsTransparency || !part.mipmapEnabled || part.wrapMode != TextureWrapMode.Clamp || part.npotScale != TextureImporterNPOTScale.None))
                {''', '''                // The stains are read pixel by pixel (the patches take their shape from them).
                bool readable = name.StartsWith("Stain");
                if (AssetImporter.GetAtPath(at) is TextureImporter part && (!part.alphaIsTransparency || !part.mipmapEnabled || part.wrapMode != TextureWrapMode.Clamp || part.npotScale != TextureImporterNPOTScale.None || part.isReadable != readable))
                {
                    part.isReadable = readable;'''),
    ('''                if (texture != null || task.Count < 11)
                    task.Add(texture);''', '''                task.Add(texture);       // a missing one stays as a gap, so every later part keeps its place'''),
])

patch('Ch7ChorePanel.cs', [
    ('''        public static Texture2D Hearth, BeadLit, BeadDark, Glint;
        public static Texture2D[] Fires, Logs, Rubbish;''', '''        public static Texture2D Hearth, BeadLit, BeadDark, Glint, DoneSeal;
        public static Texture2D[] Fires, Logs, Rubbish, Stains;
        static bool HaveStains => Stains != null && Stains.Length == Ch7Scrub.Patches && System.Array.TrueForAll(Stains, s => s != null && s.isReadable);'''),
    # The done seal over the word.
    ('''            m_DoneScrim = Part("DoneScrim", m_Page, Vector2.zero, new Vector2(820f, 320f), new Color(0.05f, 0.03f, 0.02f, 0f), SoftSprite).GetComponent<Image>();
            m_DoneWord = Words("Done", m_Page, new Vector2(0f, 0f), new Vector2(1200f, 120f), 84f);''',
     '''            m_DoneScrim = Part("DoneScrim", m_Page, Vector2.zero, new Vector2(820f, DoneSeal != null ? 620f : 320f), new Color(0.05f, 0.03f, 0.02f, 0f), SoftSprite).GetComponent<Image>();
            // ART-348's copper seal, the word under it (without the seal, the word alone in the middle).
            m_DoneSeal = DoneSeal != null ? Art("DoneSeal", DoneSeal, new Vector2(0f, 60f), 280f, new Vector2(0.5f, 0.5f)) : null;
            m_DoneSeal?.SetParent(m_Page, true);
            if (m_DoneSeal != null) m_DoneSeal.GetComponent<RawImage>().color = Color.clear;
            m_DoneWord = Words("Done", m_Page, new Vector2(0f, DoneSeal != null ? -150f : 0f), new Vector2(1200f, 120f), 84f);'''),
    ('''            m_DoneScrim.color = new Color(0.05f, 0.03f, 0.02f, 0.9f * pose.word);''', '''            m_DoneScrim.color = new Color(0.05f, 0.03f, 0.02f, 0.9f * pose.word);
            if (m_DoneSeal != null)
            {
                // Stamped on: in from a little small with an overshoot (ease-out back), as the word comes.
                float k = Mathf.Clamp01((t - 0.06f) / 0.3f) - 1f;
                float back = 1f + 2.70158f * k * k * k + 1.70158f * k * k;
                m_DoneSeal.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, back);
                m_DoneSeal.GetComponent<RawImage>().color = new Color(1f, 1f, 1f, pose.word);
            }'''),
    ('''        LocalizedTMP m_DoneWord;''', '''        LocalizedTMP m_DoneWord;
        RectTransform m_DoneSeal;
        float[] m_StainCover;'''),
    # The stains: drawn from the decals, their cover kept for the rubbing.
    ('''            Stretch("Clean", ScrubClean);
            m_DirtyPixels = new Color32[k_ArtW * k_ArtH];
            for (int y = 0; y < k_ArtH; y++)
                for (int x = 0; x < k_ArtW; x++)
                {''', '''            Stretch("Clean", ScrubClean);
            m_DirtyPixels = new Color32[k_ArtW * k_ArtH];
            m_StainCover = null;
            if (HaveStains)
            {
                // ART-346's six stains, one on each patch, its cover the patch's shape (a fresh job is reshaped to them, so what is rubbed is what shows).
                var scrub = (Ch7Scrub)m_Chore;
                if (scrub.Fresh)
                    scrub.Reshape((p, u, v) => StainAt(p, u, v).a);
                m_StainCover = new float[k_ArtW * k_ArtH];
                for (int y = 0; y < k_ArtH; y++)
                    for (int x = 0; x < k_ArtW; x++)
                    {
                        float u = (x + 0.5f) / k_ArtW, v = (y + 0.5f) / k_ArtH;
                        Color best = Color.clear;
                        for (int p = 0; p < Ch7Scrub.Patches; p++)
                        {
                            var c = StainAt(p, u, v);
                            if (c.a > best.a)
                                best = c;
                        }
                        best.a *= ScrubClean.GetPixelBilinear(u, v).a > 0.5f ? 1f : 0f;     // only on the metal
                        m_StainCover[x + y * k_ArtW] = best.a;
                        m_DirtyPixels[x + y * k_ArtW] = best;
                    }
            }
            else
            for (int y = 0; y < k_ArtH; y++)
                for (int x = 0; x < k_ArtW; x++)
                {'''),
    ('''                            var dirty = m_DirtyPixels[i];
                            dirty.a = (byte)(dirty.a * Mathf.SmoothStep(0f, 1f, scrub.GrimeAt((x + 0.5f) / k_ArtW, (y + 0.5f) / k_ArtH) * 1.15f) * 0.92f);     // a soft edge to each stroke, the copper faintly through''',
     '''                            var dirty = m_DirtyPixels[i];
                            float grime = scrub.GrimeAt((x + 0.5f) / k_ArtW, (y + 0.5f) / k_ArtH);
                            if (m_StainCover != null)
                                dirty.a = (byte)(dirty.a * Mathf.SmoothStep(0f, 1f, m_StainCover[i] > 0.01f ? grime / m_StainCover[i] * 1.25f : 0f));     // as much of the stain as is left
                            else
                                dirty.a = (byte)(dirty.a * Mathf.SmoothStep(0f, 1f, grime * 1.15f) * 0.92f);     // a soft edge to each stroke, the copper faintly through'''),
    ('''        void BuildScrub()''', '''        // Each stain over its patch: a little wider than the patch, its own shape kept (v squeezed as the picture is).
        const float k_StainWide = 2.7f;

        /// <summary>Stain p's colour and cover at (u, v) over the scrub picture; clear outside it.</summary>
        Color StainAt(int p, float u, float v)
        {
            var c = Ch7Scrub.PatchAt[p];
            var stain = Stains[p];
            float wide = c.z * k_StainWide, high = wide * stain.height / stain.width * m_PicW / m_PicH;
            float x = (u - c.x) / wide + 0.5f, y = (v - c.y) / high + 0.5f;
            return x <= 0f || x >= 1f || y <= 0f || y >= 1f ? Color.clear : stain.GetPixelBilinear(x, y);
        }

        void BuildScrub()'''),
])
print('ok')
