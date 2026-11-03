# -*- coding: utf-8 -*-
"""剧情编辑器的全部推断规则都在这一个文件里：类别、说话人、来源标记、剧情顺序。

只读 docs/chapters/*.md、Scripts/**/*.cs 和 tsv 的内容，从不写文件。
想改分类就改这里；推不出的进“其他”，来源推不出的进“未标注”，不去猜。
"""
import re
from pathlib import Path

# 章节：tsv 文件名 -> 界面名字。顺序就是左栏顺序。
CHAPTERS = [
    ("Ch0", "序章"), ("Ch1", "第一章"), ("Ch2", "第二章"), ("Ch3", "第三章"),
    ("Ch4", "第四章"), ("Ch5", "第五章"), ("Ch6", "第六章"), ("UI", "界面"),
]

# 章文档（含台词标注的那些）。序章没有审阅表，见 MANUAL_SOURCES。
CHAPTER_DOCS = {
    "Ch1": ["ch1_first_day_in_oz.md"],
    "Ch2": ["ch2_scarecrow.md"],
    "Ch3": ["ch3_tin_woodman.md", "ch3_shadow_play_brief.md"],
    "Ch4": ["ch4_cowardly_lion.md"],
    "Ch5": ["ch5_poppy_field.md"],
    "Ch6": ["ch6_emerald_city.md"],
}

# 类别顺序（左栏显示顺序）
CATEGORY_ORDER = [
    "旁白页", "对白", "旁白字幕", "目标提示", "互动提示",
    "成就", "卡片标题", "人名", "菜单与界面", "其他",
]

# 来源标记。“原创”只认章文档明确说了（空白 / 我们加的）；文档里根本没提到的是“未标注”。
SOURCES = ["原创", "未标注", "改写", "原著节选", "原著"]

# key 中段 -> 说话人（Director 代码里读不到说话人时的后备）
SPEAKER_BY_PREFIX = {
    "dor": "多萝西", "witch": "北方女巫", "mk1": "芒奇金人", "mk2": "芒奇金人",
    "mk3": "芒奇金人", "vil": "芒奇金人", "far": "芒奇金人", "sc": "稻草人",
    "tin": "铁皮人", "lion": "狮子", "queen": "田鼠女王", "stork": "鹳",
    "guard": "守门人", "oz": "奥兹", "soldier": "士兵", "maid": "女仆",
    "child": "孩子", "seller": "卖柠檬水的", "henry": "亨利叔叔", "em": "艾姆婶婶",
    "groan": "呻吟声", "roar": "吼声", "growl": "低吼",
}

# 文档里没写、但 tsv 注释里写了的来源（Ch0.tsv 第 2 行：
# "intro_1-3, henry_001, em_001 and flight_1 quote or closely follow L. Frank Baum"）。
MANUAL_SOURCES = {
    "ch0_intro_1": ("原著", "Ch0.tsv 注释：引用或贴近原著"),
    "ch0_intro_2": ("原著", "Ch0.tsv 注释：引用或贴近原著"),
    "ch0_intro_3": ("原著", "Ch0.tsv 注释：引用或贴近原著"),
    "ch0_henry_001": ("原著", "Ch0.tsv 注释：引用或贴近原著"),
    "ch0_em_001": ("原著", "Ch0.tsv 注释：引用或贴近原著"),
    "ch0_flight_1": ("原著", "Ch0.tsv 注释：引用或贴近原著"),
    # ch3_tin_woodman.md 第 3-4 节是一段散文：“字幕 ch3_story_1..6，全部 原著（V）（删节）”，列表解析读不到
    "ch3_story_1": ("原著节选", "原著（V）（删节），ch3_tin_woodman.md 第 3-4 节"),
    "ch3_story_2": ("原著节选", "原著（V）（删节），ch3_tin_woodman.md 第 3-4 节"),
    "ch3_story_3": ("原著节选", "原著（V）（删节），ch3_tin_woodman.md 第 3-4 节"),
    "ch3_story_4": ("原著节选", "原著（V）（删节），ch3_tin_woodman.md 第 3-4 节"),
    "ch3_story_5": ("原著节选", "原著（V）（删节），ch3_tin_woodman.md 第 3-4 节"),
    "ch3_story_6": ("原著节选", "原著（V）（删节），ch3_tin_woodman.md 第 3-4 节"),
}

KEY_RE = r"(?:ch\d_[a-z0-9_]+)"
_RANGE_SEP = re.compile(r"^\s*(?:…|\.\.\.|\.\.)\s*$")
_GROUP_SEP = re.compile(r"^\s*(?:[、,，/]|…|\.\.\.|\.\.)?\s*$")


