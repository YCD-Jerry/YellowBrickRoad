# -*- coding: utf-8 -*-
"""只动副本，不碰真实 tsv：python test_story_editor.py [项目目录]

检查：每个 tsv 的每一行、每一格写回同样的字，文件字节不变；改一格只变一行；改回来和原文件一字节不差；
注释、CRLF 文件（Ch3）、备注文件和 HTTP 的本机校验。
"""
import http.client
import json
import shutil
import sys
import tempfile
import threading
from http.server import ThreadingHTTPServer
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.dont_write_bytecode = True
import server  # noqa: E402

SOURCE = Path(sys.argv[1]) if len(sys.argv) > 1 else HERE.parent.parent
failures = []


def check(ok, text):
    print(("  ok  " if ok else "FAIL  ") + text)
    if not ok:
        failures.append(text)


def make_copy(target):
    for rel in (server.TSV_DIR, server.DIRECTOR_DIR, Path("docs/chapters")):
        shutil.copytree(SOURCE / rel, target / rel)


def post(port, path, body, headers=None):
    conn = http.client.HTTPConnection("127.0.0.1", port, timeout=10)
    send = {"Content-Type": "application/json"}
    send.update(headers or {})
    conn.request("POST", path, json.dumps(body).encode("utf-8"), send)
    reply = conn.getresponse()
    return reply.status, json.loads(reply.read().decode("utf-8"))


def main():
    with tempfile.TemporaryDirectory(prefix="story_editor_") as temp:
        root = Path(temp)
        make_copy(root)
        real = {p.name: p.read_bytes() for p in (SOURCE / server.TSV_DIR).glob("*.tsv")}
        store = server.Store(root)

        # 1. 全部写回同样的字：字节不变
        cells = 0
        for stem in store.files:
            path = store.path_of(stem)
            before = path.read_bytes()
            for key, zh, en, _ in server.read_rows(path):
                for field, value in (("zh", zh), ("en", en)):
                    reply = store.save(stem, key, field, value, value, False)
                    assert reply["ok"], key
                    cells += 1
            check(path.read_bytes() == before, f"{stem}.tsv 全部 {cells} 格写回后字节不变（累计）")

        # 2. 改一格：只变一行，行尾不变；改回来字节完全一样
        for stem, key, field in (("Ch3", "ch3_tin_001", "zh"), ("Ch1", "ch1_dor_001", "en"), ("UI", "ach_count", "zh")):
            path = store.path_of(stem)
            before = path.read_bytes()
            old = next(r for r in server.read_rows(path) if r[0] == key)
            old_value = old[1] if field == "zh" else old[2]
            store.save(stem, key, field, old_value + "（测试）", old_value, False)
            after = path.read_bytes()
            a, b = server.split_lines(before), server.split_lines(after)
            changed = [i for i in range(len(a)) if a[i] != b[i]]
            check(len(a) == len(b) and len(changed) == 1, f"{key}：只有一行变了")
            check(server.line_ending(a[changed[0]]) == server.line_ending(b[changed[0]]), f"{key}：行尾没变")
            store.save(stem, key, field, old_value, old_value + "（测试）", False)
            check(path.read_bytes() == before, f"{key}：改回来和原文件一字节不差")

        # 3. 磁盘被别人改过：冲突，不写；别的行不受影响
        path = store.path_of("Ch1")
        before = path.read_bytes()
        reply = store.save("Ch1", "ch1_dor_002", "zh", "新字", "我以为的旧字", False)
        check(reply.get("conflict") and path.read_bytes() == before, "旧值对不上时报冲突，不写文件")
        outside = before.replace(b"ch1_dor_003\t", b"ch1_dor_003\t[other session]", 1)
        path.write_bytes(outside)
        old = next(r for r in server.read_rows(path) if r[0] == "ch1_dor_002")[1]
        store.save("Ch1", "ch1_dor_002", "zh", "新字", old, False)
        check(b"[other session]" in path.read_bytes(), "保存前重新读文件，别的会话写的内容还在")
        store.save("Ch1", "ch1_dor_002", "zh", old, "新字", False)
        path.write_bytes(before)

        # 4. 制表符和换行不能进 tsv
        store.save("Ch0", "ch0_title", "zh", "序章\t灰色\n的家", None, False)
        row = next(r for r in server.read_rows(store.path_of("Ch0")) if r[0] == "ch0_title")
        check(row[1] == "序章 灰色 的家" and len(server.read_rows(store.path_of("Ch0"))) == 25, "制表符、换行换成空格，行数不变")

        # 5. 备注：往返、转义、删除
        store.save_note("ch1_dor_001", True, "第一行\n第二行\t带 tab \\ 反斜杠")
        store.save_note("ch2_dor_001", False, "只有备注")
        notes = server.read_notes(store.notes_path)
        check(notes["ch1_dor_001"]["delete"] and notes["ch1_dor_001"]["note"] == "第一行\n第二行 带 tab \\ 反斜杠", "备注读回一致")
        check(store.notes_path.read_text(encoding="utf-8").splitlines()[0] == server.NOTES_HEADER, "备注文件有表头")
        store.save_note("ch1_dor_001", False, "")
        check("ch1_dor_001" not in server.read_notes(store.notes_path) and "ch2_dor_001" in server.read_notes(store.notes_path),
              "清空备注只去掉那一行")

        # 6. HTTP：本机校验
        server.Handler.store = store
        httpd = ThreadingHTTPServer(("127.0.0.1", 0), server.Handler)
        port = httpd.server_address[1]
        threading.Thread(target=httpd.serve_forever, daemon=True).start()
        status, _ = post(port, "/api/note", {"key": "ch1_dor_001", "note": "x"}, {"Origin": "https://evil.example"})
        check(status == 403, "别的网页来的 POST 被拒")
        status, _ = post(port, "/api/save", {"file": "../../x", "key": "a", "field": "zh", "value": "b"})
        check(status == 404, "文件名不在白名单被拒")
        status, reply = post(port, "/api/save", {"file": "Ch2", "key": "ch2_title", "field": "zh", "value": "第二章 · 测试"})
        check(status == 200 and reply["ok"], "正常保存")
        httpd.shutdown()

        # 7. 真实 tsv 没被碰
        check(all((SOURCE / server.TSV_DIR / name).read_bytes() == data for name, data in real.items()), "真实 tsv 字节未变")

        # 8. 占位符和 F 键提醒
        from rules import warnings_for
        check(len(warnings_for("看看四周", "看看四周（{0}/3）")) == 1, "{0} 被删会提醒")
        check(len(warnings_for("捡起树枝", "F  捡起树枝")) == 1, "F 键提示被删会提醒")
        check(not warnings_for("F  捡树枝", "F  捡起树枝"), "只改别的字不提醒")

    print("\n全部通过" if not failures else f"\n{len(failures)} 项失败")
    sys.exit(1 if failures else 0)


if __name__ == "__main__":
    main()
