# AUD-001 · 序章音乐与音效制作清单

日期：2026-10-25  
依据：`text/ch0_strings.md` 的七步流程摘要与已确认的序章画面。  
交付范围：制作需求和英文生成提示词；本文件不是已生成的音频资产。所有时长是制作建议，最终触发点以游戏事件为准。

## 整体方向

像一本缓缓翻开的绘本：声音少、轻、留白多。堪萨斯的安静要有空气感；龙卷风有力量，但不靠尖叫、爆炸或惊吓峰值制造紧张。进入屋内后，让风隔在墙外，最后像摇篮一样安稳。

音乐只写原创器乐，不用《Over the Rainbow》或任何1939年电影音乐、歌曲片段或可辨识旋律。不要求生成工具模仿任何具体作曲家。提示词中的“original”是制作要求，实际素材仍须经过听审、来源记录和旋律检查。

## 按流程安排声音

| 流程 | 音乐 | 环境与重点音效 | 过渡方式 |
|---|---|---|---|
| 开场三页旁白 | MUS-01 | 极轻AMB-01、UI-01 | 旁白三页共用一段循环，不因阅读速度重启音乐。 |
| 户外玩捡树枝两次 | MUS-02 | AMB-01；SFX-01、03～07；SFX-25对应两次颜色显露 | 音乐柔和交叉淡入；笑声如果以后配音，为笑声和色彩提示音留空间。 |
| 南北风起，叔婶去照看牲口/地窖，托托躲床底 | MUS-03 | AMB-02逐渐叠到AMB-01；SFX-08、09、11～13 | 两个方向的风声分开做轻微声像运动；强度随事件控制，不依赖固定计时。 |
| 入屋、抱出托托、走向中央 | MUS-03 | 室内视角风声降低高频；SFX-02、09、10、15 | 同一位置的门和木头保持音色一致。 |
| 房屋旋转升空过场 | MUS-04 | AMB-03；SFX-16 | 过场长短由实现决定；最后用柔和尾音接到室内，不硬切。 |
| 空中旁白、托托掉向洞口、救回并关门 | MUS-05 | AMB-04；SFX-08、12～14、17～21 | 关键动作只触发一次；救援成功后减弱音乐脉冲和风声，保持连续气氛。 |
| 躺床、结尾旁白、黑暗中落地、序章完 | MUS-06 | AMB-04逐弱；SFX-22、23；黑屏后SFX-24一次 | 落地前留一小段安静，闷响后自然衰减。不要叠加新的大和弦或惊吓音。 |

## 音乐

以下每条生成独立文件。MUS-01、02、06可共享一个很短的原创动机；如果工具无法保持一致，先选定主旋律再做变体，不混用互不相关的曲子。MUS-03、05若能分轨，交付轻柔底层与紧张脉冲两层，方便救援后只撤掉脉冲。

