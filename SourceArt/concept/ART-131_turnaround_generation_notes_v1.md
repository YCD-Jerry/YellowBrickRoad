# ART-131 小鸟建模四视图

## 基础提示词

```text
Use case: stylized-concept. Production asset for AI 3D reconstruction: ONE identical small round Oz songbird in four orthographic turnaround views. Wide 2:1 canvas, four equal-width columns, left to right FRONT, LEFT PROFILE (beak points left), BACK, RIGHT PROFILE (beak points right). No text or labels or dividers. Exactly one whole bird in each column, all same scale, same anatomy, same neutral standing pose, feet at same baseline, generous separation, fully in frame. Plump rounded body, round head smoothly joined to body, tiny short pointed warm ochre beak, two friendly dark eyes, two folded wings shaped as simple sculpted lobes, short fan-shaped tail, two short slender ochre legs each with three forward toes and one backward toe. Wings folded identically in all views; no branch, no perch, no props, no accessories. Back view shows only nape, back of head, symmetrical folded wings and tail: NO face, NO eyes, NO beak on the rear. Strict true side profiles, not three-quarter views. Body occupies 80 percent of image height with safe margin. Flat pale gray background, soft even studio lighting, no cast shadows, no atmosphere obscuring silhouettes. COLOR_SPEC. Stylized 3D game art like a cozy hand-crafted animated storybook: soft rounded shapes, gentle volumetric light, painterly hand-textured surfaces, warm atmospheric haze, a miniature diorama feel, subtle watercolor softness in the sky, slightly exaggerated proportions. Simplified, readable forms and matte hand-painted textures rather than photographic detail; characters slightly stylized with a little larger heads and hands. Not photorealistic. No resemblance to the 1939 MGM film. For this model sheet use the plain studio background specified above. Large simple color blocks, no individual realistic feather strands.
```

COLOR_SPEC 红橙：Scarlet red head, back, wings and tail; warm orange face cheeks, throat and breast, orange patch confined to front and sides, scarlet back.

改色提示：保持原图的形体、四个视角、位置、比例和背景。黄绿版将红色改金黄、翅膀及尾巴改叶绿、橙色胸面改柔和金黄；蓝白版将红色改宝蓝、橙色胸面改象牙白。喙足保持赭黄，眼睛保持深色，后脑无五官。无文字及其他物体。

工具：内置 image_gen，红橙原图生成，黄绿和蓝白以原图为参考仅改配色。三张实际尺寸均1774×887，RGB浅灰底。

用户最新要求替代原任务的树枝侧面配色设定图：三种配色各出正面、左轮廓（嘴朝画面左）、背面、右轮廓（嘴朝画面右），翅膀收拢，无树枝。每色四张独立分图，用于AI多视图输入。为避免截断嘴或尾，分界为x=0/400/898/1255/1774，未机械均分，不缩放形体。

自查：三种配色齐全，身体完整，背面无眼睛无嘴；参考改色保持轮廓。局限：生成图不是精确工程投影；脚趾和羽毛细节仍需建模审核，略有接触阴影，细羽纹比低多边形目标丰富。四视图整张用作对照，多视图建模应分别上传对应分图并核对左右定义；单图模式建议先用front。未生成或验证3D模型。

输出：
- D:\GameDev\YellowBrickRoad\SourceArt\concept\ART-131_songbird_red_orange_turnaround_v1.png
- D:\GameDev\YellowBrickRoad\SourceArt\concept\ART-131_songbird_yellow_green_turnaround_v1.png
- D:\GameDev\YellowBrickRoad\SourceArt\concept\ART-131_songbird_blue_white_turnaround_v1.png