def _category_from_key(key):
    """只看 key 就能定的类别。定不了返回 None，交给 Director 用法和说话人前缀。"""
    if key.startswith("ach_"):
        return "成就"
    if re.search(r"(^|_)spk_", key):
        return "人名"
    if re.match(r"ch\d_(title|card_blurb|end_card)$", key) or key.startswith("ui_card_") \
            or re.match(r"ch_(number|name|line)_\d", key):
        return "卡片标题"
    if re.search(r"_obj_", key):
        return "目标提示"
    if re.search(r"_(prompt|hint)_", key) or key.startswith("ui_tut_"):
        return "互动提示"
    if re.match(r"(menu|set|pause|bag|hud|ui|seam)_", key):
        return "菜单与界面"
    if re.match(r"ch\d_(intro|end|story)_\d", key):
        return "旁白页"
    return None


def classify(key, usage):
    """返回 (类别, 说话人)。usage 来自 scan_director。"""
    category = _category_from_key(key)
    use = usage.get(key) or next((u for rx, u in usage.get("__patterns__", []) if rx.fullmatch(key)), None)
    middle = key.split("_")[1] if key.count("_") else ""
    speaker = ""
    if use and use.get("speaker"):
        speaker = use["speaker"]
    elif middle in SPEAKER_BY_PREFIX and re.match(r"ch\d_", key):
        speaker = SPEAKER_BY_PREFIX[middle]
    if category:
        return category, ("旁白" if category == "旁白页" else "")
    if use and use.get("page"):
        return "旁白页", "旁白"
    if use and use.get("narration"):
        return "旁白字幕", "旁白"
    if speaker:
        return "对白", speaker
    if middle == "narr":
        return "旁白字幕", "旁白"
    return "其他", ""


# ---------- Director 代码 ----------

_CONTROL = {"if", "for", "foreach", "while", "switch", "using", "return", "new", "else",
            "yield", "catch", "lock", "L", "UI", "nameof", "typeof"}
_METHOD_RE = re.compile(
    r"^(?![ \t]*(?:yield|return|new|await|var|throw|else)\b)[ \t]*"
    r"(?:\[[^\]]*\]\s*)?(?:(?:protected|private|public|internal|static|override|virtual|sealed|async)\s+)*"
    r"[\w<>\[\],.()\s]*?[\w>\]]\s+(\w+)\s*\([^;{}]*\)\s*(\{|=>)",
    re.M,
)
_LOC_CALL = r"(?:L|UI)\(\s*\$?\"([^\"]+)\"(?:\s*\+[^)]*\))?"


def _strip_comments(code):
    out = []
    for line in code.split("\n"):
        i, in_str = 0, False
        while i < len(line) - 1:
            c = line[i]
            if c == "\\" and in_str:
                i += 1
            elif c == '"':
                in_str = not in_str
            elif not in_str and line[i:i + 2] == "//":
                line = line[:i]
                break
            i += 1
        out.append(line)
    return re.sub(r"/\*.*?\*/", "", "\n".join(out), flags=re.S)


def _methods(code):
    """{方法名: 方法体文本}，按文件顺序；同名重载合并。"""
    found = {}
    for m in _METHOD_RE.finditer(code):
        name = m.group(1)
        if name in _CONTROL:
            continue
        start = m.end()
        if m.group(2) == "=>":
            end = code.find(";", start)
            body = code[start:end if end >= 0 else len(code)]
        else:
            depth, i, in_str = 1, start, False
            while i < len(code) and depth:
                c = code[i]
                if in_str:
                    if c == "\\":
                        i += 1
                    elif c == '"':
                        in_str = False
                elif c == '"':
                    in_str = True
                elif c == "{":
                    depth += 1
                elif c == "}":
                    depth -= 1
                i += 1
            body = code[start:i]
        found[name] = found.get(name, "") + "\n" + body
    return found


def _interpolated(key):
    """"ch1_vil_{index + 1}_{n + 1}" 或 "ch3_story_"（后面拼数字）-> 正则；普通 key 返回 None。"""
    if "{" in key:
        return re.compile(re.sub(r"\\\{[^}]*\\\}", r"\\d+", re.escape(key)))
    if key.endswith("_"):
        return re.compile(re.escape(key) + r"\d+")
    return None


