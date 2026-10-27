# ART-132 / ART-133 生成记录

工具：内置 image_gen，具体模型版本未提供。仅供 Claude 审核，未进行 3D 建模。

## ART-132

v1（1774×887）：侧面均朝右，且有跨栏；仅保留。v2（2172×724）：侧面方向相反，背面无五官；按等分保存 front/left/back/right（各 543×724）。v2 比原需求 2048×1024 更宽；手完整，但鼻子略凸出，嘴像缝线，人物比例偏幼态，衣服补丁有视角差异，草较细，需审核。v2 实际提示词：

```text
Use case: stylized-concept. Create a new clean production character turnaround of ONE scarecrow for a 3D model. Landscape extra wide 3:1 composition with four equal vertical columns each a full body, plenty of clear empty space inside each column. From left to right precisely: 1 FRONT view looking straight at camera, 2 LEFT profile looking LEFT on the page, 3 BACK view showing only the back of head, hat and jacket, absolutely NO face, 4 RIGHT profile looking RIGHT on the page. Views 2 and 4 must point in OPPOSITE DIRECTIONS. The exact same figure in all four: friendly simple eyes, nose and smiling mouth painted on pale cloth sack stuffed with straw; no 3D carrot nose. Old soft askew blue pointed hat, worn faded blue buttoned coat and loose trousers, old boots with blue rolled tops; a little straw at collar, cuffs and boot tops. A-pose, arms angled downward, complete hands, feet fully visible, same scale and height; do not let any part of a figure extend across its column's edges. No rope belt, no black hat, no brown burlap face, no movie resemblance. Plain light gray studio background, even soft light; no text or dividers. Stylized 3D game art like a cozy hand-crafted animated storybook: soft rounded shapes, gentle volumetric light, painterly hand-textured surfaces, warm atmospheric haze, a miniature diorama feel, subtle watercolor softness in the sky, slightly exaggerated proportions. Simplified, readable forms and matte hand-painted textures rather than photographic detail; characters slightly stylized with a little larger heads and hands. Not photorealistic. No resemblance to the 1939 MGM film.
```

## ART-133

1536×1024，三个姿态完整。羽片较多，偏写实，不符合完全简化大色块要求；飞行姿态可供参考，建模前需简化并由 Claude 审核。实际提示词：

```text
Use case: stylized-concept. Production concept design sheet of the same friendly crow from a Munchkin cornfield in three separate poses side by side, full body with generous separation: left perched in true side view on one short corn stalk or fence branch, middle standing in front view head down pecking, right flying with both wings fully spread viewed from a high three-quarter angle so wing structure is clear. A plump round gentle cartoon crow: blue-black feathers in simple large clean color blocks, short strong dark beak, bright small round bead eyes, short fan tail. Simple readable shapes suitable for a low-poly 3D game model and simple wing-flap animation; no realistic feather detail. Light gray plain background, even soft light, no strong cast shadows, no text, no labels. Landscape 1536 x 1024 requested. Match a cozy stylized 3D animated storybook bird: soft rounded shapes, gentle volumetric light, painterly hand-textured surfaces, warm atmospheric haze, a miniature diorama feel, subtle watercolor softness in the sky, slightly exaggerated proportions. Simplified, readable forms and matte hand-painted textures rather than photographic detail. Not photorealistic. No resemblance to the 1939 MGM film.
```
