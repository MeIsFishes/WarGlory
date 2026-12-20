# 布莱克原画分层

打开 [Index.html](Index.html) 可以逐帧看图、切换等级、形态、朝向和移动速度。左侧使用正式合成原图，右侧按相同画布位置分别显示角色与伙伴。

- [Layers](Layers/) 中 H1 至 H5 为猎人，W1 至 W5 为狼人，Dog 为猎犬，Grey 为灰狼。每张均为带透明通道的原画。所有数字为英雄等级。
- [Placements.js](Placements.js) 按合成图文件名记录各层，从后往前排列。每层依次为文件名（省略 PNG 扩展名）、左上角横纵坐标、宽度和高度。画布为 1728 × 1536，原点在左上方。
- [合成原图](../../Originals/Crown/Art/Units/FlatFrames/) 分猎人与猎犬、狼人与灰狼、独行狼人、独立灰狼。对应目录名为 Werewolf_Blake_Human 加等级、Werewolf_Blake_Wolf 加等级、Werewolf_Blake_Solo 加等级和 Werewolf_GreyWolf。
- walk1 至 walk4 每帧 0.3 秒。shot 为仰射或平射。bash 为双手握住弓后端向下挥落的唯一近战帧，伙伴在后，本体在前。biteA 和 biteB 分别使用伙伴的 bash 和 sweep，主体保持待机。

## 步相与握弓

[步行姿态参考](https://threejs.org/examples/webgl_animation_skinning_blending.html)来自 Three.js 展示的 Mixamo 骨骼动画。只取 Walk 的两次落脚与两次过步，依据腿长归一化后适配布莱克比例。主角身体、肩饰、腰带、披风和武器以同级 idleA 为对照，放狼与追咬另用技能时钟。

[Rig](Rig/) 保存离线素材与制帧代码。WalkAtlas 是按五级待机姿态补齐弓后遮挡的布料底图，Walk.csv 为四个取样时刻的髋、膝、踝与趾关节参考。射击按拉弦手至握把的方向定弓面，两个弓梢各接一段弦。下挥使用 Rig/Redraw 中各级的 bash 原画。Layers 保留当前分层，游戏不加载这些离线文件。

## 猎弓与本体配准

[BlakeRig.cs](Rig/BlakeRig.cs) 以各级 H、W 的 idleA 为基准，在宽度 310 的统一坐标系量取两梢间距。走路沿用同级弓长，握点跟随躯干变换。射击按手指和放箭点投影。下挥以原有风痕末端、双手握点和后梢定位，弓身中段保留缠线。[原始遮挡层](Rig/Source/) 与 [配准表](Rig/BodyPins.json) 用于复现疲劳、轻伤和下挥中需要换弓的姿态。配准表各行依次为原弓轮廓索引（下挥为负值）、原层左上角及宽高。

在项目根目录用 PowerShell 7 执行 `./ArtSources/Animations/FrameBakeSources/blake/Rig/Bake.ps1`，生成 73 张本体层以及 `ArtSources/Animations/Work/Blake/BowFrames/` 下的 113 张待导入合成原图和帧键清单。导入与缩图使用项目的 CrownAnimationResolutionAssets。脚本不写入游戏运行目录或动画配置。

同级 Wolf 与 Solo 的对应帧共用 W 图层及其定位。旧合成图中的伙伴扑咬沿用 idleA 或 idleB。当前随行模组由 H1 至 H5、W1 至 W5 的 `-command.png` 单独呈现指挥动作。十张指挥帧以[独立人物层](Rig/Command/)为底稿。[指挥握点表](Rig/CommandPins.json)的 fit 记录同级 idleA 配准后的左上角和宽度，grip 记录人物层中的握点与持弓角度，silhouette 记录遮住弓柄和弓弦的手部与前臂轮廓。运行 `pwsh -File ArtSources/Animations/FrameBakeSources/blake/Rig/Bake.ps1 -CommandOnly` 会按同级猎弓尺寸重绘并输出十张 1728 × 1536 的 `Layers/*-command.png`，不改动旧合成帧。导入后的完整画布保存在 [随行模组原图](../../Originals/Crown/Art/Units/FlatFrames/Werewolf_Blake_Modules/)。合成画布固定为 1728 × 1536，伙伴是否在场不参与本体缩放。

## 手部参考与整帧原画

在上述命令后加 `-ReferencesOnly`，只生成 `ArtSources/Animations/Work/Blake/Rig/References/` 里的 33 张拼接参考。疲劳与轻伤的 13 张参考沿旧弓弦移除遮挡，保留前景护腕。部分狼形借用 W3 疲劳 A 的手爪，人形借用 H1 疲劳 A 或 H2 轻伤的手指。更换这三张底图时，需同步核对 `BodyPins.json` 与 `RestoreHands` 的取样位置。射击与下挥各有 10 张参考。

常规制帧使用 40 张走路姿态和 [33 张独立重绘原画](Rig/Redraw/)。重绘以拼接稿为参考，手、弓、弦、衣装在同一张本体画上完成。人形与狼形下挥均由后手正握、前手反握，保留弓梢上方的风痕。[配准数据](Rig/RedrawPins.json) 控制本体等比缩放与落脚位置，[校色数据](Rig/Tone.json) 用于调整队色布料、皮革、浅色毛发和暖色细节。伙伴通过 `Placements.js` 独立定位并合成。
