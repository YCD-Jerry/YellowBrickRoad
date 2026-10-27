# 用户追加：参考主菜单稻草人与玉米植株四视图

2026-10-27，内置 image_gen，未提供具体模型版本。图片尚未送 3D 建模或经 Claude 审核。

## 稻草人

参考 `D:\GameDev\YellowBrickRoad\SourceArt\concept\ART-090_ui_title_yellow_brick_road_v2.png` 主菜单背影。输出 `ART-132_scarecrow_turnaround_v3.png`（2172×724），等分 _front/_left/_back/_right（543×724）。正、侧、背、侧方向正确，背面没有脸，帽、蓝衣、腰绳等参照背影，正面是根据背影推测；补丁跨视图位置仍有差异，生成了立体鼻子而不是绘制的鼻子，脸略幼态。腰绳依据用户指定的主界面参考，和旧需求无腰绳有冲突，供用户和 Claude 审核。

实际提示词：

```text
Use case: stylized-concept. The supplied image is the primary CHARACTER DESIGN reference, not the background. Extract and faithfully reconstruct the scarecrow walking between the lion and Dorothy in the image. Make a production four-view model sheet of THAT SAME scarecrow: full body in four evenly separated columns, front, true left profile looking left, back, true right profile looking right. Use a very wide 3:1 canvas; each view fully in its own column with safe spacing, matched scale, neutral symmetrical A-pose, arms down about 45 degrees, hands complete, feet visible. Back view must accurately match the character's back in the reference: the same old broad asymmetrical drooping blue pointed hat with narrow straw-colored band, same shoulder-length wisps of golden straw, same fitted weathered faded deep-blue long-sleeved patched jacket, same slim faded dark blue patched trousers, same warm brown boots, subtle straw at collar and wrists. Match the reference's taller slender adult proportions and rustic storybook realism; do not make it a round baby-like chibi. Preserve the visible rope around his waist if shown in the reference. For the unseen front, infer a gentle friendly painted face on a pale cloth sack, with painted flat eyes, nose and mouth; no 3D carrot nose; never put facial features on back. Keep clothing, hat, straw and proportions consistent between views. Plain light-gray studio background, soft even light, minimal shadows, no extra scenery, no text, no labels, no dividers. Stylized hand-painted 3D storybook game character, consistent with reference, not a reproduction of any film design.
```

## 玉米

按第二章玉米地用途理解为带玉米穗的完整植株：`USER_corn_stalk_turnaround_v1.png`（1774×887），按 x=0/480/850/1350/1774 拆四视图，避免按等分裁断叶尖；分图宽度不同、未缩放。图中叶片、果穗和轮廓有跨视角差异，不是严格工程投影，建模前请核对；植株根部为切断茎基，未绘土壤与根系。

实际提示词：

```text
Use case: stylized-concept. Production 3D game asset turnaround: ONE same entire living corn plant, with a single upright green stalk, several long green slightly curved corn leaves, top tassel and one clearly identifiable mature ear of corn growing on the stalk, mostly wrapped in a green husk with a small hint of yellow kernels visible. Four separate orthographic views of the SAME identical plant, left to right front, left profile, back, right profile, each shown at same scale and height on the same baseline; rotate plant 90 degrees between views and keep consistent exact leaf/ear arrangement in 3D. Every view fully in frame from bottom cut of stem to tassel, no cropping or overlap; enough space between columns. Very wide landscape canvas, four equal columns. Plant alone: no pot, no soil, no landscape, no roots, no characters, no multiple stalks, no text or labels, no dividers. Simplified readable shapes appropriate for low-poly game modeling, matte hand-painted surfaces, not detailed realistic vegetation. Soft cozy 3D storybook diorama style, consistent with The Wizard of Oz gentle countryside game, plain light gray background, soft even studio lighting, minimal shadow.
```
