# 翡翠音量滑条素材 ART-099–101

2026-10-26交接；内置image_gen生成，具体模型版本未提供。

|用途|文件|实际尺寸|检查|
|---|---|---|---|
|翡翠填充原图|ART-099_slider_emerald_track_v1.png|2172×724|ARGB，角alpha=0，中心254|
|银色圆形拖动钮|ART-100_slider_silver_handle_v1.png|1254×1254|ARGB，角alpha=0，中心252|
|空心金边轨道（建议）|ART-101_slider_hollow_gold_track_v1.png|2172×724|ARGB，角和中心alpha均0|
|空心金边第二次清理尝试|ART-101_slider_hollow_gold_track_v2.png|2172×724|中心alpha=0；未显著改善轮廓，不优先|

## 接入建议

用户要求：50%时左侧翡翠，右侧空心，圆钮正中。

1. 翡翠轨道与空心金边用同尺寸同位置RectTransform；素材包含上下透明留白，实际显示/裁切区域要按可见轨道确定，不以整张画布作为滑动高度。
2. 绿色填充按数值从左向右矩形遮罩裁切，不压缩整张图片。空心金边固定完整覆盖在最上层，避免显示内部切口。
3. 为避免填充自带的右端金边在100%以内露出来，翡翠层应限制在外框内侧的胶囊遮罩内，或由Claude从099提取无金边内芯；不要直接把带金边整张图作为裸露的进度填充。
4. 圆钮的中心与填充截断位置共用同一个归一化数值，0/50/100%检查左右端点和中点。拖动热区可大于可见小圆钮。轨道两端均有透明边距，要使用实际轨道端点而非整张图边缘。
5. 099和101请求同轮廓编辑、画布尺寸相同，但未证明像素级重合，Claude接入时需微调并在浅深两色背景检查边缘。

透明检查：101 v1预览出现红色边缘；取像素检查，17429个红色边缘像素alpha>0但最大仅4/255，属于极低alpha残色，非实心红框。未声称完全无色边，游戏缩放与压缩后仍需检查。v2没有明显改善，不优先替代v1。

没有修改Unity、绑定音量或声称功能已实现；本次交付图片与接入说明。

## 提示词099

Use case: stylized-concept. A single UI slider TRACK ONLY as a game interface sprite, matching emerald-green faceted gemstone and fine gold edging of an elegant vintage fantasy storybook menu. An exceptionally slender long HORIZONTAL straight emerald rail with smoothly rounded semicircular ends, uniform vertical thickness and a straight centerline. Ratio of the actual rail about 12:1. Deep rich emerald green inner stone surface, a few restrained elongated geometric jade facets within the stone, subtle soft pale-green inner edge light, delicate warm gold metallic rim around the entire rail, modest shallow bevel, premium carved jewelry craftsmanship. Front-facing orthographic view, symmetric left/right, neutral even illumination, no perspective tilt. The green channel must remain visually continuous along the entire length; no knobs, notches, ticks, numerical markings, letters, symbols, embellishment ends or extra parts. This is a practical reusable audio slider background sprite, no predetermined current value or colored segments. Exactly ONE single track. TRUE transparent RGBA background, no solid backdrop or checkerboard, no external glow haze or cast shadow. Full track completely inside image with generous transparent margins. Wide landscape canvas, rail centered vertically and horizontally. NO text. No circle or handle. Not an illustration of a whole settings screen.

## 提示词100

Use case: stylized-concept. A single circular volume-slider HANDLE ONLY, a tiny premium jeweled game UI control for an emerald-green storybook menu. Perfectly ROUND silhouette, front-facing orthographic, centered, no perspective tilt. A polished silver circular bezel encloses a softly faceted very pale jade-white translucent gemstone, bright pearlescent silver with restrained mint-green inner reflections, a clearly visible dark silver inner ring for definition. Outer silver rim has a delicate narrow warm gold accent line to harmonize with an emerald rail. Gentle dimensional bevel and a modest integrated highlight, beautiful jewel material, calm elegant vintage fantasy craftsmanship, simple readable forms at small size. The light silvery gem contrasts clearly against a deep emerald track. No ruby, no red, no pointed corners, no spikes, no ornate flourishes outside the circle, no icon, no text, no center hole, no slider rail. Exactly ONE round handle only. TRUE transparent RGBA background, transparent outside the circle, no solid backdrop or drawn checkerboard, no external cast shadow or glow cloud. Square PNG; circle occupies 78% of width, generous clean transparent margin. Designed as a separate UI sprite that can be dragged along a slider.

## 提示词101 v1

Edit the reference slider asset. Keep the EXACT canvas dimensions, exact position of rail, exact horizontal capsule silhouette, exact width and height, identical rounded end caps and same gold rim shape, bevel and lighting. Change ONLY the green emerald inner surface: remove the entire emerald filling and make all the interior space fully transparent alpha. The result must be ONE long slender empty capsule outline made only of the existing narrow polished gold rim. Both the INSIDE opening and all OUTSIDE background are genuinely fully transparent; no green, no black fill, no white fill, no checkerboard pattern, no tinted glass, no residual inner glowing green line. Preserve the delicate gold border and its metallic shading. This is the empty/background UI slider track which must overlay the original filled emerald track in perfect alignment. Do not add a handle, text, marks, symbols, decoration or external shadow. Output a transparent RGBA PNG, identical composition to reference.

## 101 v2修改

Keep canvas and gold capsule unchanged. Remove red/orange/green fringe and speckles, clean antialiased alpha edges. Only narrow polished gold outline remains, interior and exterior fully transparent, no added objects.

