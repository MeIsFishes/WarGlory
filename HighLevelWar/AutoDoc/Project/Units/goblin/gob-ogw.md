# 食人魔战士

## 1. 基本信息与一句话描述

ID：`Goblin_OgreWarrior`；阵营：哥布林；三本普通兵种。黄色巨型食人魔，以直轴尖刺巨棒对抗大型单位。

## 2. 单位定位

占地2×2，需要可容纳完整占地的通路。主动攻击强，对大型目标有优势；自身反击伤害受防守不周削减。

## 3. 外观与武装

近全黄皮肤、较大头部、红色肩布和破腰裙、灰钢肩甲与护腕/护膝。双手握同一根笔直巨型狼牙棒，棒尾、握点和尖刺棒头共轴；衣物承担所属色，皮肤保持黄色。 全套采用明显深色描边与简洁绘画明暗块，减少皮肤和材质的细碎写实纹理，保留本物种体量与结构。

地图自然身体约为多数普通人类的两倍高，更多覆盖原有2×2格；双脚踩在四格占地的下排两格，脚底对齐占地底边属性条上方的共同基线；属性条按占地宽度加长并留边，位置不随模型画布大小改变。整套动作统一使用该模型布局，运行帧按最高三倍地图缩放导入。

## 4. 攻击与特殊行为

普通攻击为单目标近战物理；两被动的触发效果见下章，不增加控制或额外反击次数。

## 5. 天生技能

- **摔跤手**（`goblin-wrestler`）：当前攻击目标为正式Large身份时获得一层统一优势，攻击和合法反击均可适用；换目标重新判断。
- **防守不周**（`goblin-poor-defense`）：自己发起的真实反击在其他伤害修正后降低50%，每击一次；不影响主动攻击，不改变反击资格，不消耗SP。

## 6. 可获得技能

当前无已配置的后续技能获取途径。

## 7. 动画清单

当前外观的正式姿态如下；剧本见[动画剧本](#8-动画剧本)。

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 攻击候选 | `Goblin_OgreWarrior_PrimaryAttack_Heavy` | `CrownAnimationNotMoving`；单姿态候选 |
| 攻击候选 | `Goblin_OgreWarrior_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 重受击与致死 | `Goblin_OgreWarrior_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用并渐隐 |
| 轻受击 | `Goblin_OgreWarrior_HitReaction_Light` | `CrownAnimationLightHit`；单姿态 |
| 双待机 | `Goblin_OgreWarrior_Idle` | `CrownAnimationNotMoving`；双姿态按待机停留区间循环 |
| 移动 | `Goblin_OgreWarrior_Movement` | `CrownAnimationMoving`；四帧按移动表现时间循环 |

## 8. 动画剧本

移动使用独立绘制的四张低迈步姿态，近远侧腿交换前后位置与承重关系；脚贴近地面，不高抬脚或高抬膝，保持同一体型、服装和武器。

闲置在双待机之间停留交替。移动以每帧0.3秒的四张完整姿态循环，总长仍为1.2秒；动作与受击结束后沿当前状态恢复姿态。普通攻击使用条件允许的单姿态候选，声音沿正式动画事件触发；技能和命中表现见本单位攻击与技能章节。致死复用重受击并渐隐，主体图片不烘焙程序位移或虚影。

## 9. 配置与资源索引

单位：`Assets/Resources/Crown/Data/CrownUnitCsvData.csv`中的`Goblin_OgreWarrior`；攻击：同目录`CrownAttackCsvData.csv`中的`Goblin_OgreWarrior_PrimaryAttack`；默认模型：`CrownUnitModelCsvData.csv`中的`Goblin_OgreWarrior`，Priority=0，VisualId=`Goblin_OgreWarrior`。阵营名册为`CrownFactionCsvData.csv`的Goblin行。名称与说明在`Assets/Resources/Crown/Localization/Loc_zh_CN.csv`和`Loc_en_US.csv`。

正式动画：`Assets/Resources/Crown/Data/Animations/Goblin_OgreWarrior_*.asset`；布局为`CrownPresentationData.asset`中的`Goblin_OgreWarrior`，预览键`Crown_GOB_OGW_Preview`。完整源图：`ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-OGW/`、`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_OgreWarrior/`；运行图：`Assets/Resources/Crown/Art/Units/Additional/GOB-OGW/`、`Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_OgreWarrior/`。精度映射：`ArtSources/Animations/manifest.json`。

移动原图与运行图分别位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_OgreWarrior/Movement/`及`Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_OgreWarrior/Movement/`，与同外观其他动作共用模型布局和运行精度流程。


四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Goblin_OgreWarrior](../../../media/art/unit-four-frame-movement/goblin-ogrewarrior.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。

