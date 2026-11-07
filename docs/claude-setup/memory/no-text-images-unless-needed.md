---
name: no-text-images-unless-needed
description: "User 2026-11-08: don't order GPT images of ordinary text; credits, cards, notes and UI words are typed in the UI font; only real titles get lettering, with the reason in the order"
metadata:
  node_type: memory
  type: feedback
  originSessionId: b86682da-915f-4a01-8a0e-03df3954a883
  modified: 2026-11-07T18:10:34.908Z
---

「除非必要，不要再对普通的文字生成图像。」 Credits, cards (e.g. thank-you lines), explanations and interface words are typed with the UI font. Only things like the game title or chapter titles get a GPT lettering order, and that order states why it is necessary. Existing lettering stays in use.

**Why:** the user cancelled ART-356 ("Thank You for Playing") on 2026-11-08 (N-251) and then made it a rule; the commander wrote it into CLAUDE.md and TEAM §9.
**How to apply:** before any `LT_*` order, ask whether a font would do; if a chapter asks for lettering, propose the font first. Recorded at the top of `SourceArt/ART_QUEUE.md`. Related: [[review-art-style-against-screenshot]].
