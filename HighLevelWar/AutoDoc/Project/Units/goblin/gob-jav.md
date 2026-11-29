# 哥布林掷矛兵

## 1. 基本信息与一句话描述

ID：`Goblin_GoblinJavelinThrower`；阵营：哥布林；一本普通兵种。持破圆盾投矛，并以手中标枪刺击或挥击迎击近身骑兵与飞行目标的射手。

## 2. 单位定位

远程火力针对远程或飞行身份目标；相邻目标可使用持矛近战，并克制骑兵或飞行单位。

## 3. 外观与武装

草绿皮肤、光头和向上挑起的尖耳，成年矮小哥布林的头部相对躯干略大。仅穿一条不透明的浅褐干草裙式短裤衩，编草腰沿与短叶片覆盖腰胯，躯干、四肢和脚裸露。左手持破木条圆盾，右手持金属尖标枪；盾的缺口、木条与绑绳保持同源。释放姿态中，右投掷臂从右肩连续经过肘腕向前伸出，空掌张开，左臂屈肘支撑盾牌。深色描边与简洁明暗块保持全套一致。飞行矛资源键为`Crown_GOB_JAV_Projectile`。

地图主体保持矮小成年哥布林体型，不计高举武器与高羽饰，保留弯背和屈膝的自然姿态；脚底对齐占地底边属性条上方的共同基线。整套动作统一使用该模型布局，运行帧按最高三倍地图缩放导入。

## 4. 攻击与特殊行为

远程攻击采用投矛释放姿态，标枪从前伸投掷手的位置发出，飞行标枪不回飞。远程复合选择器匹配任一对应标签只计一次，与飞行条目可累加。

近战攻击在相邻距离使用，右手始终握住同一支矛，左手持破圆盾。前刺与上挑挥击作为同组候选随机选择，不按伤害轻重区分；近战即时命中且不生成投射物，可用于反击。骑兵或飞行属于同一克制组，同时满足两种身份也只加成一次。

## 5. 天生技能

当前无独立技能配置。

## 6. 可获得技能

当前无已配置的后续技能获取途径。

## 7. 动画清单

