# 哥布林大祭司

## 1. 基本信息与一句话描述

ID：`Goblin_GoblinHighPriest`；阵营：哥布林；三本普通兵种。持羽冠与斜杖的高阶哥布林施法者，以单束闪电进行远程魔法攻击。

## 2. 单位定位

保持安全距离提供魔法伤害，并用延迟范围效果争夺站位；SP在己方回合开始恢复至上限。

## 3. 外观与武装

草绿皮肤、赤脚、羽冠与红白羽饰；米白/红袍固定三角纹样和金扣。双手斜握一根笔直长杖，杖尾、握点和晶石杖头共线；站姿区别于萨满的佝偻抵地姿态。 成年矮小哥布林的头部相对躯干略大，尖耳向上；全套采用明显深色描边与简洁绘画明暗块，保留职业衣甲和装备识别。

地图主体保持矮小成年哥布林体型，不计高举武器与高羽饰，保留弯背和屈膝的自然姿态；脚底对齐占地底边属性条上方的共同基线。整套动作统一使用该模型布局，运行帧按最高三倍地图缩放导入。

## 4. 攻击与特殊行为

普通攻击仅距离2合法（MinRange=MaxRange=2），为单目标魔法闪电；距离1没有近战攻击。攻击引用单束投射物，不弹射、不自动创建区域效果。另有Chaos动作组的施法表现资产，技能所有权以天生技能章节为准。

## 5. 天生技能

天生主动“混沌”（goblin-chaos-orb）：选择可见地图格创建延迟区域或向同玩家其他大祭司的球注入能量，消耗SP并占用主行动。球在所属回合到期按当前站位对敌造成魔法伤害、为同玩家单位治疗；注入增强效果与阶段范围但不延期，创建者本人不能注入。技能实际使用Chaos动作，普通攻击仍为独立单束闪电。

## 6. 可获得技能

当前无已配置的后续技能获取途径。

## 7. 动画清单

当前外观的正式姿态如下；剧本见[动画剧本](#8-动画剧本)。

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 攻击候选 | `Goblin_GoblinHighPriest_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 重受击与致死 | `Goblin_GoblinHighPriest_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用并渐隐 |
| 轻受击 | `Goblin_GoblinHighPriest_HitReaction_Light` | `CrownAnimationLightHit`；单姿态 |
| 双待机 | `Goblin_GoblinHighPriest_Idle` | `CrownAnimationNotMoving`；双姿态按待机停留区间循环 |
| 移动 | `Goblin_GoblinHighPriest_Movement` | `CrownAnimationMoving`；四帧按移动表现时间循环 |
| 技能姿态 | `Goblin_GoblinHighPriest_Cast_Chaos` | `CrownAnimationNotMoving`；由对应技能表现入口选取姿态 |

## 8. 动画剧本

移动使用独立绘制的四张低迈步姿态，近远侧腿交换前后位置与承重关系；脚贴近地面，不高抬脚或高抬膝，保持同一体型、服装和武器。

闲置在双待机之间停留交替。移动以每帧0.3秒的四张完整姿态循环，总长仍为1.2秒；动作与受击结束后沿当前状态恢复姿态。普通攻击使用条件允许的单姿态候选，声音沿正式动画事件触发；技能和命中表现见本单位攻击与技能章节。致死复用重受击并渐隐，主体图片不烘焙程序位移或虚影。

## 9. 配置与资源索引

单位：`Assets/Resources/Crown/Data/CrownUnitCsvData.csv`中的`Goblin_GoblinHighPriest`；攻击：同目录`CrownAttackCsvData.csv`中的`Goblin_GoblinHighPriest_PrimaryAttack`；默认模型：`CrownUnitModelCsvData.csv`中的`Goblin_GoblinHighPriest`，Priority=0，VisualId=`Goblin_GoblinHighPriest`。阵营名册为`CrownFactionCsvData.csv`的Goblin行。名称与说明在`Assets/Resources/Crown/Localization/Loc_zh_CN.csv`和`Loc_en_US.csv`。

正式动画：`Assets/Resources/Crown/Data/Animations/Goblin_GoblinHighPriest_*.asset`；布局为`CrownPresentationData.asset`中的`Goblin_GoblinHighPriest`，预览键`Crown_GOB_HPR_Preview`。完整源图：`ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-HPR/`；运行图：`Assets/Resources/Crown/Art/Units/Additional/GOB-HPR/`。精度映射：`ArtSources/Animations/manifest.json`。

移动原图与运行图分别位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GoblinHighPriest/Movement/`及`Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GoblinHighPriest/Movement/`，与同外观其他动作共用模型布局和运行精度流程。


四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Goblin_GoblinHighPriest](../../../media/art/unit-four-frame-movement/goblin-goblinhighpriest.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。