def scan_director(code, names):
    """读一个 Director：key 的用法（说话人、旁白页、旁白字幕）和按调用展开的剧情顺序。

    names: {key: 中文}，把 TinMan => L("ch3_spk_tinman") 解成“铁皮人”。
    """
    code = _strip_comments(code)
    speakers = {}
    for m in re.finditer(r"LocalizedString\s+(\w+)\s*=>\s*" + _LOC_CALL, code):
        speakers[m.group(1)] = m.group(2)

    def speaker_name(token):
        token = token.strip()
        direct = re.fullmatch(_LOC_CALL, token)
        key = direct.group(1) if direct else speakers.get(token)
        return names.get(key, "") if key else ""

    usage = {"__patterns__": []}

    def note(key, **fields):
        rx = _interpolated(key)
        if rx:
            usage["__patterns__"].append((rx, fields))
        else:
            usage.setdefault(key, fields)

    for m in re.finditer(r"ShowNarration\((.*?)\)\s*;", code, re.S):
        for k in re.finditer(_LOC_CALL, m.group(1)):
            note(k.group(1), page=True)
    # 对白元组 (Speaker, L("key")) 和 Say(Speaker, L("key"), …)
    pair = re.compile(r"[(,]\s*(null|\w+|" + _LOC_CALL + r")\s*,\s*" + _LOC_CALL)
    for m in pair.finditer(code):
        token, key = m.group(1), m.group(3)
        if token == "null":
            note(key, narration=True)
        else:
            name = speaker_name(token)
            if name:
                note(key, speaker=name)

    return usage, _walk(code)


def _walk(code):
    """从 Start 开始按调用展开，得到 key 的出现顺序（近似：分支、并行都按写的先后算）。

    yield return / StartCoroutine 里调用的方法就地展开；别的引用（事件挂接、开场前启动的协程）
    多半是可选内容，放到主线之后。
    """
    methods = _methods(code)
    if not methods:
        return []
    # 第一组：任何像 key 的字符串（Audience(0, "ch6_narr_day_tin", …) 传的是裸字符串）
    token = re.compile(r'\$?"((?:ch\d_|ui_|ach_)[^"]*)"|\b(' + "|".join(map(re.escape, methods)) + r")\b")
    seen, order, deferred = set(), [], []

    def visit(name):
        seen.add(name)
        body = methods[name]
        for m in token.finditer(body):
            if m.group(1):
                order.append(m.group(1))
                continue
            callee = m.group(2)
            if callee in seen:
                continue
            statement = body[body.rfind(";", 0, m.start()) + 1:m.start()]
            in_line = "yield return" in statement or ("StartCoroutine" in statement and order)
            if in_line:
                visit(callee)
            else:
                deferred.append(callee)

    if "Start" in methods:
        visit("Start")
    while deferred:
        name = deferred.pop(0)
        if name not in seen:
            visit(name)
    for name in methods:
        if name not in seen:
            visit(name)
    return order


def story_order(tsv_keys, walked):
    """把 tsv 的 key 按 Director 调用顺序排。代码里没出现的，紧跟它在 tsv 里的前一条。"""
    present = set(tsv_keys)
    ordered, placed = [], set()
    for key in walked:
        rx = _interpolated(key)
        for candidate in ([k for k in tsv_keys if rx.fullmatch(k)] if rx else [key]):
            if candidate in present and candidate not in placed:
                ordered.append(candidate)
                placed.add(candidate)
    previous = None
    for key in tsv_keys:
        if key not in placed:
            ordered.insert(ordered.index(previous) + 1 if previous is not None else 0, key)
            placed.add(key)
        previous = key
    # 标题和简介永远在最前，人名放到最后（它们不是剧情的一步）
    front = [k for k in ordered if re.match(r"ch\d_(title|card_blurb)$", k)]
    back = [k for k in ordered if "_spk_" in k]
    middle = [k for k in ordered if k not in front and k not in back]
    return front + middle + back


# ---------- 章文档里的来源标记 ----------
#
# 第一章是表格（| 键 | 说话人 | zh | en | 标注 |），其余章是列表
# （- `key`、`key` … `key` ｜ 说话人 ｜ **原著（VI）** …）。文档的定义见 ch1 第 3.1 节：
# 原著 = 英文照抄；原著节选 = 删了中间的词句；改写 = 原著有这件事，台词是我们写的；空白 = 原创。


def _source_of_note(text):
    """一段标注文字 -> (来源, 简短说明)。"""
    bold = re.search(r"\*\*(原著[^*]*)\*\*", text)
    if bold:
        inner = bold.group(1)
        if re.search(r"改写|改为|改成", inner):
            return "改写", inner
        if re.search(r"删节|节选|合并|摘", inner):
            return "原著节选", inner
        return "原著", inner
    if "原著节选" in text:
        return "原著节选", "原著节选"
    if re.search(r"我们加|我们写|原创", text):
        return "原创", "文档：我们加的"
    if re.search(r"改写|按原著|原著[：:]|原著里|原著 |（原著", text):
        match = re.search(r"[（(]?(?:改写|按原著|原著)[^）)。]{0,40}", text)
        return "改写", match.group(0).lstrip("（(") if match else "改写"
    return "原创", "文档里没有标注（按文档约定，空白 = 原创）"


