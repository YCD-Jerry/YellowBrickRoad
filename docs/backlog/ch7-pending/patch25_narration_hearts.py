W = 'D:/GameDev/_wip/ch7/'

def patch(name, pairs):
    p = W + name
    s = open(p, encoding='utf8', newline='').read()
    nl = '\r\n' if '\r\n' in s else '\n'
    for a, b in pairs:
        a = a.replace('\n', nl); b = b.replace('\n', nl)
        assert a in s, (name, a[:90])
        s = s.replace(a, b, 1)
    open(p, 'w', encoding='utf8', newline='').write(s)

patch('Ch7Director.cs', [
('''        [SerializeField] Transform m_TinMan;
''', '''        [SerializeField] Transform m_TinMan;
        [Header("Narration pages (GPT, Art/Narration/N7_*)")]
        [SerializeField] Texture m_SoldierArt, m_WalkedArt, m_SmithArt, m_LostArt;
        [Tooltip("The King's story: free in the forest, Gayelette and Quelala, the river, the Cap.")]
        [SerializeField] Texture[] m_KingArt;
'''),
('''yield return m_Hud.ShowNarration(null, L("ch7_page_soldier"), L("ch7_page_walked"), L("ch7_page_eye"));''',
 '''yield return m_Hud.ShowNarration(null, new[] { L("ch7_page_soldier"), L("ch7_page_walked"), L("ch7_page_eye") }, new[] { m_SoldierArt, m_WalkedArt, null });'''),
])
patch('Ch7DirectorCastle.cs', [
('''yield return m_Hud.ShowNarration(null, L("ch7_page_smith"));''',
 '''yield return m_Hud.ShowNarration(null, new[] { L("ch7_page_smith") }, new[] { m_SmithArt });'''),
('''yield return m_Hud.ShowNarration(null, L("ch7_page_lost"), L("ch7_page_lining"));''',
 '''yield return m_Hud.ShowNarration(null, new[] { L("ch7_page_lost"), L("ch7_page_lining") }, new[] { m_LostArt, null });'''),
('''yield return m_Hud.ShowNarration(null, L("ch7_page_king_1"), L("ch7_page_king_2"), L("ch7_page_king_3"), L("ch7_page_fly"));''',
 '''yield return m_Hud.ShowNarration(null, new[] { L("ch7_page_king_1"), L("ch7_page_king_princess"), L("ch7_page_king_2"), L("ch7_page_king_3"), L("ch7_page_fly") },
                new[] { m_KingArt[0], m_KingArt[1], m_KingArt[2], m_KingArt[3], null });'''),
])
patch('Ch7Builder3.cs', [
('''            Set(director, "m_Hearts", castle.gameObject.AddComponent<BattleHearts>());''',
 '''            // The GPT hearts (ART-285), full and empty, as sprites.
            Sprite HeartArt(string which)
            {
                string at = $"Assets/_Project/Art/UI/UI_Heart_{which}.png";
                if (AssetImporter.GetAtPath(at) is TextureImporter importer && importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Sprite>(at) ?? throw new System.Exception($"Chapter 7: no heart {which}");
            }
            var hearts = castle.gameObject.AddComponent<BattleHearts>();
            hearts.Configure(HeartArt("Full"), HeartArt("Empty"));
            Set(director, "m_Hearts", hearts);
            Texture2D Page(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Narration/{name}.png") ?? throw new System.Exception($"Chapter 7: no page {name}");
            Set(director, "m_SoldierArt", Page("N7_Soldier"));
            Set(director, "m_WalkedArt", Page("N7_Walked"));
            Set(director, "m_SmithArt", Page("N7_Smith"));
            Set(director, "m_LostArt", Page("N7_Lost"));
            SetArray(director, "m_KingArt", Enumerable.Range(1, 4).Select(i => (Object)Page($"N7_Monkey_{i}")).ToArray());'''),
])
patch('BattleHearts.cs', [
('''    /// The little hearts in the corner of the page (docs/chapters/ch7_plan.md: no health bar). Five, a moment's grace after each loss. Its own small canvas, so the shared Hud is untouched; the heart is drawn here until the
    /// GPT icon comes (docs/chapters/ch7_assets.md), and goes in at <see cref="HeartSprite"/>. Works without its canvas, so a script can step a fight in edit mode.''',
 '''    /// The little hearts in the corner of the page (docs/chapters/ch7_plan.md: no health bar). Five, a moment's grace after each loss. Its own small canvas, so the shared Hud is untouched; GPT's full and empty
    /// heart (ART-285), or one drawn here if it has none. Works without its canvas, so a script can step a fight in edit mode.'''),
('''        Image[] m_Images;
''', '''        [SerializeField] Sprite m_Full, m_Empty;

        Image[] m_Images;
'''),
('''        public void Fill()
''', '''        public void Configure(Sprite full, Sprite empty)
        {
            m_Full = full;
            m_Empty = empty;
        }

        public void Fill()
'''),
('''                m_Images[i].color = i < Hearts ? new Color(0.86f, 0.17f, 0.2f, 1f) : new Color(0.15f, 0.12f, 0.12f, 0.55f);''',
 '''            {
                if (m_Full != null && m_Empty != null)
                {
                    m_Images[i].sprite = i < Hearts ? m_Full : m_Empty;
                    m_Images[i].color = Color.white;
                }
                else
                    m_Images[i].color = i < Hearts ? new Color(0.86f, 0.17f, 0.2f, 1f) : new Color(0.15f, 0.12f, 0.12f, 0.55f);
            }'''),
])

p = 'D:/GameDev/YellowBrickRoad/Assets/_Project/Localization/Source/Ch7.tsv'
s = open(p, encoding='utf8', newline='').read()
assert 'ch7_page_king_princess' not in s
s += 'ch7_page_king_princess\t北方住着美丽的公主盖耶蕾特，她也是一位女巫。她爱上了英俊又聪明的少年奎拉拉，要嫁给他。\tIn the North lived Gayelette, a beautiful princess who was also a sorceress. She loved Quelala, a handsome and wise young man, and was to marry him.\n'
open(p, 'w', encoding='utf8', newline='').write(s)
print('ok')

# N7_Eye (2026-11-06, commander): Ch7Director m_EyeArt for ch7_page_eye; builder Set(director, "m_EyeArt", Page("N7_Eye")). Applied in _wip.
