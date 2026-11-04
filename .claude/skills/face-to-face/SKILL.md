---
name: face-to-face
description: Staging rule for spoken lines in YellowBrickRoad's chapter directors. Use whenever writing or changing dialogue, a Conversation, Monologue, Musing, a new speaker or NPC in a ChNDirector, or when someone reports characters not looking at each other, companions standing far from a talk, or small talk waiting for a key. Includes a check script that lists every conversation that doesn't take effect.
---

# 面对面聊天

用户原话（N-61，2026-11-04）：「当你识别到他们在面对面的聊天，就是这个谈话理应面对面聊天的时候，他们就必须面对面聊天。」

机制在 `StoryDirector` 和 `TalkStage` 里，导演不用每句手写 `Face`。写对话时只需要选对入口。

## 选哪个入口

| 这段话是 | 用 | 效果 |
|---|---|---|
| 人和人说话（默认） | `Conversation(...)` | 说话人和听的人互相转身、转头，其余的人看说话人，同伴走到 3 到 5 米内（N-51）。每句等空格 |
| 对着某个东西说 | `ConversationFacing(thing, ...)` | 所有人看那个东西，同伴照样围过来 |
| 自言自语、画外音、远处的声音 | `Monologue(...)` | 谁也不转，每句等空格 |
| 边走边说（small talk） | `Musing(秒数, ...)` | 永远自动播放，时长按字数算，只转头不转身。秒数参数已经不起作用（N-79） |

听的人怎么定：上一个说话的人；没有就下一个；再没有就 8 米内的多萝西；再没有就 8 米内最近的同伴。

## 必须遵守

1. **新角色开口前要有身体。** 说话人的键名写成 `…spk_<角色>`，并在该章导演的 `TalkBodyOf` 里加一行 `"<角色>" => m_某人`。名字对不上就没有身体，这句话没人会转。
2. **画外音不要塞进 `Conversation`。** 没有身体的说话人不算错，但自言自语要明确写成 `Monologue`。
3. **不要再为谈话手写 `Face` 或 `m_Hud.Talk`。** `m_Hud.Talk` 和 `m_Hud.Say` 绕过机制，检查脚本会列出来。手写 `Face` 只留给谈话以外的走位，或说话前的特定朝向。
4. **不夺走玩家。** 玩家能走时，多萝西（或玩家正在操控的人）只转头不转身，同伴也不围过来，照常跟随。玩家的镜头任何时候都不动。
5. **不瞬移。** 同伴只能走过去。隔着峡谷、河，或路超过 30 米走不到的，就留在原地，只转头。
6. **身体不能转的情况由机制处理：** 正在走、被骑着或抱着、NavMeshAgent 关着（杆子上的稻草人、生锈的铁皮人、筏上）的人只转头。

导演在谈话途中给同伴下的 `Follow`、`MoveTo`、`Stay` 优先，当场结束他的围拢。

## 检查

静态检查（不用开 Unity）：列出每个导演的所有谈话，以及绕过机制、说话人没有身体的地方。

```bash
python .claude/skills/face-to-face/check_conversations.py
```

场景检查：确认每个说话人在场景里真有身体和头骨。按项目规矩先过 `guard.ps1`，再运行：

```bash
unity command editor invoke_menu --path "YBR/Check/Face To Face (N-61)" --timeout 300
```

结果写在控制台。`NO BODY` 和 `NO HEAD` 都要处理，或者写明为什么这个角色只是声音。

转头和转身的实际效果只有用户试玩能定，这些检查证明不了。报告里要写明没验证。