def _source_of_cell(cell):
    """第一章表格的“标注”列。"""
    cell = cell.strip()
    if cell.startswith("原著节选"):
        return "原著节选", cell[:60]
    if re.match(r"原著[：:]", cell):
        return "改写", cell[:60]
    if cell.startswith("原著"):
        return "原著", cell[:60]
    if cell.startswith("改写"):
        return "改写", cell[:60]
    return "原创", (cell[:60] if cell else "标注为空白 = 原创")


def _expand_range(first, last, keys):
    """`ch4_lion_001` … `ch4_lion_016`：按数字展开，含 005b 这样带字母的。"""
    a = re.fullmatch(r"(.*_)(\d+)([a-z]?)", first)
    b = re.fullmatch(r"(.*_)(\d+)([a-z]?)", last)
    if not a or not b or a.group(1) != b.group(1):
        return [first, last]
    lo, hi = int(a.group(2)), int(b.group(2))
    result = []
    for key in keys:
        m = re.fullmatch(re.escape(a.group(1)) + r"(\d+)[a-z]?", key)
        if m and lo <= int(m.group(1)) <= hi:
            result.append(key)
    return result


def parse_doc_sources(text, doc_name, keys):
    """{key: (来源, 说明, 文档行号)}。同一 key 多处提到，只取第一处。"""
    marks = {}

    def put(key, source, note, line_no):
        if key in keys and key not in marks:
            marks[key] = (source, note, f"{doc_name}:{line_no}")

    token = re.compile(r"`(" + KEY_RE + r")`")
    for line_no, line in enumerate(text.split("\n"), 1):
        table = re.match(r"^\|\s*`?(" + KEY_RE + r")`?\s*\|", line)
        if table:
            cells = [c.strip() for c in line.strip().strip("|").split("|")]
            if len(cells) >= 5:
                source, note = _source_of_cell(cells[-1])
                put(table.group(1), source, note, line_no)
            continue
        if not line.lstrip().startswith("- "):
            continue
        hits = list(token.finditer(line))
        i = 0
        while i < len(hits):
            # 一组 key：之间只隔 、 或 …
            group, j = [hits[i].group(1)], i
            while j + 1 < len(hits):
                gap = line[hits[j].end():hits[j + 1].start()]
                if not _GROUP_SEP.match(gap):
                    break
                if _RANGE_SEP.match(gap):
                    group.extend(_expand_range(group.pop(), hits[j + 1].group(1), keys))
                else:
                    group.append(hits[j + 1].group(1))
                j += 1
            tail_end = hits[j + 1].start() if j + 1 < len(hits) else len(line)
            source, note = _source_of_note(line[hits[j].end():tail_end])
            for key in group:
                put(key, source, note, line_no)
            i = j + 1
    return marks


def load_sources(root, stem, keys):
    marks = {}
    for doc in CHAPTER_DOCS.get(stem, []):
        path = Path(root) / "docs" / "chapters" / doc
        if path.exists():
            for key, value in parse_doc_sources(path.read_text(encoding="utf-8"), doc, set(keys)).items():
                marks.setdefault(key, value)
    for key, (source, note) in MANUAL_SOURCES.items():
        if key in keys:
            marks.setdefault(key, (source, note, ""))
    # 章名和“第几章 · 完”不算谁写的剧情：文档里空白也不记成原创
    for key in keys:
        if re.match(r"ch\d_(title|end_card)$", key):
            marks.pop(key, None)
    return marks


# ---------- 占位与按键提醒（只提醒，不拦） ----------

def tokens(text):
    return sorted(set(re.findall(r"\{\d+\}", text or "")))


def has_f_key(text):
    return bool(re.search(r"(?<![A-Za-z])F(?![A-Za-z])", text or ""))


def warnings_for(new, old):
    """改完的文字和原文比：{0} 少了多了、F 键提示没了。"""
    found = []
    if tokens(new) != tokens(old):
        found.append(f"占位符变了：原来 {' '.join(tokens(old)) or '没有'}，现在 {' '.join(tokens(new)) or '没有'}。游戏里靠它填数字，改错会显示不对或报错。")
    if has_f_key(old) and not has_f_key(new):
        found.append("这条原来有 F 键提示，现在没了。互动键永远是 F。")
    return found