| 编号 | 用途 | 建议时长 | 循环 | 情绪 | 乐器 | 可直接使用的英文提示词 |
|---|---|---|---|---|---|---|
| MUS-01 | 开场三页旁白 | 45–60 秒 | 是 | 安静、辽阔，灰色里有一点温暖 | 毡音钢琴、柔和中提琴长音、极轻气息音色 | Original instrumental score for a gentle hand-painted storybook game, a lonely flat prairie and a small home. Sparse felt piano, soft viola and breathy sustained tones, 60 BPM, restrained warm-gray mood. Seamless loop, no dramatic intro or final cadence, no vocals, no recognizable borrowed melody. |
| MUS-02 | 堪萨斯与托托玩两次捡树枝 | 60–90 秒 | 是 | 轻快一点，亲近而克制 | 同一钢琴动机、轻拨弦、少量木质敲击 | Original intimate instrumental music for a child playing fetch with her small dog in a faded prairie. Felt piano motif, gentle plucked strings and tiny wooden taps, 76 BPM, warm and curious, spacious and understated. Seamless loop with no final cadence, no vocals, no sound effects, no borrowed melody. |
| MUS-03 | 起风、寻找托托、赶往地窖 | 45–60 秒 | 是；强弱交给游戏控制 | 不安逐渐靠近，不制造恐怖 | 低音弦乐、疏落钢琴、轻微脉冲 | Original instrumental tension bed for a gentle children's storybook cyclone scene. Soft low strings, widely spaced felt piano notes and a restrained pulse, 66 BPM. Concern without horror, no jump scares, no aggressive percussion, no fixed crescendo. Seamless loop, no vocals, no wind sound effects. |
| MUS-04 | 屋子旋转、离地升空过场 | 12–18 秒，按实际过场长度调整 | 否 | 从不安转为惊奇 | 弦乐缓升、稀疏钢琴上行、轻柔泛音 | Original short instrumental transition for a little farmhouse slowly rising into a cyclone's calm eye, like a balloon. Begin with restrained unease and open into gentle wonder through soft rising strings, sparse piano and delicate harmonics. Approximately 15 seconds, soft tail, no explosive climax, no vocals, no sound effects. |
| MUS-05 | 空中屋内、救托托 | 60–90 秒 | 是 | 梦境般悬浮，留一点悬念 | 柔和弦乐持续音、稀疏钟琴、钢琴 | Original floating instrumental underscore for a small room rocking inside a storm. Soft sustained strings, sparse felt piano and a few muted celesta notes, 58 BPM. Dreamy and protective with a hint of concern. Seamless loop, no strong melody or fixed climax, no vocals, no storm sound effects. |
| MUS-06 | 躺床、结尾两页旁白、睡着 | 45–75 秒 | 是；最后由游戏淡出 | 像摇篮一样安全、温柔 | MUS-01 的简化动机、毡音钢琴、柔弦 | Original quiet instrumental lullaby-like underscore for a girl and her small dog falling asleep in a gently rocking house. Minimal felt piano and soft strings, 56 BPM, intimate and reassuring. Seamless loop, no final cadence until faded out, no vocals, no quoted song or familiar melody. |

## 环境与音效

同一编号的变体保持相近音量与距离感。表中“否”表示一次性触发，不能把每个脚步文件自身设为循环；脚步由行走步点驱动。开关门需分别交付两个动作，SFX-11的提示词生成开门版，关门版把 opening 改为 closing，并避免重摔。

