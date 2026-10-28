# 第三章：铁皮人的故事，六格漫画（2026-10-28）

用户决定（第三章会话）：「皮影戏我也不要了，把那个小屋的门封死吧，换成那个正常的门……描绘铁皮人之前的故事，直接让 GPT 生成那种 4 格或 6 格漫画。」

于是：皮影戏（`ShadowPlay.cs`）删掉，小屋不能进；给铁皮人的腿上完油，他马上讲自己的故事，用旁白页一格一格放（`Hud.ShowNarration`，全屏，按空格翻页，每页一格画 + 一行字幕），和各章开场、结尾的旁白插画是同一种页面。镜头没有被拿走：旁白页和开场旁白一样，是叠在画面上的一页纸。

## 给 GPT 的单（总指挥编号、下单）

- 画风：选定画风（STYLE_GUIDE 风格 B），同 ART-120、ART-185 的旁白插画。
- 用途：第三章的旁白页，全屏显示，四周淡出到深色。**图里没有任何文字和对话框**（字幕由游戏按语言显示）。六张是同一个故事的连环画，同一个人前后要认得出来。
- 尺寸：每张 1536×1024。
- 输出：`concept/ART-xxx_ch3_story_1_v1.png` … `_6_v1.png`；Claude 接入 `Assets/_Project/Art/Narration/N3_Story_1.png` … `N3_Story_6.png`。
- 原著第五章，**不是 1939 电影**。不出血、不画断肢：斧头"滑脱"只画斧头飞出去、他吃惊；变成锡只画锡匠给他装上一段新的锡手臂/锡腿。
- 人物：
  - 樵夫（变成铁皮人前）：一位年轻的芒奇金樵夫，个子不高，蓝色芒奇金衣服和尖顶宽檐帽，结实，和善。
  - 芒奇金姑娘：一位美丽的芒奇金姑娘，蓝衣服，系围裙。
  - 老妇人：和姑娘同住的老妇人，很懒，不想让姑娘出嫁。
  - 东方恶女巫：一个瘦小、驼背的老女巫，灰白头发，深色斗篷，**不是绿皮肤，不戴尖帽骑扫帚**（避开电影形象）。
  - 锡匠：围着皮围裙的芒奇金锡匠，戴眼镜，手里拿锤子和锡片。
  - 铁皮人：照 ART-134 的设定（全身锡、漏斗帽、关节铆钉）。
- 六格内容（字幕 key `ch3_story_1..6`，见 `Ch3.tsv`）：
  1. 东方森林里一间小木屋旁，年轻的樵夫抡斧砍树，他年老的父亲在一旁捆柴。阳光穿过树林。
  2. 樵夫在林边小屋前遇见芒奇金姑娘，两人相视而笑；他手里拿着一束野花。
  3. 昏暗的小屋里，老妇人把一篮东西递给瘦小驼背的东方女巫；女巫枯瘦的手指着靠在墙边的斧头，斧头泛着一点幽暗的光。
  4. 森林里，斧头从樵夫手里滑脱、在空中打转飞出去，他吃惊地后仰；画面一角，锡匠的作坊里摆着锡做的胳膊和腿（暗示一次次被换上锡）。
  5. 锡匠的作坊：樵夫已经几乎全身是锡，锡匠正给他装上锡做的胸膛；胸口是空的，什么也没有。窗外，芒奇金姑娘远远地走开。
  6. 大雨里的森林，全身是锡的铁皮人举着斧头锈在原地，雨水顺着他流下；地上落叶，背景是他自己的小木屋（照 ART-135）。安静、孤单，但不吓人。

## 提示词（GPT 按 STYLE_GUIDE 填 `{STYLE}`）

```text
A six-panel storybook sequence, each panel a separate 1536x1024 illustration, no text, no speech bubbles, the same characters recognisable across all six. Based on L. Frank Baum's 1900 book, not the 1939 film. Gentle, no blood, no severed limbs.
1) In a sunny eastern forest beside a small log cottage, a young Munchkin woodman in blue Munchkin clothes and a pointed broad-brimmed hat swings his axe at a tree while his old father ties bundles of firewood nearby. {STYLE}
2) At the forest edge in front of a little cottage, the young woodman meets a pretty Munchkin girl in blue with an apron; they smile shyly at each other; he holds a small bunch of wildflowers. {STYLE}
3) Inside a dim cottage, a lazy old woman hands a basket to a thin, bent old witch with grey hair and a dark cloak (no green skin, no pointed hat, no broom); the witch points a bony finger at an axe leaning against the wall, which glows faintly and darkly. {STYLE}
4) In the forest the axe slips from the woodman's hands and spins away through the air; he leans back, startled. In a corner of the panel, a tinsmith's workshop shelf holds a tin arm and a tin leg, hinting that he is being replaced piece by piece. No injury shown. {STYLE}
5) A tinsmith's workshop: a Munchkin tinsmith in a leather apron and spectacles fits a tin chest onto the woodman, who is now almost entirely made of tin; the open chest is empty inside. Through the window, the Munchkin girl walks away into the distance. {STYLE}
6) Heavy rain in the forest: the Tin Woodman, all of tin with a funnel cap, stands rusted stiff with his axe raised, rain running down him, fallen leaves at his feet, his small log cottage behind him. Quiet and lonely, not frightening. {STYLE}
```