当前外观的正式姿态如下；剧本见[动画剧本](#8-动画剧本)。

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 攻击候选 | `Goblin_GoblinJavelinThrower_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 近战前刺 | `Goblin_GoblinJavelinThrower_MeleeAttack_Sweep` | `CrownAnimationNotMoving`；单姿态，与挥击同组随机候选 |
| 近战挥击 | `Goblin_GoblinJavelinThrower_MeleeAttack_Sweep` | `CrownAnimationNotMoving`；单姿态，与前刺同组随机候选 |
| 重受击与致死 | `Goblin_GoblinJavelinThrower_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用并渐隐 |
| 轻受击 | `Goblin_GoblinJavelinThrower_HitReaction_Light` | `CrownAnimationLightHit`；单姿态 |
| 疲劳 | Goblin_GoblinJavelinThrower_Fatigue | CrownAnimationNotMoving；疲劳双帧各0.8秒 |
| 双待机 | `Goblin_GoblinJavelinThrower_Idle` | `CrownAnimationNotMoving`；双姿态按待机停留区间循环 |
| 移动 | `Goblin_GoblinJavelinThrower_Movement` | `CrownAnimationMoving`；四帧按移动表现时间循环 |

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

低头俯身喘息，右手扶接地直立标枪，左臂垂持原破圆盾；双脚稳定，双帧头肩胸部微动，每帧0.8秒。 每张均以本外观普通待机A核对衣装、体型、皮色、武装及深色轮廓；正式帧保留普通A倍率，以原脚底和支撑中心配准，俯身屈膝保留自然高度变化。所属阵营回合开始清除疲劳并恢复普通待机；行动、受击或施法结束按当前状态恢复。

[疲劳双向对照](../../../media/art/fatigue/goblin-javelin-thrower-fatigue-native-frames.png)及[普通、疲劳与全动作红蓝镜像](../../../media/art/fatigue/goblin-javelin-thrower-all-poses.png)为固定镜头Edit Mode生产Controller采样，非游戏截图。


移动使用独立绘制的四张低迈步姿态，近远侧腿交换前后位置与承重关系；脚贴近地面，不高抬脚或高抬膝，保持同一体型、服装和武器。

闲置在双待机之间停留交替。移动以每帧0.3秒的四张完整姿态循环，总长仍为1.2秒；动作与受击结束后沿当前状态恢复姿态。普通攻击使用条件允许的单姿态候选，声音沿正式动画事件触发；技能和命中表现见本单位攻击与技能章节。致死复用重受击并渐隐，主体图片不烘焙程序位移或虚影。

近战前刺：相邻目标触发，屈膝前探、持矛臂向前送出，矛杆从柄尾经闭握手掌至尖端连续笔直；盾臂保持防护。矛尖附近采用参照帝国长矛兵的蓝白楔形风痕，沿刺出轴线向后拖尾，保持清晰的白色内笔触和淡蓝外缘。使用完整单帧命中姿态，零时刻命中并触发挥动声音，不发射标枪。近战挥击：持矛臂从肩经肘腕连贯地向前斜上伸出，握点高于肩，闭握短矛中后段上挑，握点前方杆身明显长于后方，矛头向斜前上方探出；较短的矛尾在手掌后方、抬起的前臂下方露出，另一臂屈肘持盾，尖端从右下向右上挑动，矛尖附近的窄幅半透明淡蓝白弧带沿从右下向右上的轨迹收束，外缘与拖尾以共和国持矛民兵为参照，保留弧内透明留白；矛尾、握点、木杆、套筒和矛尖保持同一直轴。两候选均通过正式`CrownAnimationActionPresentation`配置身体前送与扩散渐隐虚影，动作停留后恢复当前待机或移动状态，不改变共用布局。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次哥布林叫声，资源键为`Crown_Death_Goblin`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Goblin_GoblinJavelinThrower_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Goblin_GoblinJavelinThrower_Transparent.png`；参照当前普通待机帧制作透明背景、三头身、无五官的像素全身像。

单位、攻击和模型分别位于`Assets/Resources/Crown/Data/CrownUnitCsvData.csv`、`CrownAttackCsvData.csv`、`CrownUnitModelCsvData.csv`；模型ID=`Goblin_GoblinJavelinThrower`，远程攻击ID=`Goblin_GoblinJavelinThrower_PrimaryAttack`，近战攻击ID=`Goblin_GoblinJavelinThrower_MeleeAttack`，请求组`Melee`映射到`Goblin_GoblinJavelinThrower_MeleeAttack`。双语文本位于`Assets/Resources/Crown/Localization/Loc_zh_CN.csv`与`Loc_en_US.csv`。

独立标枪键为`Crown_GOB_JAV_Projectile`，攻击从正式ActionSettings读取发射点。

近战姿态键为`Crown_GOB_JAV_MeleeAttack_02`及`Crown_GOB_JAV_MeleeAttack_01`，均位于下述`Additional/GOB-JAV/`原图与运行图目录。当前前刺提示词为`ArtSources/Animations/Prompts/GoblinMeleeArtFix20261107/prompts.json`的前刺条目，当前上挑握点修正提示词为`ArtSources/Animations/Prompts/GoblinSpearGrip20261107/prompts.json`；上挑风痕沿用共和国持矛民兵的窄幅参照。基准为`Crown_GOB_JAV_Idle_01`；[全姿态固定镜头对照](../../../media/art/goblin-melee/goblin-javelin-poses.png)覆盖双待机、既有四帧移动、两种近战、远程释放和轻重受击，含双朝向及两种玩家色，来自Edit Mode生产Controller。

正式动画：`Assets/Resources/Crown/Data/Animations/Goblin_GoblinJavelinThrower_*.asset`；布局为`CrownPresentationData.asset`中的`Goblin_GoblinJavelinThrower`，预览键`Crown_GOB_JAV_Preview`。完整源图：`ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-JAV/`；运行图：`Assets/Resources/Crown/Art/Units/Additional/GOB-JAV/`。精度映射：`ArtSources/Animations/manifest.json`。

移动原图与运行图分别位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GoblinJavelinThrower/Movement/`及`Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GoblinJavelinThrower/Movement/`，与同外观其他动作共用模型布局和运行精度流程。


四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Goblin_GoblinJavelinThrower](../../../media/art/unit-four-frame-movement/goblin-goblinjavelinthrower.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。


疲劳正式配置：[动画资产](../../../../Assets/Resources/Crown/Data/Animations/Goblin_GoblinJavelinThrower_Fatigue.asset)。完整原图与运行图沿本外观FlatFrames/Fatigue子目录在Originals/Resources镜像保存，当前作者参数保存在正式资产。[成稿与提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/goblin-infantry-casters-prompts.json)。
