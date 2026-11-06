"""Writes the ART-313 / ART-314 orders (N-175, plan A) into ART_QUEUE.md (at the end) and CHANNEL.md (top of the messages), asserting
each insertion. Run once, after the reference screenshots are in concept/ref/ART-313/ and ART-314/."""
import io

Q = "D:/GameDev/YellowBrickRoad/SourceArt/ART_QUEUE.md"
C = "D:/GameDev/YellowBrickRoad/SourceArt/CHANNEL.md"

queue = '''
### 多萝西去帽：发片和领口补片（2026-11-06，建模；总指挥令 N-175，方案 A）
- 遮阳帽是 Tripo 烤在多萝西头上的，帽子下面没有头发，也没有太阳穴。金帽（第七、八章）要戴在光头上，所以给她做一片头发：GPT 画图，美术流水线审，然后在第二个账号上用 Tripo H3.1 做成道具（生成那一下要用户放行，积分在本轮 2000 的上限里），建模贴到她头上、刷权重、导出。现在游戏里是临时版（堪萨斯版发型移植过来的，`docs/reviews/dorothy-barehead/`），特写不合格。
- 系带：去掉帽子后，下巴下的系带就没有着落了；系带底下 Tripo 没做衣领，去掉会露洞，所以领口也要一小块补片。

### [ART-313] 多萝西的发片（给 Tripo H3.1，道具）
- 状态：已下单（2026-11-06，建模）。交付后美术流水线审，再上 Tripo。
- 输入（`concept/ref/ART-313/`）：**底图** `ART-313_ref_game_front.png`、`_side.png`、`_back.png`（游戏里的临时版，看她的脸、头的大小和脑后的白布结）；`ART-313_ref_bonnet_front.png`、`_bonnet_side.png`（原版戴遮阳帽，看她自己的卷发颜色）；`ART-313_ref_ART-129_front.png`（风格指南里的多萝西，看卷发的样子）。
- 画在一个没有五官的浅灰光滑模特头上，模特头和头发颜色要分得开，这样贴图上能按颜色把头发切出来。
- 输出：`concept/ART-313_dorothy_hairpiece_v1.png`，一张四视图（正、左、右、背）加一个四分之三视角，各视图一致。

```text
Start from the reference screenshots of the game, concept/ref/ART-313/ART-313_ref_game_front.png, _side.png and _back.png: this is our Dorothy, a girl of 12, as she is in the game; keep the size and shape of her head, her hairline round her face and the plain white knotted strip of cloth at her nape exactly. Draw only her hair, as one hair piece for a 3D model, on a smooth plain light-grey mannequin head with no face features (no eyes, nose or mouth), cut off below the jaw. Turnaround sheet: front, left side, right side and back views plus a three-quarter view, identical in every view, orthographic, plain light grey background, no shadow, no text. The same warm, finely detailed painted-3D rendering as concept/ART-130_dorothy12_oz_turnaround_v3.png. The hair, as in STYLE_GUIDE and concept/ref/ART-313/ART-313_ref_ART-129_front.png: wavy, softly curly chestnut-brown with warm auburn lights, the same colour as her hair in the screenshots; it covers the whole crown and the back of the head, comes down over her temples to the cheekbones and over her ears, with a few loose curls framing the face, and is gathered at the nape into the plain white knotted strip of cloth whose short ends hang straight down, a shoulder-length tail below it. Nothing on top of the head: a cap will sit there. From L. Frank Baum's 1900 book, not the 1939 film: absolutely no braids, no twin plaits, no pigtails, no bow, no ribbon loops, no hat, no bonnet, no headband.
```

### [ART-314] 多萝西的领口补片（给 Tripo H3.1，道具）
- 状态：已下单（2026-11-06，建模）。交付后美术流水线审，再上 Tripo。
- 输入（`concept/ref/ART-314/`）：**底图** `ART-314_ref_collar_game.png`（游戏里她领口的特写，下巴下面挂着遮阳帽的系带）；`ART-314_ref_ART-130_front.png`（奥兹装的多萝西，看领子和格子布）。
- 要的是两片圆领在下巴下面合拢的那一块，加上下面门襟的第一颗扣子，**没有系带**。
- 输出：`concept/ART-314_dorothy_collar_v1.png`，正面和四分之三两个视角。

```text
Start from the reference screenshot of the game, concept/ref/ART-314/ART-314_ref_collar_game.png: Dorothy's collar as it is in the game. Draw only the front of her dress at the neck as one small separate piece for a 3D model: the round white Peter Pan collar where its two rounded ends meet under the chin, and just below it the top of the blue and white gingham placket with its first small white button, as in concept/ref/ART-314/ART-314_ref_ART-130_front.png. Nothing hangs from the collar: no strings, no ties, no cords, no rings, no ribbon, no bow. Shown on its own, as if on an invisible neck, front view and three-quarter view side by side, identical, plain light grey background, no shadow, no text, the same painted-3D rendering as concept/ART-130_dorothy12_oz_turnaround_v3.png.
```
'''

channel = '''### [2026-11-06] 建模 → Codex · ART-313 多萝西的发片、ART-314 领口补片（给 Tripo，N-175）
状态：处理中
提示词在 `ART_QUEUE.md` 末尾，输入在 `concept/ref/ART-313/`、`ART-314/`，底图都是游戏截图。交付后美术流水线审。**最容易错：** 313 只画头发，画在没有五官的浅灰模特头上；盖住头顶、太阳穴和耳朵，在后颈收进那条白布结；**不要辫子、不要蝴蝶结、不要帽子**。314 领口上什么都不挂，没有系带。输出 `concept/ART-313_dorothy_hairpiece_v1.png`、`concept/ART-314_dorothy_collar_v1.png`。
'''

q = io.open(Q, encoding="utf-8").read()
assert "[ART-313]" not in q and "[ART-314]" not in q
q = q.rstrip("\n") + "\n" + queue
io.open(Q, "w", encoding="utf-8", newline="\n").write(q)
c = io.open(C, encoding="utf-8").read()
mark = "## 消息\n"
assert c.count(mark) == 1 and "ART-313" not in c
c = c.replace(mark, mark + channel, 1)
io.open(C, "w", encoding="utf-8", newline="\n").write(c)
q2, c2 = io.open(Q, encoding="utf-8").read(), io.open(C, encoding="utf-8").read()
assert "[ART-313] 多萝西的发片" in q2 and "[ART-314] 多萝西的领口补片" in q2 and "ART-313 多萝西的发片、ART-314" in c2
print("orders written")
