d = 'D:/GameDev/_wip/ch7/'


def patch(name, pairs):
    p = d + name
    s = open(p, encoding='utf8').read()
    for a, b in pairs:
        assert s.count(a) == 1, (name, a[:80])
        s = s.replace(a, b)
    open(p, 'w', encoding='utf8').write(s)


patch('Ch7Chores.cs', [
    ('''        public float GrimeAt(float u, float v)
        {
            float fx = Mathf.Clamp(u * W - 0.5f, 0f, W - 1.001f), fy = Mathf.Clamp(v * H - 0.5f, 0f, H - 1.001f);
            int x = (int)fx, y = (int)fy;
            float tx = fx - x, ty = fy - y;
            float a = Mathf.Lerp(Grime[x + y * W], Grime[x + 1 + y * W], tx);
            float b = Mathf.Lerp(Grime[x + (y + 1) * W], Grime[x + 1 + (y + 1) * W], tx);
            return Mathf.Lerp(a, b, ty);
        }''', '''        public float GrimeAt(float u, float v) => GrimeAt(u, v, Grime);

        /// <summary>The same, read from another field of the same size (a copy of the grime as it was, say).</summary>
        public static float GrimeAt(float u, float v, float[] field)
        {
            float fx = Mathf.Clamp(u * W - 0.5f, 0f, W - 1.001f), fy = Mathf.Clamp(v * H - 0.5f, 0f, H - 1.001f);
            int x = (int)fx, y = (int)fy;
            float tx = fx - x, ty = fy - y;
            float a = Mathf.Lerp(field[x + y * W], field[x + 1 + y * W], tx);
            float b = Mathf.Lerp(field[x + (y + 1) * W], field[x + 1 + (y + 1) * W], tx);
            return Mathf.Lerp(a, b, ty);
        }

        /// <summary>Goes up whenever the grime changes, so a drawing of it is redone only then.</summary>
        public int Version { get; private set; }'''),
    ('''                        Grime[i] = Mathf.Max(0f, Grime[i] - take * near * near);''', '''                        Grime[i] = Mathf.Max(0f, Grime[i] - take * near * near);
                        Version++;'''),
    # Out of the rim, onto the belly (commander: no stain over the rim).
    ('''            new(0.34f, 0.44f, 0.075f), new(0.5f, 0.52f, 0.06f), new(0.66f, 0.42f, 0.07f),
            new(0.42f, 0.28f, 0.065f), new(0.6f, 0.25f, 0.06f), new(0.27f, 0.26f, 0.05f),''',
     '''            new(0.36f, 0.45f, 0.07f), new(0.53f, 0.46f, 0.058f), new(0.66f, 0.4f, 0.062f),
            new(0.44f, 0.3f, 0.062f), new(0.6f, 0.25f, 0.058f), new(0.31f, 0.28f, 0.048f),'''),
])

patch('Ch7ChorePanel.cs', [
    ('''        const int k_ArtW = 480, k_ArtH = 300;''', '''        // The burnt layer's resolution over the picture (1296x810): fine enough that the stains' soft edges stay soft.
        const int k_ArtW = 768, k_ArtH = 480;'''),
    ('''        float[] m_StainCover;''', '''        float[] m_StainCover, m_GrimeAtStart;
        int m_GrimeVersion = -1;'''),
    # Curved onto the belly: the stain laid on the pot's round, squeezed and darker towards its sides.
    ('''        Color StainAt(int p, float u, float v)
        {
            var c = Ch7Scrub.PatchAt[p];
            var stain = Stains[p];
            float wide = c.z * k_StainWide, high = wide * stain.height / stain.width * m_PicW / m_PicH;
            float x = (u - c.x) / wide + 0.5f, y = (v - c.y) / high + 0.5f;
            return x <= 0f || x >= 1f || y <= 0f || y >= 1f ? Color.clear : stain.GetPixelBilinear(x, y);
        }''', '''        Color StainAt(int p, float u, float v)
        {
            var c = Ch7Scrub.PatchAt[p];
            var stain = Stains[p];
            float wide = c.z * k_StainWide, high = wide * stain.height / stain.width * m_PicW / m_PicH;
            // Laid on the pot's round, not flat: measured round the belly (arc length), so a stain squeezes towards the sides, and darkens there.
            float side = Mathf.Clamp((u - k_PotMiddle) / k_PotHalf, -0.999f, 0.999f);
            float round = k_PotHalf * Mathf.Asin(side), middle = k_PotHalf * Mathf.Asin(Mathf.Clamp((c.x - k_PotMiddle) / k_PotHalf, -0.999f, 0.999f));
            float x = (round - middle) / wide + 0.5f, y = (v - c.y) / high + 0.5f;
            if (x <= 0f || x >= 1f || y <= 0f || y >= 1f)
                return Color.clear;
            var colour = stain.GetPixelBilinear(x, y);
            float shade = Mathf.Lerp(1f, 0.68f, side * side);
            return new Color(colour.r * shade, colour.g * shade, colour.b * shade, colour.a);
        }

        // The pot's belly across the scrub picture: its middle and half its width (u), as ART-321 is fitted.
        const float k_PotMiddle = 0.5f, k_PotHalf = 0.235f;'''),
    ('''                        best.a *= ScrubClean.GetPixelBilinear(u, v).a > 0.5f ? 1f : 0f;     // only on the metal''',
     '''                        best.a *= ScrubClean.GetPixelBilinear(u, v).a;     // only on the metal, its edge as soft as the pot's'''),
    ('''                m_StainCover = new float[k_ArtW * k_ArtH];''', '''                m_StainCover = new float[k_ArtW * k_ArtH];
                // The grime as it stands now (the whole stain, or what a half-done job left): what shows is the stain times the part of it still there.
                m_GrimeAtStart = (float[])scrub.Grime.Clone();
                m_GrimeVersion = -1;'''),
    ('''                case Ch7Scrub scrub when m_DirtyPixels != null:
                    // The burnt patches, as much of them as is left; a glint where one has just come clean.
                    for (int y = 0; y < k_ArtH; y++)''', '''                case Ch7Scrub scrub when m_DirtyPixels != null:
                    // The burnt patches, as much of them as is left (redrawn only when the grime has changed); a glint where one has just come clean.
                    if (scrub.Version != m_GrimeVersion)
                    {
                    m_GrimeVersion = scrub.Version;
                    for (int y = 0; y < k_ArtH; y++)'''),
    ('''                            if (m_StainCover != null)
                                dirty.a = (byte)(dirty.a * Mathf.SmoothStep(0f, 1f, m_StainCover[i] > 0.01f ? grime / m_StainCover[i] * 1.25f : 0f));     // as much of the stain as is left''',
     '''                            if (m_StainCover != null)
                            {
                                // The part of the stain still there: the grime now over the grime it started with, both read the same way, so untouched is exactly whole.
                                float start = Ch7Scrub.GrimeAt((x + 0.5f) / k_ArtW, (y + 0.5f) / k_ArtH, m_GrimeAtStart);
                                dirty.a = (byte)(dirty.a * (start > 0.001f ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(grime / start * 1.15f)) : 0f));
                            }'''),
    ('''                    m_Grime.SetPixels32(m_GrimePixels);
                    m_Grime.Apply();''', '''                    m_Grime.SetPixels32(m_GrimePixels);
                    m_Grime.Apply();
                    }'''),
])
print('ok')
