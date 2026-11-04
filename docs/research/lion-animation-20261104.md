# 狮子走路：诊断和业界做法（N-34，2026-11-04）

调研，没有改项目。价格都是今天在页面上看到的，税在结账时另算。

## 结论

- **用户的感觉是对的，而且是可以量出来的：** 问题主要在 Tripo 预设走路片段本身，其次是我们的播放速度算错了。**绑骨简单不是主因。**
- **不用换掉 Tripo 模型和骨架。** 要换的是片段，再加一层踩地逻辑。
- **推荐：** 先免费做一轮（下面第 4 节）。不够再花约 65 美元，买 Auto-Rig Pro Full 和一套现成狮子动作，重定向到我们的模型上。
- **第二选择：** 雇动画师按我们的骨架手 K，预计 270–800 美元。

## 1. 诊断

**方法：** 用 Python 读 `Art/Graybox/Ch4_CowardlyLion_Walk.anim`（这是文本文件），做正向运动学计算。再用 Blender 无头模式打开 `A_CowardlyLion_Walk.fbx`，逐帧取蒙皮后每只爪子的最低点。没有打开 Unity，没有改文件。

**换算系数约 2.15：** Blender 里模型高 0.85，游戏里 1.8 m。旧记录里"狮子缩到 0.83 m"也对得上。所以下面的米数是估算，比例关系不受影响。

**对照：** 算出的抬高量是 0.10 m，和 `StandOnWalk` 注释里记的"下沉 0.08–0.13 m"一致。

### 为什么像跛脚（片段本身的问题）

| 量 | 测到 | 正常的走路 |
|---|---|---|
| 一个循环 | 2.57 s 里有 3 个步态周期，每个 0.856 s | |
| 落地顺序 | 左后、左前、右后、右前（**顺序是对的**） | 同样的顺序（侧向序列） |
| 四次落地的间隔（帧） | **9、3、9、5** | 大致均匀，约 6.4、6.4、6.4、6.4 |
| 前爪前后移动距离 | **左 0.23 m，右 0.30 m**（差 30%） | 左右相同 |
| 后爪前后移动距离 | 约 0.50–0.52 m，**是前爪的两倍** | 前后腿速度必须相同，否则脚一定打滑 |
| 关节转动幅度（相对首帧） | 左后脚踝 62°，右后脚踝 22°；前腕左 78°，右 96° | 左右接近 |
| 身体 | Root 完全不动，Head 链完全不动，Spine 只有 5–6° | 肩、胯、头都随步伐起伏 |
| 爪子末端骨（`Limb_3` / `Limb_4`） | 0°，全程不屈 | 爪子贴平再翻起 |

"哒哒、哒、哒哒、哒"这种长短不匀的节奏，加上左右两侧不对称，就是跛脚的观感。

### 为什么爪子不在路上

1. **模型只按平均值抬高了一次。** `StandOnWalk` 取 8 个采样的最低点求平均。后爪因此比前爪低，结果如下：

| 爪子 | 最低 | 平均（含抬腿） | 最高 |
|---|---|---|---|
| 左前 | +3.0 cm | +7.5 cm | +10.9 cm |
| 右前 | +2.5 cm | +7.4 cm | +12.4 cm |
| 左后 | −2.9 cm | +4.0 cm | +10.5 cm |
| 右后 | −3.0 cm | +3.1 cm | +10.0 cm |

   **前爪全程没有碰到地面**，后爪最低时陷进地面 3 cm。"站立"阶段爪子还会上下浮动 7–9 cm。

2. **播放速度和移动速度对不上。** `BeastGait` 假定 1 倍速对应 2.0 m/s，片段实际只有后爪 1.05 m/s、前爪 0.40–0.53 m/s。

| 狮子移动速度 | 播放倍率 | 后爪向后划的速度 | 前爪向后划的速度 |
|---|---|---|---|
| 1.75 m/s（多萝西走路 1.4 + 0.35） | 0.875 | 0.92 | 0.35–0.46 |
| 3.0 m/s（`m_WalkSpeed`） | 1.5 | 1.58 | 0.6–0.8 |
| 5.5 m/s（`m_RunSpeed`） | 1.6（封顶） | 1.68 | 0.64–0.85 |

   四只脚一直在路面上打滑，前爪滑得更厉害。

3. **游戏里没有任何踩地逻辑。** 没有 IK，没有脚锁定，也不随坡度调整身体。根节点沿 NavMesh 走，脚完全不知道路在哪。

