# 哥布林长矛手

## 1. 基本信息与一句话描述

ID：`Goblin_GoblinSpearman`；阵营：哥布林；一本普通兵种。双手持长矛迎击骑兵或飞行单位的近战单位。

## 2. 单位定位

近战针对骑兵或飞行单位，没有盾牌，避免承受集中攻击。

## 3. 外观与武装

草绿皮肤、光头和向上挑起的尖耳，成年矮小哥布林的头部相对躯干略大。仅穿一条不透明的浅褐干草裙式短裤衩，编草腰沿与短叶片覆盖腰胯，躯干、四肢和脚裸露。双手分开握同一根笔直粗木长矛，无盾；金属矛尖、绑绳和柄长保持一致。外轮廓清晰，皮肤和肌肉以简洁明暗块表现。

地图主体保持矮小成年哥布林体型，不计高举武器与高羽饰，保留弯背和屈膝的自然姿态；脚底对齐占地底边属性条上方的共同基线。整套动作统一使用该模型布局，运行帧按最高三倍地图缩放导入。

## 4. 攻击与特殊行为

主攻击对骑兵或飞行单位有额外伤害加成，目标拥有任一标签即可生效；飞行骑兵同时命中两种标签时，同组加成只计算一次。没有独立的对野兽加成。

## 5. 天生技能

当前无独立技能配置。

## 6. 可获得技能

当前无已配置的后续技能获取途径。

## 7. 动画清单

当前外观的正式姿态如下；剧本见[动画剧本](#8-动画剧本)。

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 攻击候选 | `Goblin_GoblinSpearman_PrimaryAttack_Heavy` | `CrownAnimationNotMoving`；单姿态候选 |
| 攻击候选 | `Goblin_GoblinSpearman_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 重受击与致死 | `Goblin_GoblinSpearman_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用并渐隐 |
| 轻受击 | `Goblin_GoblinSpearman_HitReaction_Light` | `CrownAnimationLightHit`；单姿态 |
| 双待机 | `Goblin_GoblinSpearman_Idle` | `CrownAnimationNotMoving`；双姿态按待机停留区间循环 |
| 移动 | `Goblin_GoblinSpearman_Movement` | `CrownAnimationMoving`；四帧按移动表现时间循环 |

## 8. 动画剧本

移动使用独立绘制的四张低迈步姿态，近远侧腿交换前后位置与承重关系；脚贴近地面，不高抬脚或高抬膝，保持同一体型、服装和武器。

闲置在双待机之间停留交替。移动以每帧0.3秒的四张完整姿态循环，总长仍为1.2秒；动作与受击结束后沿当前状态恢复姿态。普通攻击使用条件允许的单姿态候选，声音沿正式动画事件触发；技能和命中表现见本单位攻击与技能章节。致死复用重受击并渐隐，主体图片不烘焙程序位移或虚影。

## 9. 配置与资源索引

单位、攻击和模型分别位于`Assets/Resources/Crown/Data/CrownUnitCsvData.csv`、`CrownAttackCsvData.csv`、`CrownUnitModelCsvData.csv`；模型ID=`Goblin_GoblinSpearman`，攻击ID=`Goblin_GoblinSpearman_PrimaryAttack`。双语文本位于`Assets/Resources/Crown/Localization/Loc_zh_CN.csv`与`Loc_en_US.csv`。

正式动画：`Assets/Resources/Crown/Data/Animations/Goblin_GoblinSpearman_*.asset`；布局为`CrownPresentationData.asset`中的`Goblin_GoblinSpearman`，预览键`Crown_GOB_SPR_Preview`。完整源图：`ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-SPR/`、`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GoblinSpearman/`；运行图：`Assets/Resources/Crown/Art/Units/Additional/GOB-SPR/`、`Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GoblinSpearman/`。精度映射：`ArtSources/Animations/manifest.json`。

移动原图与运行图分别位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GoblinSpearman/Movement/`及`Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GoblinSpearman/Movement/`，与同外观其他动作共用模型布局和运行精度流程。


四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Goblin_GoblinSpearman](../../../media/art/unit-four-frame-movement/goblin-goblinspearman.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。

