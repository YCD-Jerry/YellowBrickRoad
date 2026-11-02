---
name: overnight-and-daily-research
description: "User often leaves Claude working overnight: check hourly and start new useful work unprompted; every day scan X and GitHub for 3D game craft and save what's useful"
metadata:
  node_type: memory
  type: feedback
  originSessionId: f85a599d-ec83-4819-b783-f167a2d9a28b
  modified: 2026-11-02T16:25:46.491Z
---

The user will often leave Claude working all night. While they sleep, check progress every hour and keep going: if there is more worth doing, do it without waiting. Every day, look through X (Twitter) and GitHub for high-quality 3D games like this one, and save good prompts, skills and experience.

**Why:** user, 2026-11-03: 「以后我会经常通宵让你干活。睡觉的时候，你每个小时都要检查一次。当你觉得还有什么新的要干的，你也可以继续干。另外，你还可以每天都上推特和 GitHub 看一看有没有类似我这种3D 精品游戏的，他们有好的 prompt 和 skill 和经验，我们都可以借鉴，也需要存下来。」Same day: 「额度你大胆用」 (the account is Max).

**How to apply:** when the user says they are going to sleep, set an hourly check (CronCreate is session-only, so set it again in any new session). The daily scan is a scheduled task; findings go to `docs/research/` in the repo, with source links. Read other people's skills before using them, and don't install anything from a scan without review. Keep the standing limits: no play mode, no logins or purchases, and overnight work still needs the guard and the editor lock.

**Don't assume the computer is on (user, same night):** 「你不能假定我这个电脑一直都是开着……你只要一天内有这么一次就行了，不一定要把时间定死。」 The scan needs to happen once in a day, at no fixed time: a run missed while the machine was off happens at the next launch, and a run that finds today's file already there stops at once. Say honestly when a check or a scan didn't happen because the machine was off.