**步幅也太小（推断）：** 每个周期只走约 0.9 m，这对 1.8 m 高的狮子是小碎步。只改倍率，1.75 m/s 时会变成快速倒腿。所以这个片段修不好，需要新片段。跑步更需要单独的片段，现在没有 Run，也没有 Idle。

**骨架：** 前腿挂在 `Head_1` 下面，命名别扭，但前腿、后腿、脊柱、尾巴的骨头都有，能播放好的片段。头部问题已在 N-15 绕开。

### 没能确认的

- **没有在游戏里看过实际效果**（按规矩不试玩）。第 3 节的速度来自配置和代码，实际走路多快没有实测。
- **落地时刻是估的：** 取爪子前后位置的极值，误差约 ±1 帧。间隔 9、3、9、5 的趋势稳定，具体数字别当精确值。
- **路面误差未查：** 黄砖路砖面和 NavMesh 之间可能还有几厘米。
- **关节幅度只看了相对首帧：** 左右差异可能有一部分来自首帧姿势不同。爪子的数据不受这一点影响。
- **卡利达没有测**。它用的是同一套流程和同一个 `BeastGait`，很可能有同样的问题。

## 2. 业界怎么做

- **一个主要角色的四足动作，常规做法是：** 给模型做带控制器的正规绑定，由动画师手 K 或用动捕，再按走路周期调整，最后在运行时用脚步 IK 贴地并锁脚。这一条主要是我的行业认知，**没有找到大厂公开文章直接证实**。
- **动捕：** 有用真狗动捕数据的研究（[狗动捕研究报道](https://techxplore.com/news/2021-11-deep-method-automatically-dog-animations.html)）。"狗的动捕重定向到大猫"，**没有找到第一手案例**。动捕真狮子不现实。
- **小团队：** 《The Flame in the Flood》有 [GDC 演讲](https://gdcvault.com/play/1023209/Animating-Quadruped-Characters-in-The)，讲四足动画制作和状态混合。页面没有说是否手 K。
- **步态标准：** 走路用侧向序列，同侧后腿到前腿相差约 25% 周期，触地比约 0.65（搜索摘要里的说法，[这篇](https://pmc.ncbi.nlm.nih.gov/articles/PMC6012707)可能是来源之一，**原文打不开，没有核对**）。这是一般四足动物的参考值，**狮子的具体数值没有拿到**，验收时只当目标区间用。
- **Motion Matching：** 需要大量连续动作数据和较高的运行开销，我们只有一只主要的四足角色，不划算（我的判断）。

## 3. 方案对比

"能否用"一列，除非写明，都没有实际试过。

| 做法 | 价钱 | 能否用在我们的模型上 | 工作量 | 风险 | 来源 |
|---|---|---|---|---|---|
| **A. Claude 重 K + 脚锁定**：Blender 脚本按 IK 算脚步轨迹，烘焙到现有骨架；游戏里加自写 IK | 0 | 能，骨架不变，代码不用改骨骼名 | 1–2 天 | 脚能踩实，但"生命感"可能不足 | 本地 |
| **B. Protofactor Lion & Lioness + ARP Remap** | 14.99 + 50 美元 | 动作按理可以用 Remap 转到我们的骨架上，**未试** | 1–2 天 | 动作清单和质量没看到；比例不同，脚要再修 | [Asset Store](https://marketplace.unity.com/packages/3d/characters/animals/mammals/lion-lioness-6688) |
| **C. Animalia Lion 包**（gim.studio）+ ARP Remap | €230 + 50 美元 | 同 B，**未试** | 2–3 天 | 贵；页面只列到 Unity 2021.3；"274 个动作"只在搜索摘要里见到 | [Asset Store](https://assetstore.unity.com/packages/3d/characters/animals/animalia-lion-pack-158678) |
| **D. 雇动画师手 K** Idle / Walk / Run | 约 270–800 美元（见下） | 能，直接按我们的模型做 | 用户沟通；工期未知 | 质量看人；要写清楚验收标准 | [Contra 报价](https://contra.com/s/sl3OUO7U-gameplay-cycle-animation)、[Spine 论坛报价](https://ru.esotericsoftware.com/forum/d/2152) |
| **E. Auto-Rig Pro 重新绑定**（狗预设，Multi-Ped，3 Bones Leg） | Full 50 美元，Lite 25 美元 | 能。兼容 Blender 2.93–5.2，可导出到 Unity。但骨骼名全变，`BeastLeapPose`、`HeadBone` 和停步相位都要跟着改 | 1 天 + 改代码 | **本身不产生动作**，只有手 K 时才有价值 | [Superhive](https://superhivemarket.com/products/auto-rig-pro)、[文档](https://www.lucky3d.fr/auto-rig-pro/doc/auto_rig.html) |
| **F. Cascadeur**（物理辅助） | Pro $42/月（年付）或 $63/月。同页 FAQ 写的是 $49/月、$396/年，**价格页自相矛盾** | 四足自动摆姿势只有 Pro 有；免费版不能导出 FBX | 要人在界面里操作 | [四足是 alpha，主要针对猫狗](https://www.cgchannel.com/2025/11/nekki-releases-cascadeur-2025-3/)；Claude 很难代劳 | [价格](https://cascadeur.com/plans)、[发布说明](https://cascadeur.com/blog/view/cascadeur-2025-3-new-inbetweening-quadrupeds) |
| **G. Tripo 其他四足预设** | 每个动作 ¥0.70 | 能 | 很小 | 现在的走路就来自这里。[16 个通用预设](https://developers.tripo3d.com/en/models/animation)，清单未列出；可以当占位，不解决质量 | Tripo 文档 |
| **H. Truebones Zoo** | [$40](https://truebones.gumroad.com/l/grtfu) 或 $100，页面说法不一 | FBX / BVH，可重定向 | 1–2 天 | **没能确认里面有狮子**；页面打不全；老产品质量未知 | [Gumroad](https://truebones.gumroad.com/l/skZMC) |
| **I. Final IK**（`GrounderQuadruped`） | €82.80 | 需要指定骨盆和前腿的共同父骨（`Head_1`）。[文档](http://www.root-motion.com/finalikdox/html/page9.html)有此组件；商店页列出 Unity 6 兼容 | 半天 | 只贴地，不修片段；是否支持 Web 未查 | [Asset Store](https://assetstore.unity.com/packages/tools/animation/final-ik-14290) |
| **J. Legs Animator**（FImpossible） | €40.47 | [开发者说任何骨架都能用，并有"滑步脚锁定"](https://discussions.unity.com/t/released-legs-animator-multi-purpose-ik-system-for-any-kind-of-3d-character/924361) | 半天 | 只修脚不修节奏；商店页只列到 2022.3，**Unity 6 未确认** | [Asset Store](https://assetstore.unity.com/packages/tools/animation/legs-animator-154245) |
| **K. Malbers Animal Controller** | €45.99 | 是行为控制器，[评论说不提供动作](https://assetstore.unity.com/packages/tools/animation/animal-controller-malbers-character-controller-148877/reviews) | 大 | 要接管移动，和我们的剧情、跟随冲突。**没有找到 Malbers 的狮子包** | [Asset Store](https://assetstore.unity.com/packages/tools/animation/animal-controller-malbers-character-controller-148877) |
| **L. 视频转动作** | 未知 | 只找到研究项目（[MoCapAnything](https://animotionlab.github.io/MoCapAnything) 等），没有找到支持动物的商业工具 | 大 | 不是产品 | 同左 |

**其他几项：**

- **Unity Animation Rigging（免费）：** [Two Bone IK](https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.3/manual/constraints/TwoBoneIKConstraint.html) 够用，但对 Generic 骨架和 Web 构建的支持都没查到明确说法。项目现在没有安装这个包。我们已经在 `LateUpdate` 里写骨骼，**自写两骨 IK 更省事，也没有 Web 兼容的疑问**。
- **Rigify：** Blender 文档打不开，这次没有确认。不影响推荐。
- **AccuRIG：** 官方页读不出内容，这次没有确认是否支持四足。不影响推荐。
- **现成狮子模型，页面没能打开或内容不全，都没有列入表格：** [CGTrader 写实狮子](https://www.cgtrader.com/3d-models/animal/mammal/lion-realistic-character-with-motion)（打不开）、[African Lion Family Bundle](https://assetstore.unity.com/packages/slug/26917)（€50.60，最后更新 2018 年）。[Lion Animation Set](https://assetstore.unity.com/packages/3d/animations/lion-animation-set-313215) 已下架。
- **能不能套到我们的模型上：** 商店的狮子包都是模型和动作一起卖。片段绑定在它们自己的骨架上，Unity 里的 Generic 片段不会自动转到别的骨架。要用就得在 Blender 里重定向，再导出，这正是 ARP Remap 的用途（[页面](https://superhivemarket.com/products/auto-rig-pro)说支持自定义骨架和不同骨骼名）。

**雇人的价格依据：**

- [Contra 上一位动画师](https://contra.com/s/sl3OUO7U-gameplay-cycle-animation)：Idle $30，Walk / Run 各 $90–120，三件打包 $270。用对方给的绑定，**页面没说是否包括四足**。
- [Spine 论坛一家工作室](https://ru.esotericsoftware.com/forum/d/2152)：四足走路循环约 $98。**只在搜索摘要里看到**，帖子正文读不出，链接是否就是这一帖也没有核对，日期不明。
- Fiverr 上有 $30 一个循环、绑定 $50 的报价，只在搜索摘要里看到，**页面打不开**。Upwork 同样打不开。
- **270–800 美元是我的估算，不是报价。** 上限考虑了重新绑定、狮子的鬃毛和尾巴，以及修改。真实价格要问过才知道。

## 4. 不花钱，Claude 可以先做的

这些不管后面买不买都有用，脚步部分以后还能接到任何片段上。按规矩，`BeastGait` 和建场景的改动由总指挥批准。

1. **校正速度：** 1 倍速改成片段真实速度，`m_MaxRate` 同时调整，减少打滑。
2. **重做 Walk 和 Idle（方案 A）：** 保留现有骨架，脚本设定四只脚的轨迹，IK 解算后烘焙。按侧向序列、四次落地均匀、前后步幅一致、左右对称、爪子贴平。再加上肩胯起伏、脊柱和头部的小幅运动。步幅放大到能以 1.5–1.8 m/s 自然行走。
3. **运行时踩地：** 用射线找路面，给腿做两骨 IK，站立阶段锁住爪子，身体随坡度倾斜。
4. **数字验收，不靠感觉：** 固定时间采样，四次落地间隔各 25% ± 3%，站立时爪子打滑 < 2 cm、高度浮动 < 1.5 cm，左右步幅差 < 5%。

**预期：** 跛脚和浮空应该能解决。自然度没有把握，因为 Claude 没有动画师的手感。三版没有进步就停（项目规则），转到付费方案。

## 5. 推荐

### 推荐：先做第 4 节。用户看过仍不满意，再走 B（共约 65 美元）

**用户要做的（到第二步才需要）：**

1. 在 [Superhive](https://superhivemarket.com/products/auto-rig-pro) 登录并购买 **Auto-Rig Pro Full，$50**。Lite 没有 Remap 和导出，不要买。本机没有发现已安装（TEAM 记录也说之前决定先不买）。
2. 用 Unity 账号在 Asset Store 购买 **Lion & Lioness（Protofactor），$14.99**，选 Single Entity，并把它下载到本机。
3. 使用和改造的条款由用户自己看：商店页只写了 Standard Unity Asset Store EULA，**我没有判断把它的动作重定向到自己模型上是否合规**。

**Claude 之后要做的：** 解包取出 FBX，先看走路、跑步和待机的质量和骨架；用 Remap 转到我们的骨架上，加上第 4 节的踩地逻辑，再按同样的标准验收。

**买之前要知道的：** 这个包标注 Unity 6000.5.1、仅 URP，而我们用的是 6000.3.27f1。能否直接导入未知，但我们只需要里面的 FBX，应该绕得过去（未验证）。商店页的描述读不出来，**我没看到动作清单**。"37 根骨头"只在搜索摘要里见过。

### 第二选择：雇动画师（D）

如果 B 的动作不好看，或用户希望这只狮子是一个有性格的主要角色，就走这条。这也是最接近业界常规的做法。

**用户要做的：** 注册 Upwork 或 Fiverr 等平台，挑选有四足作品的人，再询价、付款。

**Claude 可以准备：** 模型、骨架和英文需求单（侧向序列走路、Idle、Run、原地动画、不带缩放曲线、FBX），加上第 4 节的数字验收标准。如果动画师要求重新绑定，再加上 ARP。可以顺便约一个跪下和吼叫的动作，但报价会上升。

### 不建议现在买

Final IK、Legs Animator、Malbers、Cascadeur。前两个只修脚不修片段，自写 IK 可以先顶上。Malbers 不提供狮子动作。Cascadeur 要有人操作，四足还是 alpha。