| 编号 | 声音 | 触发时机 | 建议时长与变体 | 循环 | 可直接使用的英文提示词 |
|---|---|---|---|---|---|
| AMB-01 | 草原微风 | 户外自由活动持续 | 45–60秒 | 是 | Very soft dry prairie breeze through sparse short grass, open flat landscape, distant spacious air. Seamless ambient loop, no birds, insects, trees, voices, music or strong gusts. |
| AMB-02 | 起风层 | 叔叔说龙卷风要来后渐入 | 30–45秒 | 是 | Dry open-prairie wind strengthening in low broad gusts, sparse grass rustle and a little airborne dust, restrained and natural. Seamless loop, no trees, rain, thunder, voices or music. |
| AMB-03 | 室外龙卷风层 | 升空前后，室外镜头 | 30–45秒 | 是 | Broad swirling cyclone wind heard outdoors, low airy rumble and moving dust, powerful but not frightening or shrill. Seamless loop, no impacts, thunder, screams, voices or music. |
| AMB-04 | 室内风暴层 | 空中屋内持续 | 30–45秒 | 是 | Storm wind heard through the walls of a small wooden room, distant muffled air and soft low rumble, protected interior perspective. Seamless loop, no voices, music, impacts or sudden peaks. |
| AMB-05 | 云里的轻雨 | 空中屋内，压在 AMB-04 下面，只隐约听到（用户 2026-11-02） | 24秒 | 是 | 自制，不用外部录音：`gen_rain_loop.py` 用数字合成（高频雨声、细碎雨点、木屋顶上的低沉雨滴），不涉及版权 |
| SFX-01 | 草地脚步 | 多萝西户外每次落脚 | 0.2–0.5秒/个；6种 | 否 | One light child's boot footstep on dry prairie dirt with sparse brittle grass, soft close perspective, dry isolated recording, no ambience, voice or music. |
| SFX-02 | 木地板脚步 | 屋内每次落脚 | 0.2–0.5秒/个；6种 | 否 | One light boot footstep on old wooden floorboards, a small warm creak, soft and intimate, isolated dry sound, no reverb tail, ambience, voices or music. |
| SFX-03 | 捡起树枝 | F 捡起成功 | 0.2–0.4秒 | 否 | A hand gently lifting one short dry wooden stick from dusty grass, tiny scrape and soft rustle. Single isolated action, no voice, music or ambient wind. |
| SFX-04 | 扔树枝 | F 扔出成功 | 0.3–0.6秒 | 否 | One short wooden stick tossed through the air, brief gentle airy swish and a tiny sleeve rustle, no landing impact, voices, music or ambience. |
| SFX-05 | 树枝落地 | 树枝碰到地面时 | 0.3–0.7秒；3种 | 否 | A short dry wooden stick landing on firm dusty prairie soil with sparse grass, small woody tap and short soft bounce. No metallic ring, voice, music or background ambience. |
| SFX-06 | 托托奔跑 | 捡树枝时按步点触发 | 0.4–0.8秒/短步组；4种 | 否 | A small dog's quick light paw steps over dry dirt and sparse grass, playful short patter, close dry recording. No barking, panting, voice, music or ambient wind. |
| SFX-07 | 托托开心叫声 | 捡回树枝、回应多萝西 | 0.3–0.8秒；3种 | 否 | One or two happy barks from a small friendly dog, playful and natural, not yappy or harsh, close clean recording. No human speech, music or background sounds. |
| SFX-08 | 托托害怕叫声 | 风起、床下、活板门边 | 0.3–0.9秒；3种 | 否 | A small dog's brief worried bark, startled but not hurt, soft natural tone. One isolated vocalization, no yelps of pain, human speech, music or background noise. |
| SFX-09 | 床下窸窣 | 托托躲进床底、玩家接近 | 0.5–1.0秒；2种 | 否 | Small paws shuffling under a raised wooden bed with a soft brush of fur against wood and cloth, quiet close interior foley, no bark, voices or music. |
| SFX-10 | 抱出托托 | 按住 F 伸手动作完成 | 0.4–0.9秒 | 否 | Gentle cloth and soft fur rustle as a child carefully lifts a small dog, one quiet close movement, no bark, crying, voices or music. |
| SFX-11 | 小屋门开关 | 进入小屋；按实际门动作调用 | 0.6–1.3秒/动作；开关各1 | 否 | One old lightweight wooden farmhouse door slowly opening on worn hinges with a gentle creak. Separate clean action, no slam, voices, music or background ambience. |
| SFX-12 | 铁环提起 | 活板门开启前 | 0.2–0.5秒 | 否 | A small old iron ring handle lifted from a wooden hatch, one soft dull metal clink and hinge pivot, no bright bell ring, voices, music or ambience. |
| SFX-13 | 活板门打开 | 艾姆进入地窖、剧情门打开 | 0.7–1.5秒 | 否 | A square plank floor hatch pulled open on old hinges, low warm wooden creak and a soft end stop, close dry foley. No slam, voices, music or other objects. |
| SFX-14 | 活板门关闭 | 救回托托后关门 | 0.6–1.2秒 | 否 | A heavy square wooden floor hatch closing firmly but gently into a wooden frame, low padded wooden thud with a brief iron ring rattle, no sharp slam, voices or music. |
| SFX-15 | 屋子猛晃 | 走到中央、升空触发 | 1–2秒 | 否 | A small wooden room giving one strong shudder, floorboards flex and timber joints groan, muted close sound, surprising but not explosive, no crashing objects, voices or music. |
| SFX-16 | 房屋离地 | 升空镜头开始 | 2–4秒 | 否 | Old farmhouse timbers slowly creaking and straining as the entire small house lifts, deep restrained wood groans with a little loose-board rattle, no collapse, explosion, voice or music. |
| SFX-17 | 空中木屋轻响 | 空中间歇随机，稀疏触发 | 0.5–1.8秒；4种 | 否 | One soft wooden house creak, slow gentle rocking of old boards, warm and safe rather than spooky, isolated close foley, no voices, music or ambient wind. |
| SFX-18 | 椅子轻移 | 飘浮椅开始移动或轻触地板 | 0.4–0.8秒；2种 | 否 | One plain wooden chair making a tiny soft scrape and brief joint creak as it shifts on worn floorboards, quiet and close, no loud impact, voice, music or ambience. |
| SFX-19 | 木桶轻摆 | 桶悬浮摆动或轻触地板 | 0.3–0.8秒；2种 | 否 | A small wooden water bucket gently shifting, a dull wooden tap, faint iron band tick and rope handle rub. Quiet isolated foley, no water splash, voice, music or ambience. |
| SFX-20 | 托托滑到洞口 | 空中救援触发 | 0.3–0.7秒 | 否 | Tiny dog paws slipping briefly on wooden floorboards, a quick soft scratch and fur rustle stopping abruptly, no fall impact, scream, pain yelp, voice or music. |
| SFX-21 | 抓住托托 | 按住 F 救援成功 | 0.3–0.8秒 | 否 | A gentle quick sleeve and fur rustle as a child catches a small dog safely, one soft movement, no impact, painful dog sound, human voice or music. |
| SFX-22 | 床垫压下 | F 躺下动作 | 0.6–1.2秒 | 否 | A child settling onto a thin old mattress on a wooden bed, soft fabric compression and one quiet frame creak, close dry foley, no voices, breathing or music. |
| SFX-23 | 被子摩擦 | 躺下、结尾姿态变化 | 0.4–1.0秒；2种 | 否 | One soft worn cotton patchwork quilt rustle, a gentle small movement close to the microphone, no synthetic swoosh, voices, breathing, music or ambience. |
| SFX-24 | 屋子落地闷响 | 最后黑屏，剧情落地一次 | 1–2.5秒 | 否 | A small wooden house settling onto firm earth, one deep soft muffled thump with a short gentle wooden rattle and quick decay. No explosion, smashing glass, debris shower, voices or music. |
| SFX-25 | 颜色透出来 | 两次笑声对应的暖色绽放 | 1–2秒；2种 | 否 | A delicate original wind-chime-like shimmer, three soft airy glass notes blooming warmly and fading, very gentle and brief, no recognizable melody, voices, music bed or harsh metallic strike. |
| UI-01 | 旁白翻页 | 空格继续；每次翻页 | 0.15–0.35秒 | 否 | A tiny soft paper page brush, warm dry storybook foley, short and understated, no heavy page flap, voices, music or background sound. |
| UI-02 | 互动提示出现 | 仅重要新提示首次出现，可关闭 | 0.1–0.25秒 | 否 | A tiny soft wooden tick with a faint warm airy tone, calm minimal game interface cue, very short, no alert beep, voices, music or reverb tail. |

