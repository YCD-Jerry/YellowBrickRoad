"""Lists the spoken lines in the chapter directors that the face-to-face mechanism doesn't reach (N-61).

No Unity needed. Run from the repository root: python .claude/skills/face-to-face/check_conversations.py
Exit code 1 if anything needs a look: a speaker with no body in TalkBodyOf, or a direct m_Hud.Talk / m_Hud.Say by a named speaker.
"""
import glob
import os
import re
import sys

DIR = "Assets/_Project/Scripts/Narrative"
BASE_ROLES = {"dorothy", "toto"}
# Voices with no one there, by design: nobody to turn.
VOICES = {"hint", "groan", "growl", "seller"}

NAMED = re.compile(r'LocalizedString\s+(\w+)\s*=>\s*(?:L|UI)\("([^"]*spk_([^"]*))"\)')
CAST_ROW = re.compile(r'"(\w+)"\s*=>\s*\w+')
CALL = re.compile(r'\b(Conversation|ConversationFacing|Monologue|Musing)\(')
DIRECT = re.compile(r'm_Hud\.(Talk|Say)\(\s*([\w.()"]+)')
SPEAKER = re.compile(r'\(\s*(\w+)\s*,\s*(?:L|UI)\("')


def call_text(source, start):
    depth = 0
    for i in range(start, len(source)):
        if source[i] == "(":
            depth += 1
        elif source[i] == ")":
            depth -= 1
            if depth == 0:
                return source[start:i]
    return source[start:]


def main():
    problems = 0
    for path in sorted(glob.glob(os.path.join(DIR, "Ch*Director.cs"))):
        source = open(path, encoding="utf-8-sig").read()
        name = os.path.basename(path)[:-3]
        roles = {m.group(1): m.group(3) for m in NAMED.finditer(source)}
        roles.setdefault("Dorothy", "dorothy")
        body = re.search(r"TalkBodyOf\(string role\) => role switch\s*\{(.*?)\};", source, re.S)
        cast = set(CAST_ROW.findall(body.group(1))) if body else set()
        cast |= BASE_ROLES
        counts = {}
        lines = []
        for m in CALL.finditer(source):
            if source[max(0, m.start() - 16):m.start()].strip().endswith("IEnumerator"):
                continue
            kind = m.group(1)
            counts[kind] = counts.get(kind, 0) + 1
            line_no = source.count("\n", 0, m.start()) + 1
            text = call_text(source, m.end() - 1)
            speakers = [s for s in SPEAKER.findall(text) if s != "null"]
            if kind == "Monologue":
                continue
            lost = sorted({s for s in speakers if s in roles and roles[s] not in cast and roles[s] not in VOICES})
            if lost:
                problems += 1
                lines.append(f"  NO BODY  line {line_no}: {kind} speaker {', '.join(lost)} (add to TalkBodyOf, or use Monologue)")
            built = kind in ("Conversation", "ConversationFacing") and "lines" in text and not speakers
            if built:
                lines.append(f"  (built)  line {line_no}: {kind} with its lines built elsewhere; speakers not read here")
        for m in DIRECT.finditer(source):
            who = m.group(2)
            line_no = source.count("\n", 0, m.start()) + 1
            kind = m.group(1)
            if who in ("null", "UI(\"spk_hint\")"):
                continue
            problems += 1
            lines.append(f"  BYPASS   line {line_no}: m_Hud.{kind}({who}, ...) doesn't turn anyone")
        print(f"{name}: " + ", ".join(f"{k} {v}" for k, v in sorted(counts.items())) if counts else f"{name}: no staged lines")
        missing = sorted({r for r in roles.values() if r not in cast and r not in VOICES})
        if missing:
            lines.append(f"  speakers with no body: {', '.join(missing)}")
        for line in lines:
            print(line)
    print(f"\n{problems} to look at.")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
