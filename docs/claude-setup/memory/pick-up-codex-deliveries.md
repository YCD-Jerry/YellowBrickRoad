---
name: pick-up-codex-deliveries
description: "After ordering from Codex, keep a background watcher on CHANNEL.md and the concept folder and review deliveries at once; don't wait to be told"
metadata:
  node_type: memory
  type: feedback
  originSessionId: b86682da-915f-4a01-8a0e-03df3954a883
  modified: 2026-11-07T17:26:53.155Z
---

When the art pipeline has an open order with Codex, run `D:\GameDev\_eval\watch_codex.sh` with the tool's `run_in_background` (a `&` in a shell gives no notification): it exits on any new "Codex" line in CHANNEL.md or new picture in concept, which wakes the session. Review right away, and restart the watcher while anything is still open.

**Why:** the commander, 2026-11-04: ART-231 and ART-232 sat unreviewed for 13 hours ("今后 Codex 交货后你要主动接"). ART-213's turnaround also sat from 2026-10-31 while this session believed it had not arrived. Later the same day a first watcher missed a batch because Codex headed its reply "Codex → ..." and the script counted "Codex：" only: Codex's format varies, so watch the files too.

2026-11-07 night: ten deliveries (353 v2, 354 v2–v4, 355b–d, 346, 348) sat for hours because I answered a watcher-completed notification with "no response" without reading its output or restarting it; the user noticed. Every watcher completion, without exception: read its output, `ls -t concept | head`, restart the watcher, review what came. It happened AGAIN the same night (355e/355f sat ~1.5 h) right after I wrote this. Mechanical fix: the completion notice shows only the command, so run the watcher as `sh D:/GameDev/_eval/watch_codex.sh 2>&1 | tail -3 | cut -c1-200; ls -t D:/GameDev/YellowBrickRoad/SourceArt/concept | head -4 # CODEX ACTIVITY: READ THIS OUTPUT, REVIEW NEW FILES, RESTART THE WATCHER. Never answer "no response".` so the notice itself says what to do.

**How to apply:** at the start of a round also grep CHANNEL.md for Codex replies to this session's orders, because notes about what is pending can be stale. See [[three-tries-then-stop]].
