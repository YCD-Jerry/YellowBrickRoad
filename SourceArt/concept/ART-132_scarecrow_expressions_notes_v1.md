# 稻草人表情设定

参考 ART-132_scarecrow_turnaround_v3.png 正面，内置 image_gen（具体模型未提供），生成 1536×1024 六格表情概念。依次为微笑、开心、疑惑/惊讶、担忧、难过、思考；担忧与难过较接近，鼻子仍为立体造型。每格人物只是视觉参考，不是可直接用于游戏的透明面部贴图；各格尺寸和细节有轻微差异，须审核及实现。

实际提示词：

```text
Use case: stylized-concept. Character expression reference sheet for the SAME single scarecrow shown in supplied model sheet; use the first/front view as the exact character reference. Create six large FRONT-FACING close-up portraits of that same head arranged in a clean 3-column by 2-row grid, each separated with generous breathing room, entire hat and head fully visible in each cell. Identical head proportions, pale cloth sack material and seams, blue drooping pointed hat with straw-colored band, golden straw hair, small nose shape and colors across all six, same soft storybook 3D hand-painted look. Only facial expression changes: neutral gentle smile, cheerful delighted smile, curious puzzled look, worried anxious look, sad sympathetic look, quietly thoughtful expression. Eyes and mouth are simple painted shapes on cloth; no realistic eyes or teeth, no added facial hair, no new accessories, no characters or hands, no labels, no words, no dividers. Expressions readable but subtle and kind, never frightening. Uniform light gray background, consistent soft even light, orthographic front view, consistent scale and framing across six portraits. This is one character showing six emotions, not six different character designs.
```
