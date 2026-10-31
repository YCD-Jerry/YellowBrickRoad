---
name: all-done-report-line
description: "After a big batch of updates is confirmed fully done, end the message with the line 报告长官！所有任务已执行完毕！请指示！ as its own paragraph"
metadata:
  node_type: memory
  type: feedback
  originSessionId: f85a599d-ec83-4819-b783-f167a2d9a28b
  modified: 2026-10-31T12:51:31.090Z
---

When a large round of updates (many sessions, rebuilds, fixes) is confirmed completely done, the commander's final message to the user ends with this line, alone in its own paragraph, as the very last thing:

报告长官！所有任务已执行完毕！请指示！

**Why:** the user asked for it on 2026-10-31 (「以后你像这样进行一大堆内容跟新，你确认全搞定后要说一句……这句直接单独成段，在你发给我的东西最后」), so they can tell at a glance when a whole round has finished.

**How to apply:** only when everything in the round is verified done (commits pushed, rebuilds finished, World rebuilt). Not for interim progress notes, and not when items are still pending.
