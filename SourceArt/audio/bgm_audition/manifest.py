"""The BGM candidates: where each comes from (all free to use; see SOURCES.md for licences).
chapter = where it is first suggested; the audition page lets the user move it anywhere.
kind 'inc' = incompetech (Kevin MacLeod, CC BY 4.0, filename in the catalog); 'oga' = OpenGameArt page slug.
"""
CHAPTERS = [
    ("menu", "主菜单", "Main Menu", "第一眼的声音：邀请、安静、有一点点期待。不要太满，要让人想点开始。"),
    ("ch0", "序章 · 堪萨斯", "Prologue · Kansas", "灰色的平原，风，孤单但有温度。稀疏的吉他或钢琴，不戏剧化；后面龙卷风来时再变紧。"),
    ("ch1", "第一章 · 芒奇金人", "Ch.1 · The Munchkins", "世界突然有了颜色。惊奇、明亮、像绘本翻开：竖琴、钟琴、长笛、八音盒。"),
    ("ch2", "第二章 · 稻草人与黄砖路", "Ch.2 · The Scarecrow", "田野里一路走一路聊的轻快感。民谣吉他、班卓、手风琴，温暖、有希望，不吵。"),
    ("ch3", "第三章 · 铁皮人（森林）", "Ch.3 · The Tin Woodman", "幽暗但温柔的森林；铁皮人讲自己的故事时伤感，结尾有希望。竖琴、大提琴、长笛。"),
    ("ch4", "第四章 · 胆小的狮子（深林）", "Ch.4 · The Cowardly Lion", "更深更暗，有一点紧张但不吓人（狮子其实是胆小鬼）。神秘、低沉、有点幽默的空间。"),
    ("ch5", "第五章 · 罂粟花田", "Ch.5 · The Poppy Field", "渡河和花田：越来越困、越来越飘。梦幻、缓慢、催眠，红色花海里的甜与危险。"),
    ("ch6", "第六章 · 翡翠城", "Ch.6 · The Emerald City", "宏大、闪亮、有点魔法的庄严；绿色的华丽。要让人觉得终于到了。"),
    ("ch7", "第七章 · 西方的坏女巫", "Ch.7 · The Wicked Witch", "荒凉的西边，狼和乌鸦。压迫、空旷、不安，但仍是童话的黑，不是恐怖片。"),
]

INC = "https://incompetech.com/music/royalty-free/mp3-royaltyfree/"


def inc(id, ch, title, filename, note):
    return dict(id=id, chapter=ch, title=title, author="Kevin MacLeod", license="CC BY 4.0",
                page="https://incompetech.com/music/royalty-free/music.html", kind="inc", url=INC + filename, note=note)


def oga(id, ch, slug, title, author, license, pick, note):
    return dict(id=id, chapter=ch, title=title, author=author, license=license,
                page="https://opengameart.org/content/" + slug, kind="oga", slug=slug, pick=pick, note=note)


