---
name: three-tries-then-stop
description: "After three attempts at the same problem without improvement, stop and report to the commander with numbers; don't try a fourth blind"
metadata:
  node_type: memory
  type: feedback
  originSessionId: b86682da-915f-4a01-8a0e-03df3954a883
  modified: 2026-10-28T13:23:32.546Z
---

If three versions of a fix for the same problem haven't improved the measured result, stop, report the numbers to the commander and propose a different approach, instead of trying again.

**Why:** 2026-10-28 the two-segment skirt bones went through four versions in an evening, each worse than the one-piece skirt; the commander: "以后同一个问题试三版还没改善，就先停下来告诉我，换个办法".

**How to apply:** count versions per problem; set a stop line (what number counts as better) before starting; when it's hit without improvement, push the last good state and ask.
