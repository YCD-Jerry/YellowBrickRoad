# 多萝西重做：给用户的素材（2026-11-06）

用户原话：「你把原来多罗西最老的那一套衣服款式找出来，就是那个四视图，我会让 ChatGPT 根据它原来那个款式不改脸的样子重新改一遍衣服，再生成一道新的四视图，然后再来重新进行建模。这一步我会自己手动来做，你要做就把素材都给我。」

## 图（都是原图的拷贝，原件在 `SourceArt/concept/`）

| 文件 | 是什么 | 现在游戏里用没用 |
|---|---|---|
| `1_最老_ART-010_v3_9岁.png` | 最早的一版，9 岁，碎花裙加围裙。2026-10-27 因为太小、做成 3D 后眼睛有恐怖谷感，被换掉 | 没用 |
| `2_第一版12岁_ART-129_v3.png` | 第一版 12 岁，碎花裙加围裙，A 字姿势，你当时确认过 | 没用 |
| `2b_第一版12岁脸部_ART-129_face.png` | 同一版的正脸头像，你确认过 | 没用 |
| `3_现在序章模型_ART-189_v2.png` | 现在序章（堪萨斯）的多萝西，T 字姿势 | 用（SK_DorothyKansas） |
| `4_现在奥兹模型_ART-130_dorothy14_v2.png` | 现在第一章以后的多萝西：蓝白格子裙、粉遮阳帽、银鞋。**换衣服后脸变了的就是这一版** | 用（SK_Dorothy 及所有变体） |
| `5_奥兹装旧版_ART-130_dorothy12_v3.png` | 更早的一版奥兹装，供参考衣服款式 | 没用 |

## 给 ChatGPT 的话（草稿，按你选的那张改）

把你选的那张（比如 2 或 3）作为参考图一起发过去：

```text
This is our Dorothy. Keep her face, head, hair and body exactly as in the reference image: same face shape, eyes, nose, mouth, freckles, skin, hair colour and hairstyle, same height and proportions. Change only her clothes into her Land of Oz outfit from L. Frank Baum's 1900 book: a faded blue-and-white gingham dress with a small round white collar and puffed short sleeves, white ankle socks, and low silver shoes with pointed toes (the book: "silver shoes with pointed toes"). She wears NO hat: her hair is gathered at the nape with the same plain knotted strip of cloth, short ends hanging straight down. No bow, no ribbon, no braids, nothing from the 1939 film. Character turnaround sheet for a 3D game model, four full-body views in a row: front, left side, back, right side, A-pose with arms down at about 45 degrees and fingers open, feet slightly apart. Identical in every view, orthographic, even soft studio light, no cast shadows, plain light grey background, no text.
```

再单独要一张粉色遮阳帽的道具图（正、侧、后、四分之三，灰底，无人）。

## 总指挥的建议

- **银鞋是尖头的**（原著第二章：silver shoes with pointed toes），提示词里已经写上。建模做的银鞋道具现在是圆头，照旧模型做的，新四视图到了以后改成尖头。

- **头上不画帽子。** 遮阳帽和金帽都做成单独的道具挂在头上，以后想戴哪顶就换哪顶，N-175（一次只戴一顶帽子）的问题就从根上没了，也不用再补头发。
- 第八章回家时穿袜子的那一版，可以拿新模型改，不用再出图。
- 新四视图交来后，照常走 Tripo（Smart Mesh、四边面、最高精度，先看白模），然后进 Blender 绑骨。骨骼名照旧，游戏里的代码就不用改。
- 在你出新图之前，建模和美术流水线先停下多萝西发片那张单（ART-313、314），免得白花积分。