TRACKS = [
    # --- Kansas
    inc("windswept", "ch0", "Windswept", "Windswept.mp3", "吉他和弦乐，空旷的风；最贴平原。"),
    inc("disquiet", "ch0", "Disquiet", "Disquiet.mp3", "单钢琴，不安但安静。"),
    inc("crossing_divide", "ch0", "Crossing the Divide", "Crossing the Divide.mp3", "美国西部味，约 1:14 才展开。"),
    inc("anguish", "ch0", "Anguish", "Anguish.mp3", "竖琴和吉他，偏伤感。"),
    oga("sunset_plains", "ch0", "sunset-plains", "Sunset Plains", "MrAmogus", "CC0", "sunset_plains.wav", "原声吉他氛围，平原日落。"),
    oga("lonelyhood", "ch0", "lonelyhood", "Lonelyhood", "Bingoman", "CC0", "Lonelyhood.ogg", "孤独循环。"),
    oga("snowfall", "ch0", "snowfall", "Snowfall", "Casimir", "CC0", "Snowfall_0.ogg", "安静的钢琴，很干净。"),
    # --- Munchkins
    inc("dreamy_flashback", "ch1", "Dreamy Flashback", "Dreamy Flashback.mp3", "竖琴、铃、拨弦；像梦里的颜色。"),
    inc("teddy_bear_waltz", "ch1", "Teddy Bear Waltz", "Teddy Bear Waltz.mp3", "长笛、钟琴、单簧管，圆舞曲。"),
    inc("enchanted_journey", "ch1", "Enchanted Journey", "Enchanted Journey.mp3", "全篇竖琴，明亮神秘；也适合主菜单。"),
    inc("melodie_victoria", "ch1", "Melodie Victoria", "Melodie Victoria.mp3", "八音盒。"),
    inc("sugar_plum", "ch1", "Dance of the Sugar Plum Fairies", "Dance Of The Sugar Plum Fairies.mp3", "柴可夫斯基（公版作品）的管弦乐版，钢片琴。"),
    oga("town_theme_rpg", "ch1", "town-theme-rpg", "Town Theme RPG", "Bonsaiheldin", "CC0", "TownTheme.mp3", "游戏里很常用的小镇曲，温暖。"),
    oga("magic_town", "ch1", "magic-town", "Magic Town", "53jxrl", "CC0", "Magic%20Town_0.mp3", "神秘、俏皮。"),
    oga("woodland_fantasy", "ch1", "woodland-fantasy", "Woodland Fantasy", "Scribe", "CC-BY 3.0", "Woodland%20Fantasy_0.mp3", "很多人推荐的森林童话曲。"),
    # --- Road / Scarecrow
    inc("carefree", "ch2", "Carefree", "Carefree.mp3", "尤克里里、马林巴、钟琴；无忧无虑。"),
    inc("fireflies", "ch2", "Fireflies and Stardust", "Fireflies and Stardust.mp3", "班卓、小提琴、曼陀林；乡村美式，温暖。"),
    inc("cattails", "ch2", "Cattails", "Cattails.mp3", "班卓和手风琴，慢悠悠。"),
    inc("almost_bliss", "ch2", "Almost Bliss", "Almost Bliss.mp3", "吉他，午后、苹果园。"),
    oga("path_to_lake_land", "ch2", "path-to-lake-land", "Path to Lake Land", "yd", "CC-BY 3.0", "Path%20to%20Lake%20Land.ogg", "民谣吉他，旅途。"),
    oga("field_of_dreams", "ch2", "the-field-of-dreams", "The Field of Dreams", "Anonymous", "CC0", "the_field_of_dreams.mp3", "田野的梦。"),
    # --- Tin Woodman forest
    inc("willow_light", "ch3", "Willow and the Light", "Willow and the Light.mp3", "打击乐、竖琴、长笛、人声；林中光线。"),
    inc("night_vigil", "ch3", "Night Vigil", "Night Vigil.mp3", "合唱、长笛、大提琴；肃穆。"),
    inc("decline", "ch3", "Decline", "Decline.mp3", "竖琴、哨笛、大提琴；铁皮人的伤感。"),
    inc("lamentation", "ch3", "Lamentation", "Lamentation.mp3", "只有竖琴，哀歌。"),
    inc("shores_avalon", "ch3", "Shores of Avalon", "Shores of Avalon.mp3", "钢琴和人声，神秘怀旧。"),
    oga("soft_harp", "ch3", "soft-mysterious-harp-loop", "Soft Mysterious Harp Loop", "InanZen", "CC-BY 3.0", "Harp.ogg", "柔和的竖琴循环。"),
    oga("dark_forest_theme", "ch3", "dark-forest-theme", "Dark Forest Theme", "josepharaoh99", "CC0", "GameMusic_ForestTheme_24_0.mp3", "森林主题。"),
    # --- Lion / deep forest
    inc("lord_of_land", "ch4", "Lord of the Land", "Lord of the Land.mp3", "鲁特琴和长笛，神秘悬疑。"),
    inc("angevin", "ch4", "Angevin", "Angevin.mp3", "长笛、鲁特琴、合唱；中世纪暗色。"),
    inc("myst", "ch4", "Myst", "Myst.mp3", "双簧管和长号，暗色神秘。"),
    inc("temple_manes", "ch4", "Temple of the Manes", "Temple of the Manes.mp3", "竖琴、长笛、双簧管，幽暗。"),
    inc("goblin_king", "ch4", "The Path of the Goblin King", "The Path of the Goblin King.mp3", "暗而俏皮，童话味：最像“吓人但其实不吓人”。"),
    oga("creepy_forest", "ch4", "creepy-forest-f", "Creepy Forest (F)", "Brandon Morris", "CC0", "", "幽暗森林氛围。"),
    # --- Poppy
    inc("opium", "ch5", "Opium", "Opium.mp3", "弦乐、桑图尔、人声；催眠，约 6 分钟。"),
    inc("frozen_star", "ch5", "Frozen Star", "Frozen Star.mp3", "竖琴、合唱、长笛；漂浮。"),
    inc("ghost_story", "ch5", "Ghost Story", "Ghost Story.mp3", "颤音琴和钢琴，迷离。"),
    inc("moonstone", "ch5", "Moonstone", "Moonstone.mp3", "钢琴，安静。"),
    inc("immersed", "ch5", "Immersed", "Immersed.mp3", "钢琴和弦乐，沉浸。"),
    oga("dream2", "ch5", "dream-2-ambience", "Dream 2 (Ambience)", "fluffrabbit", "CC0", "Dream%202%20%28Ambience%29.ogg", "梦境氛围。"),
    oga("ancient_fairytale", "ch5", "ancient-fairytale", "Ancient Fairytale", "looneybits", "CC0", "abf.mp3", "古老的童话。"),
    oga("moonlit_lullaby", "ch5", "moonlit-lullaby-for-the-lost", "Moonlit Lullaby for the Lost", "(unknown)", "CC0", "moonlit_lullaby_for_the_lost.flac", "摇篮曲。"),
    # --- Emerald City
    inc("court_queen", "ch6", "Court of the Queen", "Court of the Queen.mp3", "弦乐、铜管、钢片琴；宫廷。"),
    inc("skye_cuillin", "ch6", "Skye Cuillin", "Skye Cuillin.mp3", "竖琴、哨笛、小提琴；壮阔神秘。"),
    inc("reign", "ch6", "Reign", "Reign.mp3", "钢琴、法国号；庄严向上。"),
    inc("eternal_hope", "ch6", "Eternal Hope", "Eternal Hope.mp3", "钢琴、弦乐、法国号；终于到了的感觉。"),
    inc("royal_coupling", "ch6", "Royal Coupling", "Royal Coupling.mp3", "长笛、单簧管、圆号，华丽。"),
    oga("bffs_castle", "ch6", "bffs-castle", "BFFs Castle", "Centurion_of_war", "CC0", "area_-_crystal_kingdom_-_bffs_kingdom_bobjt.mp3", "水晶王国。"),
    oga("kings_feast", "ch6", "medieval-kings-feast", "Medieval: King's Feast", "Snabisch", "CC0", "Kings_Feast_0.mp3", "宴会，热闹。"),
    # --- Witch
    inc("majestic_hills", "ch7", "Majestic Hills", "Majestic Hills.mp3", "铜管弦乐，暗色史诗。"),
    inc("dark_times", "ch7", "Dark Times", "Dark Times.mp3", "纯弦乐，压抑。"),
    inc("tempting_secrets", "ch7", "Tempting Secrets", "Tempting Secrets.mp3", "弦乐、长笛、合唱。"),
    inc("long_road", "ch7", "Long Road Ahead", "Long Road Ahead.mp3", "合唱、弦乐，漫长的路。"),
    oga("bleeding_out", "ch7", "bleeding-out", "Bleeding Out", "Brandon Morris", "CC0", "bleeding_out2_2.ogg", "沉重。"),
    oga("desert_plains", "ch7", "caught-in-the-desert-plains", "Caught in the Desert Plains", "Snabisch", "CC0", "telosdesert_0.ogg", "荒漠平原。"),
    # --- Menu
    oga("menu_music", "menu", "menu-music", "Menu Music", "Tempel", "CC0", "awesomeness.wav", "常见的主菜单曲。"),
    oga("soliloquy", "menu", "soliloquy", "Soliloquy", "Bertram", "CC-BY 3.0", "Soliloquy_1.mp3", "钢琴弦乐。"),
]
