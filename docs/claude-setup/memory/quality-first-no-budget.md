---
name: quality-first-no-budget
description: "User cancelled the triangle budget on 2026-11-02: quality first, cut later; don't lower quality to fit a number or the web build"
metadata:
  node_type: memory
  type: feedback
  originSessionId: f85a599d-ec83-4819-b783-f167a2d9a28b
  modified: 2026-11-02T14:16:56.027Z
---

There is no triangle budget any more, including the 1,000,000 forest figure. Quality comes first; performance is cut later.

**Why:** user, 2026-11-02: 「现在我取消那100万的限制，我们优先保证质量，一切以质量为先。削质量以后都能削的，但是把质量堆高可没那么容易。」 The user accepts that the game may be hard to run on the web because the project is large.

**How to apply:** don't lower detail, count or texture size to meet a number or the web build. Still report triangle and draw-call numbers so later cuts are informed. Bugs like flickering trees are still bugs. Also: the prologue no longer has a deliberate gray look (same day: 「让画面怎么诱人怎么来」).

**Keep both, don't just delete (user, same day):** 「现在有的你也没必要纯删了，我们可以二者都保留，根据需要来。如果上Steam 的话，我们肯定就要用最好质量的」. When replacing an asset or look, keep the old one selectable (a switch, a quality tier, an old version kept at its own path) where that costs little. A Steam build uses the best quality; a web build can use a lighter tier.