## 触发与混音交接

- 互动键始终是 **F**：捡/扔树枝、抱出托托、抓住托托、躺床都用对应成功事件触发；按住F的过程不连续重复播放成功音。
- 草地与木地板脚步按材质切换；奔跑可换较快步点，不用简单反复叠同一个脚步。变体少量随机，避免机械感。
- 风声分层交叉淡入淡出。室内切到更闷、更远的风，不同时满音量叠室内与室外龙卷风。南北两股风的声像运动保持缓慢，不做快速贴耳扫动。
- 同时有对白时，音乐和风声适当后退；后续可先试降低3～6 dB，再由实际听感决定。托托叫声、木门和脚步也不遮挡对白。
- 户外最响的风不等于全章最大音量。屋子落地是低沉短促的一声，不是爆炸；避免突然的高频峰值。
- 空中木屋轻响每次至少间隔数秒，随机取变体；椅子、桶和木屋不持续“吱吱”填满背景。
- 色彩绽放提示音只在两次规定事件使用，不在普通拾取或菜单里复用。UI提示音可以非常轻，重复提示默认不再播放。
- 托托害怕可以叫，但救援成功不加入疼痛尖叫。耳朵被拉住的原著动作不靠痛叫来强化。
- 旁白目前是文字页；不要擅自生成整套人物或旁白配音。若后续加配音，以通过的中英文字表为准，另列制作任务。

## 文件、循环与验收

建议工作源文件为48 kHz、24-bit WAV；环境和音乐用立体声，点音效按后续空间定位需要交付单声道版本。文件命名用本表编号加版本，例如 `MUS-01_intro_v1.wav`、`SFX-01_grass_step_a_v1.wav`。原始生成文件、编辑后的版本及所用提示词分开保留，实际导入格式和压缩由Claude统一决定。

- 循环：循环段没有自动淡入淡出，也不带“结束和弦”；另外保留尾音文件。实际连续试听至少3次重复，检查接缝、节拍和底噪变化。
- 一次性音效：开头留白很短，保留完整自然尾音；不把应由游戏控制的长环境声混进点音效里。
- 每条音频记录生成工具、日期、提示词、版本、文件时长和审核结果。清单完成不代表音频已生成或已通过。
- 用耳机和电脑扬声器各听一遍：对白可懂，狗叫不刺耳，风声不淹没细节，落地不吓人，长时间循环不疲劳。
- 确认没有意外人声、口播、提示音、电影歌曲片段或其他不属于序章的声音，再交给Claude接入。
