"""Over the Rainbow, instrumental versions to audition (the user, 2026-11-05: 「找找有没有 Somewhere Over the Rainbow 的纯音乐，
而且要不同版本的，可以放到不同的地方」).

These are commercial recordings. Nothing is downloaded or kept: the page plays Apple's official 30-second previews
(from the iTunes Search API, meant for listening before buying) and Bandcamp's / YouTube's own embedded players. They
are for judging the arrangement and mood only. Using any of them in the game needs that recording's master licence
(the user's licence covers the composition, not recordings), or our own recording of the chosen arrangement.

    python SourceArt/audio/bgm_audition/gen_otr.py      # writes otr.json
"""
import json
import os
import subprocess
import time
import urllib.parse

HERE = os.path.dirname(os.path.abspath(__file__))

# (artist contains, track contains, album contains or "", style, note)
PICKS = [
    ("Jim Brickman", "Solo Piano", "", "钢琴独奏", "最经典的钢琴独奏处理，温柔、旋律完整。"),
    ("Rosey Chan", "Solo Piano", "", "钢琴独奏", "单曲发行的钢琴独奏。"),
    ("Arelius", "Piano Solo", "", "钢琴独奏", "偏梦境、留白多的钢琴。"),
    ("James Michael Stevens", "Piano Solo", "", "钢琴独奏", "完整 3:47，抒情。"),
    ("Yo-Yo Ma", "Over the Rainbow", "", "钢琴 + 大提琴", "马友友和 Kathryn Stott，质感最高的一版，暖。"),
    ("The Wong Janice", "Piano & Cello", "", "钢琴 + 大提琴", "同样是钢琴加大提琴，更小、更私密。"),
    ("Carmen Dragon", "Over the Rainbow", "Romantic Harp", "竖琴", "老录音，竖琴，复古的暖。"),
    ("Verlye Mills", "Over the Rainbow", "", "竖琴", "竖琴，明亮、像童话。"),
    ("Lisa Lynne", "Over the Rainbow", "", "竖琴", "竖琴摇篮曲风格。"),
    ("Miró Quartet", "Over the Rainbow", "", "弦乐四重奏", "弦乐四重奏编曲，庄重、感人。"),
    ("Milos Karadaglic", "Over the Rainbow", "", "古典吉他", "武满彻编曲的古典吉他，很细腻。"),
    ("Los Indios Tabajaras", "Over the Rainbow", "", "吉他", "老式双吉他，怀旧。"),
    ("The Music Box Corner", "Music Box", "", "八音盒", "八音盒，适合主菜单或结尾。"),
    ("Instrumental City", "Music Box", "", "八音盒", "另一版八音盒。"),
    ("The Eden Symphony Orchestra", "Over the Rainbow", "", "管弦乐", "管弦乐，宏大，适合翡翠城。"),
    ("André Rieu", "Over the Rainbow", "", "管弦乐", "施特劳斯乐团的圆舞曲式处理。"),
    ("Andrew Lane", "Over the Rainbow", "", "管弦乐", "好莱坞配乐风格。"),
    ("Chad Lawson Trio", "Over the Rainbow", "Oz Sessions", "爵士钢琴三重奏", "整张专辑就是 Oz 主题（Arlen/Harburg），约 5:47。"),
    ("Relaxation Ukulele Maestro", "Over the Rainbow", "", "尤克里里", "夏威夷尤克里里，轻松。"),
    ("Brickman Lullabies", "Over the Rainbow", "", "摇篮曲", "摇篮曲风格的钢琴，很轻。"),
]


def search(term):
    url = "https://itunes.apple.com/search?term=%s&media=music&entity=song&limit=50&country=us" % urllib.parse.quote(term)
    for wait in (3, 10, 25, 45):      # the API throttles bursts; wait and try again
        time.sleep(wait)
        out = subprocess.run(["curl", "-s", "-m", "30", url], capture_output=True).stdout
        try:
            return json.loads(out.decode("utf-8", "ignore")).get("results", [])
        except ValueError:
            continue
    return []


def main():
    tracks = []
    for artist, name, album, style, note in PICKS:
        hit = None
        for r in search(f"{artist} over the rainbow"):
            if artist.lower() in r.get("artistName", "").lower() and name.lower() in (r.get("trackName", "") + " " + r.get("collectionName", "")).lower() \
                    and album.lower() in r.get("collectionName", "").lower() and r.get("previewUrl") and "rainbow" in r["trackName"].lower():
                hit = r
                break
        if not hit:
            print("  not found:", artist, name)
            continue
        tracks.append(dict(
            id="otr_" + str(hit["trackId"]), chapter="otr", otr=True, style=style,
            title=hit["trackName"], author=hit["artistName"] + " · " + hit.get("collectionName", ""),
            license="试听片段（商业录音，只用来比较听感）", file=hit["previewUrl"], seconds=30,
            page=hit["trackViewUrl"], note=f"【{style}】{note}完整曲长约 {round(hit['trackTimeMillis'] / 1000 / 60, 1)} 分钟，这里只有 30 秒试听。"))
        print("  ok:", hit["artistName"], "-", hit["trackName"])
    # Full-length listening through the artists' own embedded players (no file is kept).
    embeds = [
        dict(id="otr_felix_biller", chapter="otr", otr=True, style="钢琴独奏（即兴）", title="Over the Rainbow", author="Felix Biller · Themes Of Art",
             license="Bandcamp 官方播放器（官方标注 Free Download，用在游戏里需先问作者）",
             embed="https://bandcamp.com/EmbeddedPlayer/track=740613506/size=large/bgcol=15211c/linkcol=e8c15a/tracklist=false/artwork=none/transparent=true/",
             page="https://felixbiller.bandcamp.com/track/over-the-rainbow", seconds=228,
             note="【钢琴独奏】3:48 全曲，可以完整听。围绕原旋律即兴，和声丰富；官方免费下载，是最有可能谈到授权的一版。"),
        dict(id="otr_chad_lawson_live", chapter="otr", otr=True, style="钢琴独奏（现场）", title="Goodnight, Daniel / Over the Rainbow", author="Chad Lawson · YouTube",
             license="YouTube 官方嵌入（只用来比较听感）",
             embed="https://www.youtube.com/embed/SndV-ZhjZkA", page="https://www.youtube.com/watch?v=SndV-ZhjZkA", seconds=0,
             note="【钢琴独奏】现场串曲，用来比较风格；要用需联系作者。"),
    ]
    with open(os.path.join(HERE, "otr.json"), "w", encoding="utf-8") as f:
        json.dump({"tracks": embeds + tracks}, f, ensure_ascii=False, indent=1)
    print(len(embeds) + len(tracks), "versions in otr.json")


if __name__ == "__main__":
    main()
