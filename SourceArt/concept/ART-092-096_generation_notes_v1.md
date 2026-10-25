# ART-092–096 菜单字图交接

2026-10-25；内置image_gen；具体模型版本未提供。参考ART-091，四张均翡翠切面绿字和细金边，独立PNG，无按钮底板。用户已将英文开始文字指定为Start。

| 编号 | 文字 | 文件 | 实际像素 | 状态 |
|---|---|---|---|---|
|092|开始旅程|ART-092_button_start_zh_v1.png|2172×724|已完成|
|093|设置|ART-093_button_settings_zh_v1.png|1774×887|已完成|
|094|THE WIZARD / OF OZ|尚无文件|—|生成被系统拦截两次|
|095|Start|ART-095_button_start_en_v1.png|1931×814|已完成|
|096|Settings|ART-096_button_settings_en_v1.png|2172×724|已完成|

四张完成文件均Format32bppArgb，四角alpha全部为0，确认有真实透明通道。视觉检查文字正确、未裁切；金色边缘有少量辉光，需实际UI缩小检查。保持等比缩放，中文设置与其他图片画布比例不同，请按可见文字高度和实际布局配置尺寸，不要直接用相同宽高拉伸。点击和语言切换由Claude接入，未修改Unity。

英文标题两次输出阶段返回moderation_blocked / other，包括原创简洁提示的重试；未产生可保存图片，不能当作已完成。没有自动改用API付费路径或其他生成器。

## 提示词

### 092

Create a NEW independent transparent PNG lettering asset using the attached image ONLY as a typography/material style reference. Exact text: "开始旅程". Layout: all FOUR Chinese characters on ONE horizontal line, correct simplified Chinese strokes. Match reference's rich emerald-green faceted jewel lettering, narrow polished gold outline and early twentieth-century American theatrical fantasy / Art Deco flared serif details translated naturally into Chinese strokes. Original ornate lettering but prioritize small menu-button legibility: restrained flourishes, distinct characters with enough spacing, shallower bevels. ONLY the requested text, no other text, no frame, no button panel, no symbols, no shadows or colored haze outside letter edges. True transparent RGBA background including counters, never a black rectangle or checkerboard. Wide landscape canvas with lettering centered occupying 85% width, 10% clear transparent margin, no cropping. Preserve emerald color and refined gold edge across the whole series.

### 093

Create a NEW independent transparent PNG typography asset. Attached image is ONLY a style reference: match rich emerald-green faceted gem lettering, fine polished gold borders, vintage early 20th century American theatrical fantasy display serif design with flared pointed terminals. Elegant, magical, coherent with the reference. Prioritize readable letter forms at menu size, restrained flourishes. ONLY the requested text, no additional words, decorations, panels, frames, symbols or scenery. Genuine transparent alpha background, transparent counters, clean edges, no opaque black/white background or checkerboard. Center all lettering fully inside the canvas with clear transparent margins. No cropping. No cast-shadow clouds outside letters. Exact text: "设置". TWO correct Simplified Chinese characters on ONE horizontal line. Apply theatrical serif detailing naturally to the Chinese strokes, keep recognizable correct character structure. Landscape canvas.

### 094

Create an original typographic game title graphic with exact English text "THE WIZARD" on the first line and "OF OZ" on the second line. Centered balanced composition. Emerald green sculpted letter faces with subtle jewel facets and fine golden edges. Elegant vintage decorative serif lettering, flared terminals and readable generous spacing, a refined storybook feeling. Only these four words, no symbols, no scenery, no frame or backdrop. True transparent RGBA background with clear transparent margins and transparent holes in letters. Entire title fully inside the canvas. Square PNG.

### 095

Create a NEW independent transparent PNG typography asset. Attached image is ONLY a style reference: match rich emerald-green faceted gem lettering, fine polished gold borders, vintage early 20th century American theatrical fantasy display serif design with flared pointed terminals. Elegant, magical, coherent with the reference. Prioritize readable letter forms at menu size, restrained flourishes. ONLY the requested text, no additional words, decorations, panels, frames, symbols or scenery. Genuine transparent alpha background, transparent counters, clean edges, no opaque black/white background or checkerboard. Center all lettering fully inside the canvas with clear transparent margins. No cropping. No cast-shadow clouds outside letters. Exact text: "Start". Single English word, capital S and lowercase tart. ONE horizontal line, wide canvas. Correct readable spelling, ornate serif forms matching the reference but restrained enough for a menu label. No additional words.

### 096

Create a NEW independent transparent PNG typography asset. Attached image is ONLY a style reference: match rich emerald-green faceted gem lettering, fine polished gold borders, vintage early 20th century American theatrical fantasy display serif design with flared pointed terminals. Elegant, magical, coherent with the reference. Prioritize readable letter forms at menu size, restrained flourishes. ONLY the requested text, no additional words, decorations, panels, frames, symbols or scenery. Genuine transparent alpha background, transparent counters, clean edges, no opaque black/white background or checkerboard. Center all lettering fully inside the canvas with clear transparent margins. No cropping. No cast-shadow clouds outside letters. Exact text: "Settings". Single English word, capital S followed by lowercase ettings. ONE horizontal line on a wide canvas. Keep correct clearly readable spelling and consistent baseline, comparable visual stroke weight to Start. Only this word.

