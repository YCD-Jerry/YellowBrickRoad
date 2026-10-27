# 芒奇金人 altB 对照稿 · 2026-10-27
用户要求本聊天也出人物，并反馈模型正反面都有脸。本轮使用内置 image_gen，共三张四视图，分别为白胡子老人、圆脸八字胡、原短胡子角色；每张拆四张，不覆盖其他聊天版本。
## 自查
三张第三栏均为纯背面，无眼、鼻、口、胡子或前腰扣；正面一张脸，两侧各一个侧脸。衣服、帽子、靴子保持原 ART-124 系列设计。没有检查或修改生成后的 3D 模型，因此不能宣称修好游戏里的双面脸。
四视图侧面手臂较贴身，未完全保持前后 A-pose 的展开角；指头和铃铛细节仍由建模审核。原图 1774x887，并非请求的2048x1024；拆图保持原像素，不靠插值冒充分辨率。
## 交给建模流程
整张四视图仅用于视觉对照。不要把四个人像排一排的整张图直接当单视角输入。采用多视图模式时，应逐张选择对应 front / left / back / right 文件并核对视角顺序；单图模式先用 front，背面另作约束参考。上述双面脸成因仅是假设，须核对实际输入设置与输出模型。
## 提示词规格
Production character turnaround, same ONE character from front / left profile / pure rear / right profile, consistent outfit and scale, blue bell hat and tunic, brown belt and boots with blue cuffs, A-pose, orthographic, plain light-gray background, soft rounded matte storybook 3D style. CRITICAL rear has only hat back, hair/nape, rear tunic seam, belt without buckle and heels; NO face, eyes, nose, mouth or beard. Elder: full white beard, white eyebrows, round elderly face. Moustache: plump round face, curled brown moustache, clean-shaven chin. Original: short brown beard, slim-average build.
